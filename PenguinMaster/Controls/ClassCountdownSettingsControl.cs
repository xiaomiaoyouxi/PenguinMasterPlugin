using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 下课倒计时组件设置控件（纯代码构建）。
/// </summary>
public class ClassCountdownSettingsControl : ComponentBase<ClassCountdownSettings>
{
    private readonly TextBox _prefixBox;
    private readonly CheckBox _showSubjectBox;

    public ClassCountdownSettingsControl()
    {
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(10) };

        _prefixBox = new TextBox { Width = 200, PlaceholderText = "距离下课" };
        _prefixBox.TextChanged += (_, _) => Settings.PrefixText = _prefixBox.Text ?? "距离下课";

        var prefixPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        prefixPanel.Children.Add(new TextBlock
        {
            Text = "前缀文字：",
            VerticalAlignment = VerticalAlignment.Center
        });
        prefixPanel.Children.Add(_prefixBox);
        panel.Children.Add(prefixPanel);

        _showSubjectBox = new CheckBox { Content = "显示当前课程名称" };
        _showSubjectBox.IsCheckedChanged += (_, _) => Settings.ShowSubjectName = _showSubjectBox.IsChecked == true;
        panel.Children.Add(_showSubjectBox);

        panel.Children.Add(new TextBlock
        {
            Text = "倒计时按 ClassIsland 当前课表与时间表实时计算。",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray
        });

        Content = panel;
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _prefixBox.Text = Settings.PrefixText;
        _showSubjectBox.IsChecked = Settings.ShowSubjectName;
    }
}
