using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using PenguinMaster.Settings;

namespace PenguinMaster.Views;

/// <summary>
/// 高级提醒窗口：按设置显示文本，支持渐显渐出/弹入弹出/滑入滑出/打字机四种特效。
/// 弹入弹出 = 从屏幕边缘外滑入、结束时滑出边缘。
/// 纯代码构建，兼容低版本 Avalonia。
/// </summary>
public sealed class ReminderWindow : Window
{
    private readonly AdvancedReminderSettings _settings;
    private readonly TextBlock _text;
    private readonly Border _card;
    private readonly DispatcherTimer _timer;
    private readonly string _fullText;
    private int _tick;
    private int _totalTicks;
    private bool _closing;

    private double _finalX, _finalY;
    private double _offscreenX, _offscreenY;

    public ReminderWindow(AdvancedReminderSettings settings)
    {
        _settings = settings;
        _fullText = settings.Text ?? string.Empty;
        var duration = Math.Clamp(settings.DurationSeconds, 0.5, 99.0);

        var fontFamily = string.IsNullOrWhiteSpace(settings.FontFamily)
            ? FontFamily.Default
            : new FontFamily(settings.FontFamily);

        _text = new TextBlock
        {
            Text = settings.Effect == 3 ? string.Empty : _fullText,
            FontSize = Math.Clamp(settings.FontSize, 8, 96),
            FontFamily = fontFamily,
            Foreground = new SolidColorBrush(settings.TextColor),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinHeight = Math.Max(20, Math.Clamp(settings.FontSize, 8, 96) * 1.4),
            Margin = new Thickness(24, 12)
        };

        _card = new Border
        {
            Background = new SolidColorBrush(settings.BackgroundColor),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(8),
            Child = _text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        Width = Math.Max(320, Math.Min(1200, _fullText.Length * Math.Max(10, settings.FontSize) + 120));
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        SystemDecorations = SystemDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = _card;

        _totalTicks = Math.Max(1, (int)Math.Round(duration * 20));
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _timer.Tick += OnTick;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        PositionWindow();
        ApplyEntryTransform();
        _timer.Start();
    }

    private void PositionWindow()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var area = screen.WorkingArea;
        var scaling = Math.Max(0.5, RenderScaling);
        var wPx = (int)Math.Round((Bounds.Width > 0 ? Bounds.Width : Width) * scaling);
        var hPx = (int)Math.Round((Bounds.Height > 0 ? Bounds.Height : 80) * scaling);

        switch (_settings.Position)
        {
            case 1: // 屏幕下方：真正贴底
                _finalX = area.X + (area.Width - wPx) / 2.0;
                _finalY = area.Y + area.Height - hPx - 8;
                break;
            case 2: // 屏幕左侧
                _finalX = area.X + 8;
                _finalY = area.Y + (area.Height - hPx) / 2.0;
                break;
            case 3: // 屏幕右侧
                _finalX = area.X + area.Width - wPx - 8;
                _finalY = area.Y + (area.Height - hPx) / 2.0;
                break;
            default: // 屏幕上方：动态探测主界面底部，适配多行
                _finalX = area.X + (area.Width - wPx) / 2.0;
                var uiBottom = GetMainUiBottomPx();
                _finalY = uiBottom > area.Y ? uiBottom + 10 : area.Y + 10;
                break;
        }
        _finalX = Math.Max(area.X, _finalX);
        _finalY = Math.Max(area.Y, _finalY);
        Position = new PixelPoint((int)Math.Round(_finalX), (int)Math.Round(_finalY));

        switch (_settings.Position)
        {
            case 1: _offscreenX = _finalX; _offscreenY = area.Y + area.Height; break;
            case 2: _offscreenX = area.X - wPx; _offscreenY = _finalY; break;
            case 3: _offscreenX = area.X + area.Width; _offscreenY = _finalY; break;
            default: _offscreenX = _finalX; _offscreenY = area.Y - hPx; break;
        }
    }

    /// <summary>
    /// 用 Win32 枚举 ClassIsland 主窗口，取屏幕顶部区域内最底部的窗口边缘，
    /// 精确适配主界面一行/两行/三行的情况。
    /// </summary>
    private static int GetMainUiBottomPx()
    {
        try
        {
            var pids = new HashSet<uint>();
            foreach (var p in Process.GetProcessesByName("ClassIsland.Desktop"))
            {
                try { pids.Add((uint)p.Id); } finally { p.Dispose(); }
            }
            if (pids.Count == 0) return 0;

            var bottom = 0;
            EnumWindows((hWnd, _) =>
            {
                GetWindowThreadProcessId(hWnd, out var pid);
                if (!pids.Contains(pid) || !IsWindowVisible(hWnd)) return true;
                var rect = new RECT();
                if (!GetWindowRect(hWnd, ref rect)) return true;
                // 只关心贴近屏幕顶部的窗口（主界面），排除对话框
                if (rect.Top <= 4 && rect.Bottom > bottom) bottom = rect.Bottom;
                return true;
            }, IntPtr.Zero);
            return bottom;
        }
        catch { return 0; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, ref RECT lpRect);

    private void ApplyEntryTransform()
    {
        switch (_settings.Effect)
        {
            case 1: // 弹入弹出：从屏幕边缘外开始
                Position = new PixelPoint((int)Math.Round(_offscreenX), (int)Math.Round(_offscreenY));
                _card.Opacity = 1;
                break;
            case 2:
                _card.RenderTransform = new TranslateTransform(0, -40);
                _card.Opacity = 0;
                break;
            case 3:
                _card.Opacity = 1;
                break;
            default:
                _card.Opacity = 0;
                break;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_closing) return;
        _tick++;
        var half = Math.Max(1, _totalTicks / 8);
        var progress = _tick / (double)_totalTicks;

        if (_settings.Effect == 3)
        {
            var chars = (int)Math.Min(_fullText.Length, _fullText.Length * progress * 1.6);
            _text.Text = _fullText.Substring(0, Math.Clamp(chars, 0, _fullText.Length));
        }

        if (_settings.Effect == 1)
        {
            double t;
            if (_tick <= half) t = Ease(_tick / (double)half);
            else if (_tick >= _totalTicks - half) t = Ease((_totalTicks - _tick) / (double)half);
            else t = 1;
            Position = new PixelPoint(
                (int)Math.Round(_offscreenX + (_finalX - _offscreenX) * t),
                (int)Math.Round(_offscreenY + (_finalY - _offscreenY) * t));
        }
        else if (_settings.Effect == 2)
        {
            if (_tick <= half)
            {
                var t = Ease(_tick / (double)half);
                _card.Opacity = t;
                _card.RenderTransform = new TranslateTransform(0, -40 * (1 - t));
            }
            else if (_tick >= _totalTicks - half)
            {
                var t = Ease((_totalTicks - _tick) / (double)half);
                _card.Opacity = t;
                _card.RenderTransform = new TranslateTransform(0, -40 * (1 - t));
            }
        }
        else if (_settings.Effect == 0)
        {
            if (_tick <= half) _card.Opacity = Ease(_tick / (double)half);
            else if (_tick >= _totalTicks - half) _card.Opacity = Ease((_totalTicks - _tick) / (double)half);
        }

        if (_tick >= _totalTicks)
        {
            _closing = true;
            _timer.Stop();
            Close();
        }
    }

    private static double Ease(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return 1 - Math.Pow(1 - t, 3);
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
