using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using PenguinMaster.Settings;

namespace PenguinMaster.Views;

/// <summary>
/// 高级提醒窗口。
/// 时间轴：入场动画(showMs) → 停留(durationMs) → 出场动画(hideMs)。
/// 特效：0渐显渐出 1弹入弹出(过冲回弹) 2滑入滑出(平滑) 3打字机。
/// 弹入/滑入可附加「缩小成圆圈 + 图标」动画。
/// </summary>
public sealed class ReminderWindow : Window
{
    private readonly AdvancedReminderSettings _settings;
    private readonly TextBlock _text;
    private readonly Image _icon;
    private readonly Border _card;
    private readonly StackPanel _content;
    private readonly DispatcherTimer _timer;
    private readonly string _fullText;

    // 时间轴（毫秒）
    private readonly double _showMs, _stayMs, _hideMs;
    private double _elapsed;
    private bool _closing;

    // 位置
    private double _finalX, _finalY;
    private double _offX, _offY;
    private double _axisDx, _axisDy;   // 入场方向单位向量（用于过冲）
    private double _cardW, _cardH;
    private double _radiusExpanded = 14;

    private const double TickMs = 20;

    public ReminderWindow(AdvancedReminderSettings settings)
    {
        _settings = settings;
        _fullText = settings.Text ?? string.Empty;
        _showMs = Math.Max(20, settings.ShowAnimationMs);
        _stayMs = Math.Max(50, settings.DurationSeconds * 1000);
        _hideMs = Math.Max(20, settings.HideAnimationMs);

        var fontSize = Math.Clamp(settings.FontSize, 8, 96);
        var fontFamily = string.IsNullOrWhiteSpace(settings.FontFamily)
            ? FontFamily.Default : new FontFamily(settings.FontFamily);

        _text = new TextBlock
        {
            Text = _settings.Effect == 3 || UseCircleIntro ? string.Empty : _fullText,
            FontSize = fontSize,
            FontFamily = fontFamily,
            Foreground = new SolidColorBrush(settings.TextColor),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinHeight = Math.Max(20, fontSize * 1.4),
            Margin = new Thickness(24, 12),
            Opacity = UseCircleIntro ? 0 : 1
        };

        _icon = new Image
        {
            Width = Math.Clamp(settings.IconSize, 16, 256),
            Height = Math.Clamp(settings.IconSize, 16, 256),
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = UseCircleIntro,
            Opacity = UseCircleIntro ? 1 : 0
        };
        LoadIcon();

        _content = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _content.Children.Add(_icon);
        _content.Children.Add(_text);

        _card = new Border
        {
            Background = new SolidColorBrush(settings.BackgroundColor),
            CornerRadius = new CornerRadius(UseCircleIntro ? 999 : _radiusExpanded),
            Padding = new Thickness(8),
            Child = _content,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _cardW = Math.Max(320, Math.Min(1200, _fullText.Length * Math.Max(10, fontSize) + 120));
        Width = _cardW;
        Height = UseCircleIntro
            ? Math.Max(120, Math.Clamp(settings.IconSize, 16, 256) + 40)
            : Math.Max(80, fontSize * 2 + 40);
        _cardH = Height;

        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        SystemDecorations = SystemDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = _card;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMs) };
        _timer.Tick += OnTick;
    }

    private bool UseCircleIntro => _settings.ShrinkToCircle && (_settings.Effect == 1 || _settings.Effect == 2);

    private void LoadIcon()
    {
        try
        {
            var path = _settings.IconPath;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                _icon.Source = new Bitmap(path);
            else
            {
                var defaultPath = Path.Combine(
                    Path.GetDirectoryName(typeof(ReminderWindow).Assembly.Location) ?? AppContext.BaseDirectory,
                    "icon.png");
                if (File.Exists(defaultPath)) _icon.Source = new Bitmap(defaultPath);
            }
        }
        catch { /* 图标加载失败不影响提醒 */ }
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        PositionWindow();
        ApplyInitial();
        _timer.Start();
    }

    private void PositionWindow()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var area = screen.WorkingArea;
        var scaling = Math.Max(0.5, RenderScaling);
        var wPx = (int)Math.Round((Bounds.Width > 0 ? Bounds.Width : Width) * scaling);
        var hPx = (int)Math.Round((Bounds.Height > 0 ? Bounds.Height : Height) * scaling);

        switch (_settings.Position)
        {
            case 1:
                _finalX = area.X + (area.Width - wPx) / 2.0;
                _finalY = area.Y + area.Height - hPx - 8;
                break;
            case 2:
                _finalX = area.X + 8;
                _finalY = area.Y + (area.Height - hPx) / 2.0;
                break;
            case 3:
                _finalX = area.X + area.Width - wPx - 8;
                _finalY = area.Y + (area.Height - hPx) / 2.0;
                break;
            default:
                _finalX = area.X + (area.Width - wPx) / 2.0;
                var uiBottom = GetMainUiBottomPx();
                _finalY = uiBottom > area.Y ? uiBottom + 10 : area.Y + 10;
                break;
        }
        _finalX = Math.Max(area.X, _finalX);
        _finalY = Math.Max(area.Y, _finalY);

        // 屏幕外起点，以及过冲方向
        var distance = Math.Max(120, Math.Min(wPx, hPx) * 1.2);
        switch (_settings.Position)
        {
            case 1: _offX = _finalX; _offY = area.Y + area.Height; _axisDx = 0; _axisDy = -1; break;
            case 2: _offX = area.X - wPx; _offY = _finalY; _axisDx = 1; _axisDy = 0; break;
            case 3: _offX = area.X + area.Width; _offY = _finalY; _axisDx = -1; _axisDy = 0; break;
            default: _offX = _finalX; _offY = area.Y - hPx; _axisDx = 0; _axisDy = 1; break;
        }
        _overshootX = _finalX + _axisDx * 40;
        _overshootY = _finalY + _axisDy * 40;
        _exitOffX = _finalX - _axisDx * distance;
        _exitOffY = _finalY - _axisDy * distance;
    }

    private double _overshootX, _overshootY, _exitOffX, _exitOffY;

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
                if (GetWindowRect(hWnd, ref rect) && rect.Top <= 4 && rect.Bottom > bottom) bottom = rect.Bottom;
                return true;
            }, IntPtr.Zero);
            return bottom;
        }
        catch { return 0; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lp, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, ref RECT r);

    private void ApplyInitial()
    {
        Position = new PixelPoint((int)Math.Round(_offX), (int)Math.Round(_offY));
        _card.Opacity = _settings.Effect == 1 || _settings.Effect == 2 ? 1 : 0;
        if (UseCircleIntro)
        {
            _card.CornerRadius = new CornerRadius(999);
            _card.RenderTransform = new ScaleTransform(0.5, 0.5);
        }
        else if (_settings.Effect == 2)
        {
            _card.RenderTransform = new TranslateTransform(_axisDx * -40, _axisDy * -40);
        }
        else
        {
            _card.RenderTransform = null;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_closing) return;
        _elapsed += TickMs;

        if (_elapsed < _showMs)
        {
            AnimateIn(Ease(_elapsed / _showMs));
        }
        else if (_elapsed < _showMs + _stayMs)
        {
            ApplyFullyShown();
        }
        else if (_elapsed < _showMs + _stayMs + _hideMs)
        {
            AnimateOut(Ease((_elapsed - _showMs - _stayMs) / _hideMs));
        }
        else
        {
            _closing = true;
            _timer.Stop();
            Close();
        }
    }

    private void AnimateIn(double t)
    {
        switch (_settings.Effect)
        {
            case 1: // 弹入弹出：从屏幕外 → 目标 → 过冲 → 回弹（分两段）
                if (t < 0.7)
                {
                    var q = Ease(t / 0.7);
                    SetPos(Lerp(_offX, _finalX, q), Lerp(_offY, _finalY, q));
                }
                else
                {
                    var q = (t - 0.7) / 0.3;
                    var overshoot = Math.Sin(q * Math.PI) * (1 - q);
                    SetPos(_finalX + _axisDx * 40 * overshoot * 2.5,
                           _finalY + _axisDy * 40 * overshoot * 2.5);
                }
                _card.Opacity = 1;
                break;
            case 2: // 滑入滑出：平滑从屏幕外到目标，无过冲
                SetPos(Lerp(_offX, _finalX, t), Lerp(_offY, _finalY, t));
                _card.Opacity = 1;
                break;
            case 3: // 打字机：逐字出现
                _card.Opacity = 1;
                SetTypewriterText(t, false);
                break;
            default: // 渐显
                _card.Opacity = t;
                break;
        }

        if (UseCircleIntro) ApplyCircleIntro(t);
    }

    private void AnimateOut(double t)
    {
        switch (_settings.Effect)
        {
            case 1: // 弹出：先过冲一点，再弹向屏幕外
                if (t < 0.25)
                {
                    var q = Math.Sin(t / 0.25 * Math.PI);
                    SetPos(_finalX + _axisDx * 40 * q, _finalY + _axisDy * 40 * q);
                }
                else
                {
                    var q = Ease((t - 0.25) / 0.75);
                    var startX = _finalX + _axisDx * 40;
                    var startY = _finalY + _axisDy * 40;
                    SetPos(Lerp(startX, _exitOffX, q), Lerp(startY, _exitOffY, q));
                }
                break;
            case 2: // 滑出：平滑滑向屏幕外
                SetPos(Lerp(_finalX, _exitOffX, t), Lerp(_finalY, _exitOffY, t));
                break;
            case 3: // 打字机消失：逐字消失
                SetTypewriterText(1 - t, false);
                break;
            default:
                _card.Opacity = 1 - t;
                break;
        }

        if (UseCircleIntro && _settings.ShrinkOnExit)
        {
            var s = 1 - Ease(t);
            _card.CornerRadius = new CornerRadius(_radiusExpanded + (999 - _radiusExpanded) * Ease(t));
            _card.RenderTransform = new ScaleTransform(Math.Max(0.1, s), Math.Max(0.1, s));
            _text.Opacity = s;
            _icon.Opacity = 1 - s;
        }
    }

    private void ApplyFullyShown()
    {
        SetPos(_finalX, _finalY);
        _card.Opacity = 1;
        _card.RenderTransform = null;
        _card.CornerRadius = new CornerRadius(_radiusExpanded);

        if (_settings.Effect == 3)
        {
            _text.Text = _fullText;
            _text.Opacity = 1;
        }
        else if (UseCircleIntro)
        {
            _icon.Opacity = 0;
            _text.Opacity = 1;
            _card.CornerRadius = new CornerRadius(_radiusExpanded);
            if (_settings.ContentEffect == 0) SetTypewriterText(1, false);
            else _text.Text = _fullText;
        }
    }

    private void ApplyCircleIntro(double t)
    {
        // 圆圈阶段：缩放 0.5→1，图标显示；后 40% 图标淡出、文本按内容效果出现、圆角展开
        if (t < 0.6)
        {
            var s = 0.5 + 0.5 * Ease(t / 0.6);
            _card.RenderTransform = new ScaleTransform(s, s);
            _icon.Opacity = 1;
            _text.Opacity = 0;
        }
        else
        {
            var q = (t - 0.6) / 0.4;
            _card.RenderTransform = null;
            _icon.Opacity = 1 - q;
            _text.Opacity = q;
            if (_settings.ContentEffect == 0) SetTypewriterText(q, false);
            else _text.Text = _fullText;
        }
    }

    private void SetTypewriterText(double progress, bool reverse)
    {
        var chars = (int)Math.Round(_fullText.Length * Math.Clamp(progress, 0, 1));
        _text.Text = _fullText.Substring(0, Math.Clamp(chars, 0, _fullText.Length));
    }

    private void SetPos(double x, double y) =>
        Position = new PixelPoint((int)Math.Round(x), (int)Math.Round(y));

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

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
