using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 高级提醒行动设置控件。
/// Settings 由 ClassIsland 在构造后注入，所有访问延迟到 AttachedToVisualTree。
/// </summary>
public class AdvancedReminderSettingsControl : ActionSettingsControlBase<AdvancedReminderSettings>
{
    // 字体下拉项 ↔ Settings.FontFamily 的映射
    private static readonly (string Label, string Family)[] Fonts =
    {
        ("微软雅黑", "Microsoft YaHei"),
        ("宋体", "SimSun"),
        ("黑体", "SimHei"),
        ("楷体", "KaiTi"),
        ("等线", "DengXian"),
        ("Arial", "Arial"),
        ("Segoe UI", "Segoe UI"),
        ("系统默认", "")
    };

    private TextBox _textBox = null!;
    private NumericUpDown _durationInput = null!;
    private ComboBox _effectCombo = null!;
    private ColorPicker _bgPicker = null!;
    private ColorPicker _fgPicker = null!;
    private Slider _fontSizeSlider = null!;
    private ComboBox _fontCombo = null!;
    private ComboBox _positionCombo = null!;
    private bool _loaded;

    public AdvancedReminderSettingsControl()
    {
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(10) };

        _textBox = new TextBox { Width = 360, AcceptsReturn = false };
        panel.Children.Add(Row("提醒文本", _textBox));

        _durationInput = new NumericUpDown
        {
            Width = 100, Minimum = 0.5m, Maximum = 99m, Increment = 0.5m, FormatString = "F1"
        };
        panel.Children.Add(Row("提醒时间（秒，0.5~99）", _durationInput));

        _effectCombo = new ComboBox
        {
            Width = 160,
            ItemsSource = new[] { "渐显渐出", "弹入弹出", "滑入滑出", "打字机" }
        };
        panel.Children.Add(Row("淡入淡出特效", _effectCombo));

        _bgPicker = new ColorPicker { Width = 120 };
        panel.Children.Add(Row("背景颜色", _bgPicker));

        _fgPicker = new ColorPicker { Width = 120 };
        panel.Children.Add(Row("文字颜色", _fgPicker));

        _fontCombo = new ComboBox
        {
            Width = 200,
            ItemsSource = Fonts.Select(f => f.Label).ToArray()
        };
        panel.Children.Add(Row("字体", _fontCombo));

        _fontSizeSlider = new Slider { Minimum = 12, Maximum = 72, Width = 220 };
        panel.Children.Add(Row("字体大小", _fontSizeSlider));

        _positionCombo = new ComboBox
        {
            Width = 200,
            ItemsSource = new[] { "屏幕上方", "屏幕下方", "屏幕左侧", "屏幕右侧" }
        };
        panel.Children.Add(Row("提醒位置", _positionCombo));

        Content = panel;

        AttachedToVisualTree += (_, _) => LoadFromSettings();

        _textBox.TextChanged += (_, _) => { if (_loaded) Settings.Text = _textBox.Text ?? string.Empty; };
        _durationInput.ValueChanged += (_, _) =>
        {
            if (_loaded) Settings.DurationSeconds = Math.Clamp((double)(_durationInput.Value ?? 3), 0.5, 99);
        };
        _effectCombo.SelectionChanged += (_, _) => { if (_loaded) Settings.Effect = _effectCombo.SelectedIndex; };
        _bgPicker.ColorChanged += (_, e) => { if (_loaded) Settings.BackgroundColor = e.NewColor; };
        _fgPicker.ColorChanged += (_, e) => { if (_loaded) Settings.TextColor = e.NewColor; };
        _fontCombo.SelectionChanged += (_, _) =>
        {
            if (!_loaded) return;
            var i = Math.Clamp(_fontCombo.SelectedIndex, 0, Fonts.Length - 1);
            Settings.FontFamily = Fonts[i].Family;
        };
        _fontSizeSlider.ValueChanged += (_, e) => { if (_loaded) Settings.FontSize = (int)Math.Round(e.NewValue); };
        _positionCombo.SelectionChanged += (_, _) => { if (_loaded) Settings.Position = _positionCombo.SelectedIndex; };
    }

    private void LoadFromSettings()
    {
        if (_loaded || Settings is null) return;
        _loaded = true;
        _textBox.Text = Settings.Text;
        _durationInput.Value = (decimal)Math.Clamp(Settings.DurationSeconds, 0.5, 99);
        _effectCombo.SelectedIndex = Math.Clamp(Settings.Effect, 0, 3);
        _bgPicker.Color = Settings.BackgroundColor;
        _fgPicker.Color = Settings.TextColor;
        var fontIndex = Array.FindIndex(Fonts, f => f.Family == (Settings.FontFamily ?? string.Empty));
        _fontCombo.SelectedIndex = fontIndex >= 0 ? fontIndex : 0;
        _fontSizeSlider.Value = Math.Clamp(Settings.FontSize, 12, 72);
        _positionCombo.SelectedIndex = Math.Clamp(Settings.Position, 0, 3);
    }

    private static Control Row(string label, Control control)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4)
        };
        panel.Children.Add(new TextBlock { Text = label, Width = 180, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(control);
        return panel;
    }
}
