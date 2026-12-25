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
using PenguinMaster.Services;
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
    private readonly Panel _icon;
    private readonly Border _card;
    private readonly StackPanel _content;
    private readonly DispatcherTimer _timer;
    private readonly string _fullText;

    // 时间轴（毫秒）
    private readonly double _showMs, _stayMs, _hideMs;
    private readonly int _fontSize;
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
        _fontSize = fontSize;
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

        _icon = new Grid
        {
            Width = IconSize,
            Height = IconSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = UseCircleIntro,
            Opacity = UseCircleIntro ? 1 : 0
        };
        BuildIconContent();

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
        Height = Math.Max(80, fontSize * 2 + 40);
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

    // 圆圈动画仅「弹入弹出」(1) 与「滑入滑出」(2) 支持
    private bool UseCircleIntro => _settings.ShrinkToCircle && (_settings.Effect == 1 || _settings.Effect == 2);

    // 图标大小始终等于字体大小
    private int IconSize => _fontSize;

    // 圆圈直径：图标大小 + 内边距
    private double CircleSide => IconSize + 48.0;

    private double _circleStartY;

    private void BuildIconContent()
    {
        var glyph = _settings.IconGlyph;
        var localPath = _settings.IconFilePath;

        // 优先本地图片
        if (!string.IsNullOrWhiteSpace(localPath) && File.Exists(localPath))
        {
            TryAddImage(localPath);
            return;
        }

        if (string.IsNullOrWhiteSpace(glyph) || glyph == "default")
        {
            // 默认：抠图后的企鹅图标，居中显示
            var path = Path.Combine(
                Path.GetDirectoryName(typeof(ReminderWindow).Assembly.Location) ?? AppContext.BaseDirectory,
                "penguin-cutout.png");
            TryAddImage(path);
        }
        else
        {
            // ClassIsland 官方图标字体（AppBase.FluentIconsFontFamily）
            ((Grid)_icon).Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = ClassIslandIconCatalog.FluentFont,
                FontSize = IconSize,
                Foreground = new SolidColorBrush(_settings.TextColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
    }

    private void TryAddImage(string path)
    {
        try
        {
            if (File.Exists(path))
                ((Grid)_icon).Children.Add(new Image
                {
                    Source = new Bitmap(path), Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
        }
        catch { /* 图标加载失败则留空 */ }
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
                // 紧贴主界面下方；检测不到时贴屏幕顶部
                _finalY = uiBottom > area.Y ? uiBottom + 8 : area.Y + 8;
                // 兜底：不得超过工作区底部减去窗口高度
                _finalY = Math.Min(_finalY, area.Y + area.Height - hPx - 4);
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
                if (!GetWindowRect(hWnd, ref rect)) return true;
                // 统计贴近屏幕顶部、高度不像全屏的主界面窗口。
                // 希沃主界面在多行时可达 300~400px，放宽上限但排除接近全屏的窗口。
                var height = rect.Bottom - rect.Top;
                // 主界面高度通常不超过 540px，排除接近全屏的大窗口
                if (rect.Top <= 8 && height > 0 && height < 540 && rect.Bottom > bottom) bottom = rect.Bottom;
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
        // 渐显渐出(0)与打字机(3)不做位置动画：始终停在目标位置，
        // 否则入场阶段会停在屏幕外（竖排双屏时落在另一块屏上，出现"两行字"）。
        var startX = (_settings.Effect == 0 || _settings.Effect == 3) ? _finalX : _offX;
        var startY = (_settings.Effect == 0 || _settings.Effect == 3) ? _finalY : _offY;
        Position = new PixelPoint((int)Math.Round(startX), (int)Math.Round(startY));
        _card.Opacity = _settings.Effect == 1 || _settings.Effect == 2 ? 1 : 0;
        if (UseCircleIntro)
        {
            // 圆圈阶段：从目标中心上方落下，纯圆形（正方形 + 圆角999），图标居中
            Width = CircleSide;
            Height = CircleSide;
            // 圆圈中心与最终卡片中心水平对齐，垂直从上方 56px 处开始
            _circleStartY = _finalY + (_cardH - CircleSide) / 2.0 - 56;
            SetPos(_finalX + (_cardW - CircleSide) / 2.0, _circleStartY);
            _card.CornerRadius = new CornerRadius(999);
            _card.RenderTransform = new ScaleTransform(0.6, 0.6);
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
                if (!UseCircleIntro)
                {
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
                }
                _card.Opacity = 1;
                break;
            case 2: // 滑入滑出：平滑从屏幕外到目标，无过冲
                if (!UseCircleIntro)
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
                if (!UseCircleIntro)
                {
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
                }
                break;
            case 2: // 滑出：平滑滑向屏幕外
                if (!UseCircleIntro)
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
        // 从圆圈恢复为文本卡片尺寸
        if (UseCircleIntro && Math.Abs(Width - _cardW) > 0.5) { Width = _cardW; Height = _cardH; }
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
            _icon.IsVisible = false;   // 图标隐藏，文字独占并垂直居中
            _icon.Opacity = 0;
            _text.Opacity = 1;
            _text.VerticalAlignment = VerticalAlignment.Center;
            _card.CornerRadius = new CornerRadius(_radiusExpanded);
            if (_settings.ContentEffect == 0) SetTypewriterText(1, false);
            else _text.Text = _fullText;
        }
    }

    private void ApplyCircleIntro(double t)
    {
        // 圆圈从目标中心上方落下并放大（前 55%），随后拉长成文本卡片（后 45%）
        if (t < 0.55)
        {
            var q = Ease(t / 0.55);
            var s = 0.6 + 0.4 * q;
            _card.RenderTransform = new ScaleTransform(s, s);
            var y = Lerp(_circleStartY, _finalY + (_cardH - CircleSide) / 2.0, q);
            SetPos(_finalX + (_cardW - CircleSide) / 2.0, y);
            _card.CornerRadius = new CornerRadius(999);
            _icon.IsVisible = true;
            _icon.Opacity = 1;
            _text.Opacity = 0;
        }
        else
        {
            var q = Ease((t - 0.55) / 0.45);
            // 拉长：宽度从圆直径增长到卡片宽，位置从圆中心回到 final 卡片左上角
            Width = Lerp(CircleSide, _cardW, q);
            var x = Lerp(_finalX + (_cardW - CircleSide) / 2.0, _finalX, q);
            var y = Lerp(_finalY + (_cardH - CircleSide) / 2.0, _finalY, q);
            SetPos(x, y);
            _card.RenderTransform = null;
            _card.CornerRadius = new CornerRadius(Lerp(999, _radiusExpanded, q));
            _icon.Opacity = 1 - q;
            if (q >= 1) _icon.IsVisible = false;
            _text.Opacity = q;
            _text.VerticalAlignment = VerticalAlignment.Center;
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
