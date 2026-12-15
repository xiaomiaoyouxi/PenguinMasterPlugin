using Avalonia.Controls;
using Avalonia.Layout;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Triggers;

namespace PenguinMaster.Controls;

/// <summary>
/// 「距离下课/上课还剩 N 秒」触发器设置控件。
/// </summary>
public class CountdownReminderSettingsControl : TriggerSettingsControlBase<CountdownReminderSettings>
{
    private readonly NumericUpDown _secondsInput;
    private bool _loaded;

    public CountdownReminderSettingsControl()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Avalonia.Thickness(10)
        };
        panel.Children.Add(new TextBlock
        {
            Text = "剩余秒数：", VerticalAlignment = VerticalAlignment.Center
        });
        _secondsInput = new NumericUpDown
        {
            Width = 120, Minimum = 1, Maximum = 3600, Increment = 1, Value = 1
        };
        panel.Children.Add(_secondsInput);
        Content = panel;

        AttachedToVisualTree += (_, _) =>
        {
            if (_loaded || Settings is null) return;
            _loaded = true;
            _secondsInput.Value = Math.Clamp(Settings.Seconds, 1, 3600);
        };
        _secondsInput.ValueChanged += (_, _) =>
        {
            if (_loaded) Settings.Seconds = (int)(_secondsInput.Value ?? 60);
        };
    }
}
