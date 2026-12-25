using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;
using PenguinMaster.Views;

namespace PenguinMaster.Services;

/// <summary>
/// 高级计时行动的共用控制器。
///
/// 抽象自 SystemTools 的 AdvancedShutdownAction：
/// - 用独立 PowerShell 子进程承载计时，宿主退出后计划依然生效；
/// - 提供倒计时对话框与右上角悬浮提示；
/// - 支持「延迟1分钟 / 延迟3分钟 / 取消」；
/// - 到点后执行注入的回调（关闭应用 或 息屏）。
///
/// 由于「关闭应用」和「息屏」两项行动共用同一套交互，此处用委托注入差异部分。
/// </summary>
public sealed class TimedActionController
{
    private const string HostProcessName = "ClassIsland.Desktop";

    private readonly ILogger _logger;
    private readonly string _verb;              // 例如「关闭应用」「息屏」
    private readonly string _titleHint;         // 对话框提示
    private readonly Action _execute;           // 到点执行的 UI 层回调（可选）
    private readonly string _actionCommand;     // 到点由独立 PowerShell 进程执行的动作脚本

    private static readonly object StateLock = new();

    // 两项行动各自持有独立的计划状态，以 actionKey 区分
    private static readonly Dictionary<string, PlanState> States = new();

    private readonly string _actionKey;

    public TimedActionController(ILogger logger, string actionKey, string verb, string titleHint,
        Action execute, string actionCommand)
    {
        _logger = logger;
        _actionKey = actionKey;
        _verb = verb;
        _titleHint = titleHint;
        _execute = execute;
        _actionCommand = actionCommand;

        lock (StateLock)
        {
            if (!States.ContainsKey(actionKey))
            {
                States[actionKey] = new PlanState();
            }
        }
    }

    private PlanState State
    {
        get
        {
            lock (StateLock)
            {
                return States[_actionKey];
            }
        }
    }

    /// <summary>启动一次计时计划（单位：秒）。</summary>
    public async Task StartAsync(int seconds)
    {
        var safeSeconds = Math.Max(1, seconds);

        lock (StateLock)
        {
            var state = State;
            if (state.AppStoppingHandled != 0)
            {
                return;
            }
            if (IsPlanActive(state))
            {
                return;
            }
            StartCountdownProcessUnsafe(state, safeSeconds);
        }

        EnsureWatchdogRunning();
        await ShowDialogAsync();
    }

    /// <summary>宿主退出时取消所有计时计划（供 Plugin.OnAppStopping 调用）。</summary>
    public static void CancelAllOnAppStopping()
    {
        lock (StateLock)
        {
            foreach (var state in States.Values)
            {
                if (state.AppStoppingHandled != 0)
                {
                    continue;
                }
                state.AppStoppingHandled = 1;
                StopCountdownProcessUnsafe(state);
            }
        }
    }

    private static bool IsHostRunning()
    {
        try
        {
            return Process.GetProcessesByName(HostProcessName).Length > 0;
        }
        catch
        {
            return true;
        }
    }

    private static bool IsPlanActive(PlanState state)
    {
        return state.CountdownProcess is { HasExited: false } && state.ShutdownAt > DateTimeOffset.Now;
    }

    private void StartCountdownProcessUnsafe(PlanState state, int seconds)
    {
        var safeSeconds = Math.Max(1, seconds);
        StopCountdownProcessUnsafe(state);

        try
        {
            // 用独立 PowerShell 进程承载计时：到点后在该进程内直接执行动作，
            // 脱离 ClassIsland UI 线程，确保到点必然执行（与 SystemTools 原版一致）。
            // 脚本写入临时 .ps1 再用 -File 执行，避免长命令行/转义及 EncodedCommand 限制。
            var command = BuildCountdownCommand(safeSeconds);
            var scriptPath = Path.Combine(Path.GetTempPath(), $"penguinmaster_{_actionKey}_{Guid.NewGuid():N}_timer.ps1");
            // UTF-8 with BOM：Windows PowerShell 5.1 读取无 BOM 脚本时按系统 GB2312 解码，
            // 会导致兜底脚本中的中文 powercfg 标签乱码。
            File.WriteAllText(scriptPath, command, new UTF8Encoding(true));
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            state.CountdownProcess = Process.Start(psi)
                ?? throw new InvalidOperationException("无法启动计时进程。");
            state.ShutdownAt = DateTimeOffset.Now.AddSeconds(safeSeconds);
            state.TotalScheduledSeconds = safeSeconds;

            _logger.LogInformation("[企鹅大师] 已启动「{Verb}」计时：{Seconds} 秒后执行。", _verb, safeSeconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[企鹅大师] 启动「{Verb}」计时进程失败。", _verb);
            throw;
        }
    }

    /// <summary>
    /// 生成计时命令：等待指定秒数后，在独立 PowerShell 进程内直接执行动作脚本，最后写标记。
    /// 动作不依赖 ClassIsland 的 UI 线程，确保到点必然执行；标记仅用于 watchdog 做 UI 清理。
    /// </summary>
    private string BuildCountdownCommand(int seconds)
    {
        var marker = GetMarkerPath().Replace("'", "''");
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue';");
        sb.AppendLine($"Start-Sleep -Seconds {seconds};");
        if (!string.IsNullOrWhiteSpace(_actionCommand))
        {
            sb.AppendLine(_actionCommand);
        }
        sb.AppendLine($"New-Item -ItemType File -Path '{marker}' -Force | Out-Null;");
        return sb.ToString();
    }

    private string GetMarkerPath()
    {
        var temp = Path.GetTempPath();
        var safeKey = _actionKey.Replace('\\', '_').Replace('/', '_');
        return Path.Combine(temp, $"penguinmaster_{safeKey}_due.flag");
    }

    private static void StopCountdownProcessUnsafe(PlanState state)
    {
        try
        {
            if (state.CountdownProcess is { HasExited: false })
            {
                state.CountdownProcess.Kill(true);
            }
        }
        catch
        {
            // ignore
        }
        finally
        {
            state.CountdownProcess?.Dispose();
            state.CountdownProcess = null;
            state.ShutdownAt = DateTimeOffset.MinValue;
            state.TotalScheduledSeconds = 0;
        }
    }

    private static int GetRemainingSeconds(PlanState state)
    {
        return (int)Math.Clamp(Math.Ceiling((state.ShutdownAt - DateTimeOffset.Now).TotalSeconds), 0, int.MaxValue);
    }

    // 进度条满值，与 TimedActionDialog.axaml 中 ProgressBar.Maximum=3000 对应
    private const double ProgressMaximum = 3000.0;

    private static double BuildCountdownProgress(PlanState state)
    {
        if (state.TotalScheduledSeconds <= 0)
        {
            return ProgressMaximum;
        }
        var remaining = GetRemainingSeconds(state);
        return Math.Clamp(remaining * ProgressMaximum / state.TotalScheduledSeconds, 0, ProgressMaximum);
    }

    /// <summary>
    /// 用动画把进度条从当前值平滑降到 0，时长等于剩余倒计时（复刻原版 AssignProgressAnimatorAsync）。
    /// </summary>
    private static async Task AssignProgressAnimatorAsync(ProgressBar bar, int remainingSeconds, int totalSeconds)
    {
        try
        {
            var safeTotal = Math.Max(1, totalSeconds);
            var startValue = Math.Clamp(remainingSeconds * ProgressMaximum / safeTotal, 0, ProgressMaximum);
            var animation = new Animation
            {
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0),
                        Setters = { new Setter(ProgressBar.ValueProperty, startValue) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1),
                        Setters = { new Setter(ProgressBar.ValueProperty, 0.0) }
                    }
                },
                Duration = TimeSpan.FromSeconds(Math.Max(1, remainingSeconds)),
                FillMode = FillMode.Forward
            };
            await animation.RunAsync(bar);
        }
        catch
        {
            // 动画失败时进度条退回按秒更新
        }
    }

    private static string BuildCountdownText(PlanState state, string verb)
    {
        var remaining = GetRemainingSeconds(state);
        return $"距离{verb}还有 {remaining / 60} 分 {remaining % 60:00} 秒";
    }

    private void EnsureWatchdogRunning()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var state = State;
            if (state.WatchdogTimer != null || !IsPlanActive(state))
            {
                return;
            }

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) =>
            {
                if (!IsHostRunning())
                {
                    // 宿主退出：清理 UI 状态即可，独立进程仍按计划到点写标记
                    StopAllStates(state, onlyIfInactive: false, closeDialog: true);
                    return;
                }

                // 独立进程写完标记 => 动作已在其进程内执行完毕，这里只做 UI 清理
                if (File.Exists(GetMarkerPath()))
                {
                    _logger.LogInformation("[企鹅大师]「{Verb}」计时到点，动作已由计时进程执行。", _verb);
                    StopAllStates(state, onlyIfInactive: false, closeDialog: true);
                    return;
                }

                if (!IsPlanActive(state))
                {
                    // 进程已退出但标记尚未写入（极短竞态）：不删标记，交给后续 tick 检测
                    if (state.CountdownProcess is { HasExited: true })
                    {
                        return;
                    }
                    StopAllStates(state, onlyIfInactive: true, closeDialog: true);
                }
            };
            state.WatchdogTimer = timer;
            timer.Start();
        });
    }

    private void Extend(int minutes)
    {
        var state = State;
        lock (StateLock)
        {
            if (state.AppStoppingHandled != 0 || !IsPlanActive(state))
            {
                return;
            }

            // 清除旧标记，重新计时
            TryDeleteMarker();
            var totalSeconds = checked(GetRemainingSeconds(state) + minutes * 60);
            StartCountdownProcessUnsafe(state, totalSeconds);
        }
    }

    private void TryDeleteMarker()
    {
        try
        {
            var marker = GetMarkerPath();
            if (File.Exists(marker))
            {
                File.Delete(marker);
            }
        }
        catch
        {
            // ignore
        }
    }

    private void Cancel()
    {
        StopAllStates(State, onlyIfInactive: false, closeDialog: true);
    }

    private void StopAllStates(PlanState state, bool onlyIfInactive, bool closeDialog)
    {
        lock (StateLock)
        {
            if (onlyIfInactive && IsPlanActive(state))
            {
                return;
            }
            StopCountdownProcessUnsafe(state);
            TryDeleteMarker();
        }

        Dispatcher.UIThread.Post(() =>
        {
            lock (StateLock)
            {
                state.WatchdogTimer?.Stop();
                state.WatchdogTimer = null;
            }
            if (closeDialog)
            {
                CloseMainDialog(state);
                CloseFloatingWindow(state);
            }
        });
    }

    private async Task ShowDialogAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            var state = State;
            if (!IsPlanActive(state))
            {
                return;
            }

            CloseFloatingWindow(state);

            if (state.ActiveDialog is { IsVisible: true })
            {
                state.ActiveDialog.Activate();
                return;
            }

            var dialog = new TimedActionDialog { CanResize = false };
            state.ActiveDialog = dialog;

            if (dialog.TitleTextBlock is not null)
            {
                dialog.TitleTextBlock.Text = $"即将{_verb}…";
            }
            if (dialog.HintTextBlock is not null)
            {
                dialog.HintTextBlock.Text = $"即将{_titleHint}，请及时保存工作或选择其他操作。";
            }

            var countdownText = dialog.CountdownTextBlock
                ?? throw new InvalidOperationException("CountdownTextBlockElement 未找到");
            var progressBar = dialog.CountdownProgressBar
                ?? throw new InvalidOperationException("CountdownProgressBarElement 未找到");

            dialog.Closing += (_, e) =>
            {
                if (!state.AllowMainDialogClose && IsPlanActive(state))
                {
                    // 点击标题栏 X：收起到悬浮窗，计划继续（复刻原版行为）
                    e.Cancel = true;
                    Dispatcher.UIThread.Post(() =>
                    {
                        CloseMainDialog(state);
                        ShowOrUpdateFloatingWindow(state);
                    });
                }
            };

            countdownText.Text = BuildCountdownText(state, _verb);
            progressBar.Value = BuildCountdownProgress(state);

            var countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            countdownTimer.Tick += (_, _) =>
            {
                countdownText.Text = BuildCountdownText(state, _verb);
                // 进度条由动画器接管，避免每秒赋值打断动画
                if (!IsPlanActive(state) && !File.Exists(GetMarkerPath()))
                {
                    CloseMainDialog(state);
                }
            };
            state.DialogTimer = countdownTimer;

            // 进度条从满值平滑降到 0（默认 100% 开始）
            lock (StateLock)
            {
                _ = AssignProgressAnimatorAsync(
                    progressBar,
                    GetRemainingSeconds(state),
                    state.TotalScheduledSeconds);
            }

            dialog.Closed += (_, _) =>
            {
                countdownTimer.Stop();
                state.ActiveDialog = null;
                if (IsPlanActive(state))
                {
                    ShowOrUpdateFloatingWindow(state);
                }
            };

            // 左下角「已阅」：收起到悬浮窗，计划继续
            if (dialog.ReadButton is not null)
            {
                dialog.ReadButton.Click += (_, _) =>
                {
                    CloseMainDialog(state);
                    ShowOrUpdateFloatingWindow(state);
                };
            }

            // 右上角取消按钮
            if (dialog.CancelButton is not null)
            {
                dialog.CancelButton.Click += (_, _) => Cancel();
            }

            // 右下角两个延迟按钮
            if (dialog.ExtendOneMinuteButton is not null)
            {
                dialog.ExtendOneMinuteButton.Click += (_, _) =>
                {
                    Extend(1);
                    CloseMainDialog(state);
                    ShowOrUpdateFloatingWindow(state);
                };
            }
            if (dialog.ExtendThreeMinutesButton is not null)
            {
                dialog.ExtendThreeMinutesButton.Click += (_, _) =>
                {
                    Extend(3);
                    CloseMainDialog(state);
                    ShowOrUpdateFloatingWindow(state);
                };
            }

            dialog.Show();
            dialog.Activate();
            countdownTimer.Start();
        });
    }

    private void ShowOrUpdateFloatingWindow(PlanState state)
    {
        if (!IsPlanActive(state))
        {
            CloseFloatingWindow(state);
            return;
        }
        if (state.FloatingWindow is { IsVisible: true })
        {
            return;
        }

        var tipButton = new Button
        {
            Content = BuildCountdownText(state, _verb) + "  点此返回",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = Brushes.Transparent,
            Foreground = Brushes.White
        };
        tipButton.Click += async (_, _) => await ShowDialogAsync();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) =>
        {
            if (!IsPlanActive(state))
            {
                CloseFloatingWindow(state);
                return;
            }
            tipButton.Content = BuildCountdownText(state, _verb) + "  点此返回";
        };
        state.FloatingTimer = timer;

        var floatWindow = new Window
        {
            Width = 340,
            Height = 56,
            CanResize = false,
            Topmost = true,
            ShowInTaskbar = false,
            SystemDecorations = SystemDecorations.None,
            Background = Brushes.Transparent,
            TransparencyLevelHint = [WindowTransparencyLevel.Transparent],
            Content = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 6),
                Background = new SolidColorBrush(Color.FromArgb(210, 20, 20, 20)),
                Opacity = 0.88,
                Child = tipButton
            }
        };
        floatWindow.Opened += (_, _) => PinFloatingWindowTopRight(floatWindow);
        floatWindow.PositionChanged += (_, _) => PinFloatingWindowTopRight(floatWindow);
        floatWindow.Closing += (_, e) =>
        {
            if (!state.AllowFloatingWindowClose && IsPlanActive(state))
            {
                e.Cancel = true;
                PinFloatingWindowTopRight(floatWindow);
            }
        };
        floatWindow.Closed += (_, _) =>
        {
            timer.Stop();
            if (ReferenceEquals(state.FloatingWindow, floatWindow))
            {
                state.FloatingWindow = null;
            }
        };

        state.FloatingWindow = floatWindow;
        floatWindow.Show();
        timer.Start();
    }

    private static void PinFloatingWindowTopRight(Window window)
    {
        var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
        if (screen is null)
        {
            return;
        }
        var area = screen.WorkingArea;
        var scaling = Math.Max(0.5, window.RenderScaling);
        var widthDip = window.Bounds.Width > 0 ? window.Bounds.Width : window.Width;
        var marginPx = (int)Math.Round(12 * scaling);
        var widthPx = (int)Math.Round(widthDip * scaling);
        var x = area.X + area.Width - widthPx - marginPx;
        var y = area.Y + marginPx;
        var target = new PixelPoint(Math.Max(area.X, x), Math.Max(area.Y, y));
        if (window.Position != target)
        {
            window.Position = target;
        }
    }

    private static void CloseMainDialog(PlanState state)
    {
        if (state.ActiveDialog is not { } dialog)
        {
            return;
        }
        state.DialogTimer?.Stop();
        state.AllowMainDialogClose = true;
        dialog.Close();
        state.AllowMainDialogClose = false;
        state.ActiveDialog = null;
    }

    private static void CloseFloatingWindow(PlanState state)
    {
        if (state.FloatingWindow is not { } window)
        {
            return;
        }
        state.FloatingTimer?.Stop();
        state.AllowFloatingWindowClose = true;
        window.Close();
        state.AllowFloatingWindowClose = false;
        state.FloatingWindow = null;
    }

    private sealed class PlanState
    {
        public Process? CountdownProcess;
        public DateTimeOffset ShutdownAt = DateTimeOffset.MinValue;
        public int TotalScheduledSeconds;
        public DispatcherTimer? WatchdogTimer;
        public DispatcherTimer? DialogTimer;
        public DispatcherTimer? FloatingTimer;
        public TimedActionDialog? ActiveDialog;
        public Window? FloatingWindow;
        public bool AllowMainDialogClose;
        public bool AllowFloatingWindowClose;
        public int AppStoppingHandled;
    }
}
