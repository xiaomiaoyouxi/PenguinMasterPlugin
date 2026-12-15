using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Services;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 高级提醒行动设置控件。Settings 构造后注入，访问延迟到 AttachedToVisualTree。
/// </summary>
public class AdvancedReminderSettingsControl : ActionSettingsControlBase<AdvancedReminderSettings>
{
    public static readonly (string Label, string Family)[] Fonts =
    {
        ("微软雅黑", "Microsoft YaHei"), ("宋体", "SimSun"), ("黑体", "SimHei"),
        ("楷体", "KaiTi"), ("等线", "DengXian"), ("Arial", "Arial"),
        ("Segoe UI", "Segoe UI"), ("系统默认", "")
    };

    // 官方 Segoe Fluent Icons 图标（ClassIsland 内置字体），显示在圆圈内
    public static readonly (string Label, string Glyph)[] Icons =
    {
        ("企鹅大师（默认）", "default"), ("警示", "\uE7BA"), ("闹钟", "\uE823"),
        ("铃铛", "\uE91C"), ("信息", "\uE696"), ("成功", "\uE73D"),
        ("失败", "\uE711"), ("书本", "\uE8A1"), ("星光", "\uE734"),
        ("雨伞", "\uE820"), ("苹果", "\uE44D"), ("篮球", "\uE421")
    };

    private TextBox _textBox = null!;
    private NumericUpDown _duration = null!;
    private NumericUpDown _showAnim = null!;
    private NumericUpDown _hideAnim = null!;
    private ComboBox _effect = null!;
    private ColorPicker _bg = null!;
    private ColorPicker _fg = null!;
    private ComboBox _font = null!;
    private Slider _fontSize = null!;
    private ComboBox _position = null!;
    private CheckBox _shrinkIn = null!;
    private CheckBox _shrinkOut = null!;
    private ComboBox _iconCombo = null!;
    private NumericUpDown _iconSize = null!;
    private ComboBox _contentEffect = null!;
    private bool _loaded;

    public AdvancedReminderSettingsControl()
    {
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(10) };

        _textBox = new TextBox { Width = 360 };
        panel.Children.Add(Row("提醒文本", _textBox));

        _duration = Num(0.5m, 99m, 0.5m, 100, "F1");
        panel.Children.Add(Row("提醒时间（秒，0.5~99）", _duration));

        _showAnim = Num(20m, 10000m, 50m, 120, "F0");
        panel.Children.Add(Row("出现动画时长（毫秒，可小数）", _showAnim));

        _hideAnim = Num(20m, 10000m, 50m, 120, "F0");
        panel.Children.Add(Row("消失动画时长（毫秒，可小数）", _hideAnim));

        _effect = new ComboBox { Width = 160, ItemsSource = new[] { "渐显渐出", "弹入弹出", "滑入滑出", "打字机" } };
        panel.Children.Add(Row("淡入淡出特效", _effect));

        _bg = new ColorPicker { Width = 120 };
        panel.Children.Add(Row("背景颜色", _bg));
        _fg = new ColorPicker { Width = 120 };
        panel.Children.Add(Row("文字颜色", _fg));

        _font = new ComboBox { Width = 200, ItemsSource = Fonts.Select(f => f.Label).ToArray() };
        panel.Children.Add(Row("字体", _font));
        _fontSize = new Slider { Minimum = 12, Maximum = 72, Width = 220 };
        panel.Children.Add(Row("字体大小", _fontSize));

        _position = new ComboBox { Width = 200, ItemsSource = new[] { "屏幕上方", "屏幕下方", "屏幕左侧", "屏幕右侧" } };
        panel.Children.Add(Row("提醒位置", _position));

        panel.Children.Add(new TextBlock
        {
            Text = "圆圈动画（仅弹入弹出、滑入滑出有效）", FontSize = 14,
            FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0)
        });
        _shrinkIn = new CheckBox { Content = "弹入时缩小成圆圈" };
        panel.Children.Add(_shrinkIn);
        _shrinkOut = new CheckBox { Content = "弹出时也缩小成圆圈" };
        panel.Children.Add(_shrinkOut);
        _iconCombo = new ComboBox { Width = 200, ItemsSource = Icons.Select(i => i.Label).ToArray(), SelectedIndex = 0 };
        panel.Children.Add(Row("圆圈图标", _iconCombo));
        _iconSize = Num(16m, 72m, 2m, 100);
        panel.Children.Add(Row("圆圈图标大小（不超过字体大小）", _iconSize));
        _contentEffect = new ComboBox { Width = 160, ItemsSource = new[] { "打字机", "渐显渐出" } };
        panel.Children.Add(Row("圆圈展开后内容效果", _contentEffect));

        Content = panel;
        AttachedToVisualTree += (_, _) => LoadFromSettings();

        _textBox.TextChanged += (_, _) => { if (_loaded) Settings.Text = _textBox.Text ?? string.Empty; };
        _duration.ValueChanged += (_, _) => { if (_loaded) Settings.DurationSeconds = ClampD(_duration.Value, .5, 99, 3); };
        _showAnim.ValueChanged += (_, _) => { if (_loaded) Settings.ShowAnimationMs = ClampD(_showAnim.Value, 20, 10000, 400); };
        _hideAnim.ValueChanged += (_, _) => { if (_loaded) Settings.HideAnimationMs = ClampD(_hideAnim.Value, 20, 10000, 400); };
        _effect.SelectionChanged += (_, _) => { if (_loaded) Settings.Effect = _effect.SelectedIndex; };
        _bg.ColorChanged += (_, e) => { if (_loaded) Settings.BackgroundColor = e.NewColor; };
        _fg.ColorChanged += (_, e) => { if (_loaded) Settings.TextColor = e.NewColor; };
        _font.SelectionChanged += (_, _) => { if (_loaded) Settings.FontFamily = Fonts[Math.Clamp(_font.SelectedIndex, 0, Fonts.Length - 1)].Family; };
        _fontSize.ValueChanged += (_, e) => { if (_loaded) Settings.FontSize = (int)Math.Round(e.NewValue); };
        _position.SelectionChanged += (_, _) => { if (_loaded) Settings.Position = _position.SelectedIndex; };
        _shrinkIn.IsCheckedChanged += (_, _) => { if (_loaded) Settings.ShrinkToCircle = _shrinkIn.IsChecked == true; };
        _shrinkOut.IsCheckedChanged += (_, _) => { if (_loaded) Settings.ShrinkOnExit = _shrinkOut.IsChecked == true; };
        _iconCombo.SelectionChanged += (_, _) =>
        {
            if (!_loaded) return;
            var i = Math.Clamp(_iconCombo.SelectedIndex, 0, Icons.Length - 1);
            Settings.IconGlyph = Icons[i].Glyph;
        };
        _iconSize.ValueChanged += (_, _) =>
        {
            if (!_loaded) return;
            var max = Math.Max(16, Settings.FontSize);
            Settings.IconSize = (int)ClampD(_iconSize.Value, 16, max, Math.Min(64, max));
        };
        _contentEffect.SelectionChanged += (_, _) => { if (_loaded) Settings.ContentEffect = _contentEffect.SelectedIndex; };
    }

    private void LoadFromSettings()
    {
        if (_loaded || Settings is null) return;
        _loaded = true;
        var s = Settings;

        // 新建提醒：套用设置页配置的全局默认值（保留用户填写的提醒文本）
        if (s.UsesDefaults)
        {
            var d = PluginSettingsService.Current;
            // 提醒文本由用户自行填写，不在默认值覆盖范围内
            s.DurationSeconds = d.ReminderDurationSeconds;
            s.ShowAnimationMs = d.ReminderShowAnimationMs;
            s.HideAnimationMs = d.ReminderHideAnimationMs;
            s.Effect = d.ReminderEffect;
            s.BackgroundColor = d.ReminderBackgroundColor;
            s.TextColor = d.ReminderTextColor;
            s.FontFamily = d.ReminderFontFamily;
            s.FontSize = d.ReminderFontSize;
            s.Position = d.ReminderPosition;
            s.ShrinkToCircle = d.ReminderShrinkToCircle;
            s.ShrinkOnExit = d.ReminderShrinkOnExit;
            s.IconGlyph = d.ReminderIconGlyph;
            s.IconSize = d.ReminderIconSize;
            s.ContentEffect = d.ReminderContentEffect;
            s.UsesDefaults = false;
        }
        _textBox.Text = s.Text;
        _duration.Value = (decimal)s.DurationSeconds;
        _showAnim.Value = (decimal)s.ShowAnimationMs;
        _hideAnim.Value = (decimal)s.HideAnimationMs;
        _effect.SelectedIndex = Math.Clamp(s.Effect, 0, 3);
        _bg.Color = s.BackgroundColor;
        _fg.Color = s.TextColor;
        var fi = Array.FindIndex(Fonts, f => f.Family == (s.FontFamily ?? ""));
        _font.SelectedIndex = fi >= 0 ? fi : 0;
        _fontSize.Value = Math.Clamp(s.FontSize, 12, 72);
        _position.SelectedIndex = Math.Clamp(s.Position, 0, 3);
        _shrinkIn.IsChecked = s.ShrinkToCircle;
        _shrinkOut.IsChecked = s.ShrinkOnExit;
        var iconIdx = Array.FindIndex(Icons, i => i.Glyph == (s.IconGlyph ?? string.Empty));
        _iconCombo.SelectedIndex = iconIdx >= 0 ? iconIdx : 0;
        var iconMax = Math.Max(16, Math.Min(72, s.FontSize));
        _iconSize.Maximum = iconMax;
        _iconSize.Value = Math.Clamp(s.IconSize, 16, iconMax);
        _contentEffect.SelectedIndex = Math.Clamp(s.ContentEffect, 0, 1);
    }

    private static NumericUpDown Num(decimal min, decimal max, decimal inc, int width, string? fmt = null)
    {
        var n = new NumericUpDown
        {
            Minimum = min, Maximum = max, Increment = inc, Width = width
        };
        // 低版本 Avalonia 不接受 null FormatString，且 Value 必须初始化，
        // 否则附加到可视树时 ConvertValueToText() 抛 NullReferenceException。
        if (!string.IsNullOrEmpty(fmt)) n.FormatString = fmt;
        n.Value = min;
        return n;
    }

    private static double ClampD(decimal? v, double min, double max, double fallback) =>
        v is null ? fallback : Math.Clamp((double)v.Value, min, max);

    private static Control Row(string label, Control control)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4)
        };
        panel.Children.Add(new TextBlock { Text = label, Width = 190, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(control);
        return panel;
    }
}
