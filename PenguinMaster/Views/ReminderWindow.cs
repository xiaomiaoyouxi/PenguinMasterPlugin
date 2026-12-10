using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using PenguinMaster.Settings;

namespace PenguinMaster.Views;

/// <summary>
/// 高级提醒窗口：按设置显示文本，支持渐显渐出/弹入弹出/滑入滑出/打字机四种特效。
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

    public ReminderWindow(AdvancedReminderSettings settings)
    {
        _settings = settings;
        _fullText = settings.Text ?? string.Empty;
        var duration = Math.Clamp(settings.DurationSeconds, 0.5, 99.0);

        _text = new TextBlock
        {
            Text = settings.Effect == 3 ? string.Empty : _fullText,
            FontSize = Math.Clamp(settings.FontSize, 8, 96),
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

        // 动画总帧数：约 20 帧/秒；显示时长 + 出场 0.4 秒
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
        var x = area.X + (area.Width - wPx) / 2;
        int y;
        if (_settings.Position == 1)
        {
            // 屏幕下方：距底部 80 物理像素
            var hPx = (int)Math.Round((Bounds.Height > 0 ? Bounds.Height : 80) * scaling);
            y = area.Y + area.Height - hPx - 80;
        }
        else
        {
            // 屏幕上方：下移 140 物理像素避开 ClassIsland 主界面
            y = area.Y + 140;
        }
        Position = new PixelPoint(Math.Max(area.X, x), Math.Max(area.Y, y));
    }

    private void ApplyEntryTransform()
    {
        switch (_settings.Effect)
        {
            case 1: // 弹入：从小放大
                _card.RenderTransform = new ScaleTransform(0.4, 0.4);
                _card.Opacity = 0;
                break;
            case 2: // 滑入：从上方滑下
                _card.RenderTransform = new TranslateTransform(0, -40);
                _card.Opacity = 0;
                break;
            case 3: // 打字机：文字逐字出现
                _card.Opacity = 1;
                break;
            default: // 渐显
                _card.Opacity = 0;
                break;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_closing) return;
        _tick++;

        var half = Math.Max(1, _totalTicks / 8); // 入场/出场各占 1/8 时长
        var progress = _tick / (double)_totalTicks;

        if (_settings.Effect == 3)
        {
            // 打字机：前 60% 时间逐字显示，后 40% 保持
            var chars = (int)Math.Min(_fullText.Length, _fullText.Length * (_tick / (double)_totalTicks) * 1.6);
            _text.Text = _fullText.Substring(0, Math.Clamp(chars, 0, _fullText.Length));
        }

        if (_tick <= half)
        {
            // 入场
            var t = _tick / (double)half;
            var ease = Ease(t);
            switch (_settings.Effect)
            {
                case 1:
                    _card.Opacity = ease;
                    _card.RenderTransform = new ScaleTransform(0.4 + 0.6 * ease, 0.4 + 0.6 * ease);
                    break;
                case 2:
                    _card.Opacity = ease;
                    _card.RenderTransform = new TranslateTransform(0, -40 * (1 - ease));
                    break;
                case 3:
                    break;
                default:
                    _card.Opacity = ease;
                    break;
            }
        }
        else if (_tick >= _totalTicks - half)
        {
            // 出场
            var t = (_totalTicks - _tick) / (double)half;
            var ease = Ease(Math.Clamp(t, 0, 1));
            switch (_settings.Effect)
            {
                case 1:
                    _card.Opacity = ease;
                    _card.RenderTransform = new ScaleTransform(0.4 + 0.6 * ease, 0.4 + 0.6 * ease);
                    break;
                case 2:
                    _card.Opacity = ease;
                    _card.RenderTransform = new TranslateTransform(0, -40 * (1 - ease));
                    break;
                case 3:
                    break;
                default:
                    _card.Opacity = ease;
                    break;
            }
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
        // CubicEaseOut：1-(1-t)^3
        t = Math.Clamp(t, 0, 1);
        return 1 - Math.Pow(1 - t, 3);
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
