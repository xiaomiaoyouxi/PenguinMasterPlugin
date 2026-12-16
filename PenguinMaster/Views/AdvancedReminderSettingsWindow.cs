using Avalonia.Controls;
using Avalonia.Layout;
using PenguinMaster.Controls;
using PenguinMaster.Settings;

namespace PenguinMaster.Views;

/// <summary>
/// 高级提醒专用设置窗口。与自动化面板分离，提供更大的编辑空间。
/// 设置直接写入传入的 Settings 对象，ClassIsland 会自动持久化。
/// </summary>
public sealed class AdvancedReminderSettingsWindow : Window
{
    public AdvancedReminderSettingsWindow(AdvancedReminderSettings settings)
    {
        Title = "高级提醒设置";
        Width = 560;
        Height = 720;
        MinWidth = 480;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var done = new Button { Content = "完成", Width = 100, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(0, 8, 0, 0) };
        done.Click += (_, _) => Close();

        var dock = new DockPanel { LastChildFill = true };
        dock.Children.Add(done);
        DockPanel.SetDock(done, Dock.Bottom);
        dock.Children.Add(new ScrollViewer { Content = new AdvancedReminderEditor(settings) });
        Content = dock;
    }
}
