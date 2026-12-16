using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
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

    // ClassIsland 内置 Segoe Fluent Icons 官方图标 + 本地图片选项
    public static readonly (string Label, string Glyph)[] Icons =
    {
        ("企鹅大师", "default"), ("本地图片…", "__local__"),
        ("警示", "\uE7BA"), ("闹钟", "\uE823"), ("铃铛", "\uE91C"),
        ("信息", "\uE696"), ("成功", "\uE73D"), ("失败", "\uE711"),
        ("书本", "\uE8A1"), ("星光", "\uE734"), ("雨伞", "\uE820"),
        ("苹果", "\uE44D"), ("篮球", "\uE421"), ("主页", "\uE80F"),
        ("设置", "\uE713"), ("心形", "\uEB52"), ("音乐", "\uE8D6"),
        ("太阳", "\uE818"), ("月亮", "\uE708"), ("天气", "\uE913")
    };

    private TextBox _textBox = null!;
    private NumericUpDown _duration = null!;
    private NumericUpDown _showAnim = null!;
    private NumericUpDown _hideAnim = null!;
    private ComboBox _showUnit = null!;
    private ComboBox _hideUnit = null!;
    private ComboBox _effect = null!;
    private ColorPicker _bg = null!;
    private ColorPicker _fg = null!;
    private ComboBox _font = null!;
    private Slider _fontSize = null!;
    private ComboBox _position = null!;

    private TextBlock _circleHeader = null!;
    private CheckBox _shrinkIn = null!;
    private CheckBox _shrinkOut = null!;
    private ComboBox _iconCombo = null!;
    private TextBox _localIconPath = null!;
    private ComboBox _contentEffect = null!;
    private StackPanel _circlePanel = null!;

    private bool _loaded;
    private bool _syncingUnit;

    public AdvancedReminderSettingsControl()
    {
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(10) };

        _textBox = new TextBox { Width = 360 };
        panel.Children.Add(Row("提醒文本", _textBox));

        _duration = Num(0.5m, 99m, 0.5m, 100, "F1");
        panel.Children.Add(Row("提醒时间", _duration));

        _showAnim = Num(0.02m, 10000m, 0.1m, 120, "F0");
        _hideAnim = Num(0.02m, 10000m, 0.1m, 120, "F0");
        _showUnit = new ComboBox { Width = 80, ItemsSource = new[] { "毫秒", "秒" }, SelectedIndex = 0 };
        _hideUnit = new ComboBox { Width = 80, ItemsSource = new[] { "毫秒", "秒" }, SelectedIndex = 0 };
        panel.Children.Add(AnimRow("出现动画时长", _showAnim, _showUnit));
        panel.Children.Add(AnimRow("消失动画时长", _hideAnim, _hideUnit));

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

        // 圆圈动画区块：仅渐显渐出/打字机时显示
        _circlePanel = new StackPanel { Spacing = 8 };
        _circleHeader = new TextBlock
        {
            Text = "圆圈动画（仅渐显渐出、打字机有效）", FontSize = 14,
            FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0)
        };
        _circlePanel.Children.Add(_circleHeader);
        _shrinkIn = new CheckBox { Content = "弹入时缩小成圆圈" };
        _circlePanel.Children.Add(_shrinkIn);
        _shrinkOut = new CheckBox { Content = "弹出时也缩小成圆圈" };
        _circlePanel.Children.Add(_shrinkOut);
        _iconCombo = new ComboBox { Width = 200, ItemsSource = Icons.Select(i => i.Label).ToArray(), SelectedIndex = 0 };
        _circlePanel.Children.Add(Row("圆圈图标", _iconCombo));
        _localIconPath = new TextBox { Width = 300, IsReadOnly = true, Watermark = "未选择本地图片" };
        _circlePanel.Children.Add(Row("本地图标", _localIconPath));
        _contentEffect = new ComboBox { Width = 160, ItemsSource = new[] { "打字机", "渐显渐出" } };
        _circlePanel.Children.Add(Row("圆圈展开后内容效果", _contentEffect));
        panel.Children.Add(_circlePanel);

        Content = panel;
        AttachedToVisualTree += (_, _) => LoadFromSettings();

        _textBox.TextChanged += (_, _) => { if (_loaded) Settings.Text = _textBox.Text ?? string.Empty; };
        _duration.ValueChanged += (_, _) => { if (_loaded) Settings.DurationSeconds = ClampD(_duration.Value, .5, 99, 3); };
        _showAnim.ValueChanged += (_, _) => { if (_loaded && !_syncingUnit) Settings.ShowAnimationMs = ToMs(ClampD(_showAnim.Value, .02, 10000, 400), Math.Clamp(_showUnit.SelectedIndex, 0, 1)); };
        _hideAnim.ValueChanged += (_, _) => { if (_loaded && !_syncingUnit) Settings.HideAnimationMs = ToMs(ClampD(_hideAnim.Value, .02, 10000, 400), Math.Clamp(_hideUnit.SelectedIndex, 0, 1)); };
        _showUnit.SelectionChanged += (_, _) =>
        {
            var u = Math.Clamp(_showUnit.SelectedIndex, 0, 1);
            OnUnitChanged(u);
            if (_hideUnit.SelectedIndex != u) _hideUnit.SelectedIndex = u;
        };
        _hideUnit.SelectionChanged += (_, _) =>
        {
            var u = Math.Clamp(_hideUnit.SelectedIndex, 0, 1);
            OnUnitChanged(u);
            if (_showUnit.SelectedIndex != u) _showUnit.SelectedIndex = u;
        };
        _effect.SelectionChanged += (_, _) =>
        {
            if (!_loaded) return;
            Settings.Effect = _effect.SelectedIndex;
            UpdateCircleVisibility();
        };
        _bg.ColorChanged += (_, e) => { if (_loaded) Settings.BackgroundColor = e.NewColor; };
        _fg.ColorChanged += (_, e) => { if (_loaded) Settings.TextColor = e.NewColor; };
        _font.SelectionChanged += (_, _) => { if (_loaded) Settings.FontFamily = Fonts[Math.Clamp(_font.SelectedIndex, 0, Fonts.Length - 1)].Family; };
        _fontSize.ValueChanged += (_, e) => { if (_loaded) Settings.FontSize = (int)Math.Round(e.NewValue); };
        _position.SelectionChanged += (_, _) => { if (_loaded) Settings.Position = _position.SelectedIndex; };
        _shrinkIn.IsCheckedChanged += (_, _) => { if (_loaded) Settings.ShrinkToCircle = _shrinkIn.IsChecked == true; };
        _shrinkOut.IsCheckedChanged += (_, _) => { if (_loaded) Settings.ShrinkOnExit = _shrinkOut.IsChecked == true; };
        _iconCombo.SelectionChanged += (_, _) => OnIconSelected();
        _contentEffect.SelectionChanged += (_, _) => { if (_loaded) Settings.ContentEffect = _contentEffect.SelectedIndex; };
    }

    private int _currentUnit = 0;

    private void OnUnitChanged(int unit)
    {
        if (!_loaded || _syncingUnit || unit == _currentUnit) return;
        // 切换前：把当前显示值按旧单位换算为毫秒保存
        Settings.ShowAnimationMs = ToMs(ClampD(_showAnim.Value, .02, 10000, 400), _currentUnit);
        Settings.HideAnimationMs = ToMs(ClampD(_hideAnim.Value, .02, 10000, 400), _currentUnit);
        _currentUnit = unit;
        Settings.AnimTimeUnit = unit;
        _syncingUnit = true;
        _showAnim.FormatString = unit == 1 ? "F2" : "F0";
        _hideAnim.FormatString = unit == 1 ? "F2" : "F0";
        _showAnim.Value = (decimal)FromMs(Settings.ShowAnimationMs, unit);
        _hideAnim.Value = (decimal)FromMs(Settings.HideAnimationMs, unit);
        _showAnim.Minimum = unit == 1 ? 0.02m : 20m;
        _hideAnim.Minimum = unit == 1 ? 0.02m : 20m;
        _showAnim.Increment = unit == 1 ? 0.1m : 50m;
        _hideAnim.Increment = unit == 1 ? 0.1m : 50m;
        _syncingUnit = false;
    }

    private void OnIconSelected()
    {
        if (!_loaded) return;
        var i = Math.Clamp(_iconCombo.SelectedIndex, 0, Icons.Length - 1);
        var glyph = Icons[i].Glyph;
        if (glyph == "__local__")
        {
            _ = PickLocalIconAsync();
            return;
        }
        Settings.IconGlyph = glyph;
        Settings.IconFilePath = string.Empty;
        _localIconPath.Text = string.Empty;
    }

    private async Task PickLocalIconAsync()
    {
        try
        {
            var top = TopLevel.GetTopLevel(this);
            if (top?.StorageProvider is null) return;
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "选择本地图标",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("图片") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif" } }
                }
            });
            if (files.Count == 0)
            {
                // 取消时回退到企鹅默认
                var idx = Array.FindIndex(Icons, x => x.Glyph == "default");
                _iconCombo.SelectedIndex = idx >= 0 ? idx : 0;
                return;
            }
            var path = files[0].TryGetLocalPath() ?? string.Empty;
            Settings.IconFilePath = path;
            Settings.IconGlyph = string.Empty;
            _localIconPath.Text = path;
        }
        catch { /* 忽略 */ }
    }

    private void UpdateCircleVisibility()
    {
        // 仅渐显渐出(0)、打字机(3)显示圆圈选项
        var visible = _effect.SelectedIndex == 0 || _effect.SelectedIndex == 3;
        _circlePanel.IsVisible = visible;
    }

    private void LoadFromSettings()
    {
        if (_loaded || Settings is null) return;
        _loaded = true;
        var s = Settings;

        if (s.UsesDefaults)
        {
            var d = PluginSettingsService.Current;
            s.DurationSeconds = d.ReminderDurationSeconds;
            s.ShowAnimationMs = d.ReminderShowAnimationMs;
            s.HideAnimationMs = d.ReminderHideAnimationMs;
            s.AnimTimeUnit = d.ReminderAnimTimeUnit;
            s.Effect = d.ReminderEffect;
            s.BackgroundColor = d.ReminderBackgroundColor;
            s.TextColor = d.ReminderTextColor;
            s.FontFamily = d.ReminderFontFamily;
            s.FontSize = d.ReminderFontSize;
            s.Position = d.ReminderPosition;
            s.ShrinkToCircle = d.ReminderShrinkToCircle;
            s.ShrinkOnExit = d.ReminderShrinkOnExit;
            s.IconGlyph = d.ReminderIconGlyph;
            s.IconFilePath = d.ReminderIconFilePath;
            s.IconSize = s.FontSize;
            s.ContentEffect = d.ReminderContentEffect;
            s.UsesDefaults = false;
        }

        _textBox.Text = s.Text;
        _duration.Value = (decimal)s.DurationSeconds;
        var unit = Math.Clamp(s.AnimTimeUnit, 0, 1);
        _currentUnit = unit;
        _syncingUnit = true;
        _showUnit.SelectedIndex = unit;
        _hideUnit.SelectedIndex = unit;
        _showAnim.FormatString = unit == 1 ? "F2" : "F0";
        _hideAnim.FormatString = unit == 1 ? "F2" : "F0";
        _showAnim.Minimum = unit == 1 ? 0.02m : 20m;
        _hideAnim.Minimum = unit == 1 ? 0.02m : 20m;
        _showAnim.Increment = unit == 1 ? 0.1m : 50m;
        _hideAnim.Increment = unit == 1 ? 0.1m : 50m;
        _showAnim.Value = (decimal)FromMs(s.ShowAnimationMs, unit);
        _hideAnim.Value = (decimal)FromMs(s.HideAnimationMs, unit);
        _syncingUnit = false;
        _effect.SelectedIndex = Math.Clamp(s.Effect, 0, 3);
        _bg.Color = s.BackgroundColor;
        _fg.Color = s.TextColor;
        var fi = Array.FindIndex(Fonts, f => f.Family == (s.FontFamily ?? ""));
        _font.SelectedIndex = fi >= 0 ? fi : 0;
        _fontSize.Value = Math.Clamp(s.FontSize, 12, 72);
        _position.SelectedIndex = Math.Clamp(s.Position, 0, 3);
        _shrinkIn.IsChecked = s.ShrinkToCircle;
        _shrinkOut.IsChecked = s.ShrinkOnExit;

        if (!string.IsNullOrWhiteSpace(s.IconFilePath))
        {
            var localIdx = Array.FindIndex(Icons, x => x.Glyph == "__local__");
            _iconCombo.SelectedIndex = localIdx;
            _localIconPath.Text = s.IconFilePath;
        }
        else
        {
            var iconIdx = Array.FindIndex(Icons, i => i.Glyph == (s.IconGlyph ?? string.Empty));
            _iconCombo.SelectedIndex = iconIdx >= 0 ? iconIdx : 0;
            _localIconPath.Text = string.Empty;
        }
        _contentEffect.SelectedIndex = Math.Clamp(s.ContentEffect, 0, 1);
        UpdateCircleVisibility();
    }

    private static double ToMs(double value, int unit) => unit == 1 ? value * 1000.0 : value;
    private static double FromMs(double ms, int unit) => unit == 1 ? ms / 1000.0 : ms;

    private static NumericUpDown Num(decimal min, decimal max, decimal inc, int width, string? fmt = null)
    {
        var n = new NumericUpDown { Minimum = min, Maximum = max, Increment = inc, Width = width };
        if (!string.IsNullOrEmpty(fmt)) n.FormatString = fmt;
        n.Value = min;
        return n;
    }

    private static double ClampD(decimal? v, double min, double max, double fallback) =>
        v is null ? fallback : Math.Clamp((double)v.Value, min, max);

    private static Control AnimRow(string label, Control number, Control unit)
    {
        var box = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        box.Children.Add(number);
        box.Children.Add(unit);
        return Row(label, box);
    }

    private static Control Row(string label, Control control)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4)
        };
        panel.Children.Add(new TextBlock { Text = label, Width = 130, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(control);
        return panel;
    }
}
