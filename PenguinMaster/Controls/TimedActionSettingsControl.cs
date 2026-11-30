using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 高级计时关闭应用 / 高级计时息屏 的设置控件。
/// </summary>
public class TimedActionSettingsControl : ActionSettingsControlBase<TimedActionSettings>
{
    private readonly NumericUpDown _minutesInput;

    public TimedActionSettingsControl()
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(10) };

        var minutesPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };

        minutesPanel.Children.Add(new TextBlock
        {
            Text = "初始倒计时（分钟）：",
            VerticalAlignment = VerticalAlignment.Center
        });

        _minutesInput = new NumericUpDown
        {
            Width = 120,
            Minimum = 1,
            Maximum = 1440,
            Increment = 1
        };
        _minutesInput.ValueChanged += (_, _) => { Settings.Minutes = (int)(_minutesInput.Value ?? 2); };
        minutesPanel.Children.Add(_minutesInput);

        panel.Children.Add(minutesPanel);
        panel.Children.Add(new TextBlock
        {
            Text = "启动后显示倒计时窗口，可在右上角取消，或选择延迟1分钟 / 延迟3分钟。",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray
        });

        Content = panel;
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _minutesInput.Value = Settings.Minutes;
    }
}
