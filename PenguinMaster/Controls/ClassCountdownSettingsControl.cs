using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 下课倒计时组件设置控件。
/// 设置项参照 ClassIsland 原版倒计时组件：显示内容、强调色、字体大小。
/// 采用纯代码构建，避免 XAML 编译依赖。
/// </summary>
public class ClassCountdownSettingsControl : ComponentBase<ClassCountdownSettings>
{
    public ClassCountdownSettingsControl()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(12) };

        panel.Children.Add(Section("显示内容", "要在组件上显示的信息"));
        panel.Children.Add(CheckSetting("进度条", "显示进度环或进度条", Settings.ShowProgress,
            v => Settings.ShowProgress = v));

        var modeCombo = new ComboBox
        {
            Width = 120,
            ItemsSource = new[] { "进度环", "进度条" },
            SelectedIndex = Settings.ProgressBarMode
        };
        modeCombo.SelectionChanged += (_, _) => Settings.ProgressBarMode = modeCombo.SelectedIndex;
        panel.Children.Add(RowSetting("进度条样式", modeCombo));

        panel.Children.Add(CheckSetting("倒计时连接词", "显示连接词（如「还有」）", !Settings.IsCompactModeEnabled,
            v => Settings.IsCompactModeEnabled = !v));

        var connectorBox = new TextBox { Text = Settings.CountDownConnector, Width = 160 };
        connectorBox.TextChanged += (_, _) => Settings.CountDownConnector = connectorBox.Text ?? "还有";
        panel.Children.Add(RowSetting("倒计时连接词", connectorBox));

        var formatBox = new TextBox { Text = Settings.CustomStringFormat, Width = 220 };
        formatBox.TextChanged += (_, _) => Settings.CustomStringFormat = formatBox.Text ?? "%d天%h时%m分%s秒";
        panel.Children.Add(RowSetting("倒计时格式", formatBox));

        var nameBox = new TextBox { Text = Settings.CountDownName, Width = 160 };
        nameBox.TextChanged += (_, _) => Settings.CountDownName = nameBox.Text ?? "下课";
        panel.Children.Add(RowSetting("事件名称", nameBox));

        panel.Children.Add(CheckSetting("进度反向", "进度条从终点向起点填充", Settings.IsProgressInverted,
            v => Settings.IsProgressInverted = v));

        panel.Children.Add(new Separator { Margin = new Thickness(0, 10) });
        panel.Children.Add(Section("强调色", "事件名称和倒计时的字体颜色"));

        var colorPicker = new ColorPicker { Color = Settings.FontColor, Width = 120 };
        colorPicker.ColorChanged += (_, e) =>
        {
            Settings.FontColor = e.NewColor;
            Settings.IsConnectorColorEmphasized = true;
        };
        panel.Children.Add(RowSetting("字体颜色", colorPicker));

        panel.Children.Add(CheckSetting("进度条使用强调色", "启用后，进度条使用选定的主题色作为主色；否则使用应用主题色。",
            Settings.UseAccentOnProgressBar, v => Settings.UseAccentOnProgressBar = v));

        panel.Children.Add(CheckSetting("倒计时连接词使用强调颜色", "启用后，倒计时连接词颜色与字体颜色一致，否则为默认颜色。",
            Settings.IsConnectorColorEmphasized, v => Settings.IsConnectorColorEmphasized = v));

        panel.Children.Add(new Separator { Margin = new Thickness(0, 10) });
        panel.Children.Add(Section("字体大小", "事件名称和倒计时的字体大小"));

        var fontSizeSlider = new Slider { Minimum = 10, Maximum = 40, Value = Settings.FontSize, Width = 220 };
        fontSizeSlider.ValueChanged += (_, e) => Settings.FontSize = (int)Math.Round(e.NewValue);
        panel.Children.Add(RowSetting("字体大小", fontSizeSlider));

        panel.Children.Add(new TextBlock
        {
            Text = "格式占位符：%d天 %h时 %m分 %s秒；%D/%H/%M/%S 为总量；%P/%p/%L 为百分比。",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 10, 0, 0)
        });

        scroll.Content = panel;
        Content = scroll;
    }

    private static Control Section(string title, string description)
    {
        var stack = new StackPanel { Spacing = 2, Margin = new Thickness(0, 8, 0, 4) };
        stack.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, FontSize = 15 });
        stack.Children.Add(new TextBlock
        {
            Text = description,
            Foreground = Brushes.Gray,
            FontSize = 12
        });
        return stack;
    }

    private static Control CheckSetting(string title, string description, bool checkedValue, Action<bool> onChanged)
    {
        var check = new CheckBox { IsChecked = checkedValue, Content = title, VerticalAlignment = VerticalAlignment.Center };
        check.IsCheckedChanged += (_, _) => onChanged(check.IsChecked == true);
        var stack = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4) };
        stack.Children.Add(check);
        stack.Children.Add(new TextBlock
        {
            Text = description,
            Foreground = Brushes.Gray,
            FontSize = 12,
            Margin = new Thickness(26, 0, 0, 0)
        });
        return stack;
    }

    private static Control RowSetting(string label, Control control)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 4)
        };
        panel.Children.Add(new TextBlock { Text = label, Width = 180, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(control);
        return panel;
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        // 设置值已在构造时从 Settings 读取；此处保留钩子以兼容初始化时机。
    }
}
