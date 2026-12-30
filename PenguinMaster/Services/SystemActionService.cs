using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PenguinMaster.Services;

/// <summary>
/// 关闭应用 / 真正息屏的原生实现。
///
/// 不再经过 mshta / VBScript / 生成 PowerShell 脚本等多级外部链路，
/// 由插件进程直接调用 Win32 与 powercfg，避免宿主策略、编码、单实例与置顶问题。
/// 全部执行过程写入 %TEMP%\penguinmaster_actions.log，便于定位异常。
/// </summary>
public static class SystemActionService
{
    private const string LogFile = "penguinmaster_actions.log";
    private const string RestoreFile = "penguinmaster_screenoff_restore.txt";
    private const int TriggerSeconds = 2;
    private const int RestoreDelayMs = 5500;
    private const int DefaultSeconds = 1800;

    private static readonly object LogLock = new();

    private static void Log(string tag, string message)
    {
        try
        {
            lock (LogLock)
            {
                var path = Path.Combine(Path.GetTempPath(), LogFile);
                File.AppendAllText(path,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{tag}] {message}{Environment.NewLine}",
                    new UTF8Encoding(false));
            }
        }
        catch
        {
            // 日志失败不影响动作执行
        }
    }

    // ---------- 关闭应用 ----------

    private static readonly HashSet<string> ProtectedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "ClassIsland", "ClassIsland.Desktop", "dwm", "winlogon", "csrss",
        "lsass", "services", "System", "sihost", "ApplicationFrameHost",
        "ShellExperienceHost", "SearchHost", "StartMenuExperienceHost",
        "TextInputHost", "LockApp", "LogonUI", "powershell", "pwsh", "cmd",
        "conhost", "WindowsTerminal", "mshta", "penguinmaster"
    };

    private static readonly HashSet<string> TrayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "DingTalk", "WeChat", "WXWork", "EasiNote"
    };

    /// <summary>
    /// 关闭所有任务栏可见应用及指定托盘应用；语义与桌面原版 关闭.hta 一致。
    /// </summary>
    public static void CloseApps()
    {
        var ownPid = Environment.ProcessId;
        var killed = new List<string>();
        var failed = new List<string>();

        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == ownPid) continue;
                    var name = p.ProcessName;
                    if (ProtectedNames.Contains(name)) continue;
                    // 原版 关闭.hta 排除希沃相关进程
                    if (name.Contains("seewo", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("classin", StringComparison.OrdinalIgnoreCase)) continue;

                    var hasTitle = !string.IsNullOrWhiteSpace(p.MainWindowTitle);
                    var isTray = TrayNames.Contains(name);
                    if (!hasTitle && !isTray) continue;

                    Log("close", $"killing {name} (pid={p.Id}, title='{p.MainWindowTitle}')");
                    try
                    {
                        p.Kill();
                        killed.Add($"{name}:{p.Id}");
                    }
                    catch (Exception ex)
                    {
                        // 权限不足或进程已退出：尝试温和关闭
                        try
                        {
                            if (p.CloseMainWindow()) killed.Add($"{name}:{p.Id}(wm)");
                            else failed.Add($"{name}:{ex.GetType().Name}");
                        }
                        catch
                        {
                            failed.Add($"{name}:{ex.GetType().Name}");
                        }
                    }
                }
                finally
                {
                    p.Dispose();
                }
            }

            Log("close", $"done, killed={killed.Count} failed={failed.Count}" +
                         (failed.Count > 0 ? " [" + string.Join(", ", failed) + "]" : ""));
        }
        catch (Exception ex)
        {
            Log("close", "fatal: " + ex);
        }
    }

    // ---------- 真正息屏 ----------

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
        uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    private static readonly IntPtr HwndBroadcast = new(0xffff);
    private const uint WmSysCommand = 0x0112;
    private static readonly IntPtr ScMonitorPower = new(0xf170);
    private const uint SmtoAbortIfHung = 0x0002;

    /// <summary>
    /// 请求显示器进入硬件级休眠（部分系统可绕过后台进程保活）。
    /// </summary>
    private static void RequestMonitorPowerOff()
    {
        try
        {
            SendMessageTimeout(HwndBroadcast, WmSysCommand, ScMonitorPower, (IntPtr)2,
                SmtoAbortIfHung, 1000, out _);
            Log("screenoff", "WM_SYSCOMMAND SC_MONITORPOWER off sent");
        }
        catch (Exception ex)
        {
            Log("screenoff", "SC_MONITORPOWER failed: " + ex.Message);
        }
    }

    /// <summary>
    /// 执行息屏：保存当前 AC/DC 关闭显示器超时 → 临时改为 2 秒并请求立即关屏 → 5.5 秒后恢复。
    /// </summary>
    public static void ScreenOff()
    {
        try
        {
            var query = RunPowerCfg("/query SCHEME_CURRENT SUB_VIDEO VIDEOIDLE", out var queryExit);
            var (ac, dc) = ParseTimeouts(query);
            Log("screenoff", $"query exit={queryExit} ac={ac} dc={dc}");

            // 与原版 息屏.hta 一致：若原超时小于 10 秒，改为 30 分钟并退出，避免破坏原设置
            if (ac < 10 || dc < 10)
            {
                SetTimeouts(DefaultSeconds, DefaultSeconds);
                Log("screenoff", "original timeout < 10s; reset to 1800 and abort");
                return;
            }

            // 写入恢复信息，即使 ClassIsland 中途退出也能在下次启动时恢复
            WriteRestoreState(ac, dc);

            var acExit = SetTimeout("/setacvalueindex", TriggerSeconds);
            var dcExit = SetTimeout("/setdcvalueindex", TriggerSeconds);
            var applyExit = RunPowerCfg("/setactive SCHEME_CURRENT", out _);
            Log("screenoff", $"set 2s: acExit={acExit} dcExit={dcExit} applyExit={applyExit}");

            RequestMonitorPowerOff();
            _ = RestoreAfterDelayAsync(ac, dc);
        }
        catch (Exception ex)
        {
            Log("screenoff", "fatal: " + ex);
        }
    }

    private static async Task RestoreAfterDelayAsync(int ac, int dc)
    {
        await Task.Delay(RestoreDelayMs);
        RestoreTimeouts(ac, dc);
    }

    private static void RestoreTimeouts(int ac, int dc)
    {
        try
        {
            SetTimeouts(ac, dc);
            var applyExit = RunPowerCfg("/setactive SCHEME_CURRENT", out _);
            Log("screenoff", $"restored ac={ac} dc={dc} applyExit={applyExit}");
            ClearRestoreState();
        }
        catch (Exception ex)
        {
            Log("screenoff", "restore failed: " + ex.Message);
        }
    }

    /// <summary>插件启动时调用：若上次息屏未正常恢复则补恢复。</summary>
    public static void RestorePendingScreenOff()
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), RestoreFile);
            if (!File.Exists(path)) return;
            var parts = File.ReadAllText(path, Encoding.UTF8).Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ac) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var dc))
            {
                Log("screenoff", $"recovering pending restore ac={ac} dc={dc}");
                RestoreTimeouts(ac, dc);
            }
            else
            {
                ClearRestoreState();
            }
        }
        catch (Exception ex)
        {
            Log("screenoff", "recover failed: " + ex.Message);
        }
    }

    private static void WriteRestoreState(int ac, int dc)
    {
        try
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), RestoreFile),
                $"{ac},{dc}", new UTF8Encoding(false));
        }
        catch { }
    }

    private static void ClearRestoreState()
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), RestoreFile);
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    private static int SetTimeout(string option, int seconds)
    {
        RunPowerCfg($"{option} SCHEME_CURRENT SUB_VIDEO VIDEOIDLE {seconds}", out var exit);
        return exit;
    }

    private static void SetTimeouts(int ac, int dc)
    {
        SetTimeout("/setacvalueindex", ac);
        SetTimeout("/setdcvalueindex", dc);
    }

    private static (int ac, int dc) ParseTimeouts(string output)
    {
        var acMatch = Regex.Match(output, @"(?:Current AC Power Setting Index|当前交流电源设置索引)\s*:\s*0x([0-9a-fA-F]+)");
        var dcMatch = Regex.Match(output, @"(?:Current DC Power Setting Index|当前直流电源设置索引)\s*:\s*0x([0-9a-fA-F]+)");
        int? ac = acMatch.Success ? ParseHex(acMatch.Groups[1].Value) : null;
        int? dc = dcMatch.Success ? ParseHex(dcMatch.Groups[1].Value) : null;

        if (ac is null || dc is null)
        {
            // 与语言无关的兜底：powercfg 查询 VIDEOIDLE 时最后两个 0x 值即为 AC/DC 索引
            var hexes = Regex.Matches(output, @"0x([0-9a-fA-F]+)");
            if (hexes.Count >= 2)
            {
                ac ??= ParseHex(hexes[hexes.Count - 2].Groups[1].Value);
                dc ??= ParseHex(hexes[hexes.Count - 1].Groups[1].Value);
            }
        }

        return (ac ?? DefaultSeconds, dc ?? DefaultSeconds);
    }

    private static int? ParseHex(string value) =>
        int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static string RunPowerCfg(string arguments, out int exitCode)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powercfg",
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            if (p is null)
            {
                exitCode = -1;
                return string.Empty;
            }
            var output = p.StandardOutput.ReadToEnd();
            var err = p.StandardError.ReadToEnd();
            p.WaitForExit(3000);
            exitCode = p.HasExited ? p.ExitCode : -1;
            if (!string.IsNullOrWhiteSpace(err)) Log("screenoff", $"powercfg {arguments} stderr: {err.Trim()}");
            return output;
        }
        catch (Exception ex)
        {
            exitCode = -1;
            Log("screenoff", $"powercfg {arguments} exception: {ex.Message}");
            return string.Empty;
        }
    }
}
