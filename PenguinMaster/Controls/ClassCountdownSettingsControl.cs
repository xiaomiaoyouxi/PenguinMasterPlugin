using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Controls;

/// <summary>
/// 下课倒计时组件设置控件。
/// 时间完全由课表自动计算，不提供起始/结束日期设置。
/// 注意：ComponentBase.Settings 由 ClassIsland 在构造之后注入（SettingsInternal），
/// 因此所有对 Settings 的访问必须延迟到 AttachedToVisualTree 之后，否则构造函数里会 NRE
/// 导致设置页永远显示「加载中」。
/// </summary>
public class ClassCountdownSettingsControl : ComponentBase<ClassCountdownSettings>
{
    private bool _built;

    public ClassCountdownSettingsControl()
    {
        // 构造函数里不能访问 Settings —— 此时 SettingsInternal 尚未注入。
        // 仅挂接事件，等控件被附加到可视树（Settings 已就绪）再构建 UI。
        AttachedToVisualTree += (_, _) => BuildUI();
    }

    private void BuildUI()
    {
        if (_built) return;
        if (Settings is null) return;
        _built = true;

        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(12) };

        panel.Children.Add(Section("显示内容", "要在组件上显示的信息"));

        var formatBox = new TextBox { Text = Settings.CustomStringFormat, Width = 240 };
        formatBox.TextChanged += (_, _) => Settings.CustomStringFormat = formatBox.Text ?? "%d天%h时%m分%s秒";
        panel.Children.Add(RowSetting("倒计时格式", formatBox));

        var connectorBox = new TextBox { Text = Settings.CountDownConnector, Width = 160 };
        connectorBox.TextChanged += (_, _) => Settings.CountDownConnector = connectorBox.Text ?? "还有";
        panel.Children.Add(RowSetting("连接词内容", connectorBox));

        var nameBox = new TextBox { Text = Settings.CountDownName, Width = 160 };
        nameBox.TextChanged += (_, _) => Settings.CountDownName = nameBox.Text ?? "下课";
        panel.Children.Add(RowSetting("事件名称", nameBox));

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

        panel.Children.Add(CheckSetting("倒计时连接词", "显示连接词", !Settings.IsCompactModeEnabled,
            v => Settings.IsCompactModeEnabled = !v));
        panel.Children.Add(CheckSetting("进度反向", "进度条从终点向起点填充", Settings.IsProgressInverted,
            v => Settings.IsProgressInverted = v));

        panel.Children.Add(new Separator { Margin = new Thickness(0, 10) });
        panel.Children.Add(Section("颜色", "各元素颜色可分别设置"));

        var nameColorPicker = new ColorPicker { Color = Settings.FontColor, Width = 120 };
        nameColorPicker.ColorChanged += (_, e) => Settings.FontColor = e.NewColor;
        panel.Children.Add(RowSetting("事件名称颜色", nameColorPicker));

        var connectorColorPicker = new ColorPicker { Color = Settings.ConnectorColor, Width = 120 };
        connectorColorPicker.ColorChanged += (_, e) => Settings.ConnectorColor = e.NewColor;
        panel.Children.Add(RowSetting("倒计时连接词颜色", connectorColorPicker));

        var progressColorPicker = new ColorPicker { Color = Settings.ProgressColor, Width = 120 };
        progressColorPicker.ColorChanged += (_, e) => Settings.ProgressColor = e.NewColor;
        panel.Children.Add(RowSetting("倒计时进度条颜色", progressColorPicker));

        var valueColorPicker = new ColorPicker { Color = Settings.ValueColor, Width = 120 };
        valueColorPicker.ColorChanged += (_, e) => Settings.ValueColor = e.NewColor;
        panel.Children.Add(RowSetting("倒计时数值颜色", valueColorPicker));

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
        stack.Children.Add(new TextBlock { Text = description, Foreground = Brushes.Gray, FontSize = 12 });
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
            Text = description, Foreground = Brushes.Gray, FontSize = 12, Margin = new Thickness(26, 0, 0, 0)
        });
        return stack;
    }

    private static Control RowSetting(string label, Control control)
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
