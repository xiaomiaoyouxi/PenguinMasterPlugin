using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 高级计时关闭应用 / 高级计时息屏 的设置控件。
/// 支持自由选择时间单位（秒/分钟/小时），可设置 10 秒等短倒计时。
/// 注意：ActionSettingsControlBase.Settings 由 ClassIsland 在构造之后注入，
/// 因此所有 Settings 访问都延迟到 AttachedToVisualTree 之后。
/// </summary>
public class TimedActionSettingsControl : ActionSettingsControlBase<TimedActionSettings>
{
    private readonly NumericUpDown _valueInput;
    private readonly ComboBox _unitCombo;
    private bool _loaded;

    public TimedActionSettingsControl()
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(10) };

        var inputPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };
        inputPanel.Children.Add(new TextBlock
        {
            Text = "初始倒计时：",
            VerticalAlignment = VerticalAlignment.Center
        });

        _valueInput = new NumericUpDown
        {
            Width = 100,
            Minimum = 1,
            Maximum = 86400,
            Increment = 1,
            Value = 1   // 防止 ConvertValueToText() 在附加可视树时因 Value 为 null 抛 NRE
        };
        _unitCombo = new ComboBox
        {
            Width = 100,
            ItemsSource = new[] { "秒", "分钟", "小时" }
        };
        inputPanel.Children.Add(_valueInput);
        inputPanel.Children.Add(_unitCombo);
        panel.Children.Add(inputPanel);

        panel.Children.Add(new TextBlock
        {
            Text = "启动后显示倒计时窗口，可点「已阅」收起到悬浮窗，或选择延迟1分钟 / 延迟3分钟 / 取消。",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray
        });

        Content = panel;

        // Settings 在构造后才注入，事件里延迟访问并做防空
        _valueInput.ValueChanged += (_, _) =>
        {
            if (!_loaded || Settings is null) return;
            Settings.Value = (int)(_valueInput.Value ?? 1);
        };
        _unitCombo.SelectionChanged += (_, _) =>
        {
            if (!_loaded || Settings is null) return;
            Settings.Unit = _unitCombo.SelectedIndex;
        };
        AttachedToVisualTree += (_, _) => LoadFromSettings();
    }

    private void LoadFromSettings()
    {
        if (_loaded || Settings is null) return;
        _loaded = true;
        _unitCombo.SelectedIndex = Math.Clamp(Settings.Unit, 0, 2);
        _valueInput.Value = Math.Clamp(Settings.Value, 1, 86400);
    }
}
