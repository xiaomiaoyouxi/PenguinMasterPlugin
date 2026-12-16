using Avalonia;
using Avalonia.Controls;
using ClassIsland.Core.Abstractions.Controls;
using PenguinMaster.Services;
using PenguinMaster.Settings;
using PenguinMaster.Views;

namespace PenguinMaster.Controls;

/// <summary>
/// 高级提醒在自动化面板中的精简入口：一个「进入设置」按钮。
/// 完整编辑表单位于独立的 AdvancedReminderSettingsWindow 中，
/// 既缩短自动化面板，又给设置页更大的自由度。
/// </summary>
public class AdvancedReminderSettingsControl : ActionSettingsControlBase<AdvancedReminderSettings>
{
    // 字体列表（供专用设置窗口与插件设置页共用）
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

    private readonly TextBlock _summary;

    public AdvancedReminderSettingsControl()
    {
        var button = new Button { Content = "进入设置", Width = 160, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        button.Click += (_, _) => OpenEditor();

        _summary = new TextBlock
        {
            Text = "", TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Margin = new Avalonia.Thickness(0, 4, 0, 0)
        };

        Content = new StackPanel
        {
            Spacing = 8,
            Children = { button, _summary }
        };
        AttachedToVisualTree += (_, _) => RefreshSummary();
    }

    private void RefreshSummary()
    {
        var s = Settings;
        if (s is null) return;
        _summary.Text = $"文本：{s.Text}    时长：{s.DurationSeconds:0.#} 秒    位置：{PositionName(s.Position)}";
    }

    private static string PositionName(int p) => p switch
    {
        1 => "屏幕下方", 2 => "屏幕左侧", 3 => "屏幕右侧", _ => "屏幕上方"
    };

    private void OpenEditor()
    {
        var settings = Settings;
        if (settings is null) return;

        // 首次进入时套用全局默认值（原控件在加载时完成的逻辑移到这里）
        if (settings.UsesDefaults)
        {
            var d = PluginSettingsService.Current;
            settings.DurationSeconds = d.ReminderDurationSeconds;
            settings.ShowAnimationMs = d.ReminderShowAnimationMs;
            settings.HideAnimationMs = d.ReminderHideAnimationMs;
            settings.AnimTimeUnit = d.ReminderAnimTimeUnit;
            settings.Effect = d.ReminderEffect;
            settings.BackgroundColor = d.ReminderBackgroundColor;
            settings.TextColor = d.ReminderTextColor;
            settings.FontFamily = d.ReminderFontFamily;
            settings.FontSize = d.ReminderFontSize;
            settings.Position = d.ReminderPosition;
            settings.ShrinkToCircle = d.ReminderShrinkToCircle;
            settings.ShrinkOnExit = d.ReminderShrinkOnExit;
            settings.IconGlyph = d.ReminderIconGlyph;
            settings.IconFilePath = d.ReminderIconFilePath;
            settings.IconSize = settings.FontSize;
            settings.ContentEffect = d.ReminderContentEffect;
            settings.UsesDefaults = false;
        }

        var window = new AdvancedReminderSettingsWindow(settings);
        var owner = TopLevel.GetTopLevel(this) as Window;
        window.Closed += (_, _) => RefreshSummary();
        if (owner is not null)
            _ = window.ShowDialog(owner);
        else
            window.Show();
    }
}
