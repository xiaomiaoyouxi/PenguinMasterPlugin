using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace PenguinMaster.Views;

/// <summary>
/// 企鹅大师设置页：展示各版本更新公告。
/// </summary>
[SettingsPageInfo("penguinmaster.settings.main", "企鹅大师", "\uE079", "\uE079")]
public class PenguinMasterSettingsPage : SettingsPageBase
{
    public PenguinMasterSettingsPage()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(12) };

        panel.Children.Add(new TextBlock
        {
            Text = "企鹅大师 ClassIsland 超级插件 — 更新公告",
            FontSize = 20,
            FontWeight = FontWeight.SemiBold
        });

        // 按版本从新到旧排列
        AddVersion(panel, "1.1.7", new[]
        {
            "弹入弹出特效改为从屏幕边缘滑入/滑出。",
            "高级提醒新增字体选择；位置新增屏幕左侧、屏幕右侧。",
            "修复提醒在希沃白板上位置偏移：改为按屏幕工作区精确定位，并动态探测主界面高度。",
            "修复 HTA 无法执行：恢复可见窗口以可靠触发 onload。",
            "新增自动化触发器：距离下课/上课还剩 N 秒。",
            "设置中新增本页面，展示各版本更新公告。"
        });
        AddVersion(panel, "1.1.6", new[]
        {
            "关闭/息屏 HTA 改回桌面希沃原版核心逻辑，去掉等待与保护检测。",
            "新增高级提醒自动化（文本/时长/特效/颜色/字号/位置）。"
        });
        AddVersion(panel, "1.1.4", new[]
        {
            "下课倒计时三项元素（连接词/进度条/数值）可分别设置颜色。",
            "修复旧配置下倒计时误变为 1 秒的问题。"
        });
        AddVersion(panel, "1.1.0", new[]
        {
            "高级计时倒计时可自由选择单位（秒/分/时）。",
            "新增立即关闭应用、立即息屏自动化。",
            "关闭应用时包含文件资源管理器。"
        });
        AddVersion(panel, "1.0.35", new[]
        {
            "关闭应用与息屏改用无窗口 HTA 执行。",
            "修复设置页无法加载的问题。"
        });

        scroll.Content = panel;
        Content = scroll;
    }

    private static void AddVersion(StackPanel parent, string version, string[] items)
    {
        parent.Children.Add(new TextBlock
        {
            Text = $"v{version}",
            FontSize = 16,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 120, 212)),
            Margin = new Thickness(0, 6, 0, 0)
        });
        foreach (var item in items)
        {
            parent.Children.Add(new TextBlock
            {
                Text = "• " + item,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16, 2, 0, 0)
            });
        }
    }
}
