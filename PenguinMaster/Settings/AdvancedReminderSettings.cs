using Avalonia.Media;

namespace PenguinMaster.Settings;

/// <summary>
/// 高级提醒行动设置。
/// </summary>
public class AdvancedReminderSettings
{
    /// <summary>提醒文本。</summary>
    public string Text { get; set; } = "即将下课，请做好准备";

    /// <summary>提醒显示时长（秒），范围 0.5~99。</summary>
    public double DurationSeconds { get; set; } = 3.0;

    /// <summary>出现动画时长（毫秒，可小数）。</summary>
    public double ShowAnimationMs { get; set; } = 900;

    /// <summary>消失动画时长（毫秒，可小数）。</summary>
    public double HideAnimationMs { get; set; } = 700;

    /// <summary>动画时长单位：0-毫秒 1-秒。仅影响设置页显示，内部一律按毫秒存储。</summary>
    public int AnimTimeUnit { get; set; } = 0;

    /// <summary>特效：0-渐显渐出 1-弹入弹出 2-滑入滑出 3-打字机。</summary>
    public int Effect { get; set; } = 0;

    /// <summary>背景颜色。</summary>
    public Color BackgroundColor { get; set; } = Color.FromArgb(220, 30, 30, 30);

    /// <summary>文字颜色。</summary>
    public Color TextColor { get; set; } = Color.FromArgb(255, 255, 255, 255);

    /// <summary>字体名称。空字符串表示系统默认。</summary>
    public string FontFamily { get; set; } = "Microsoft YaHei";

    /// <summary>字体大小（体型大小）。</summary>
    public int FontSize { get; set; } = 28;

    /// <summary>提醒位置：0-屏幕上方 1-屏幕下方 2-屏幕左侧 3-屏幕右侧。</summary>
    public int Position { get; set; } = 0;

    /// <summary>弹入时缩小成圆圈（仅弹入弹出/滑入滑出有效）。</summary>
    public bool ShrinkToCircle { get; set; } = false;

    /// <summary>弹出（消失）时缩小成圆圈。</summary>
    public bool ShrinkOnExit { get; set; } = false;

    /// <summary>图标动画内官方图标字形（ClassIsland 官方图标字体）。"default"=企鹅抠图，其它=官方字形，空=默认。</summary>
    public string IconGlyph { get; set; } = "default";

    /// <summary>圆圈内本地图标文件路径。非空时优先于官方字形。</summary>
    public string IconFilePath { get; set; } = string.Empty;

    /// <summary>圆圈内图标大小。默认等于字体大小。</summary>
    public int IconSize { get; set; } = 28;

    /// <summary>圆圈展开后内容出现效果：0-打字机 1-渐显渐出。</summary>
    public int ContentEffect { get; set; } = 1;

    /// <summary>是否尚未套用全局默认值。新建行动为 true，首次加载设置页后套用并置 false。</summary>
    public bool UsesDefaults { get; set; } = true;

    /// <summary>从全局默认值创建（文本由行动自身指定）。</summary>
    public static AdvancedReminderSettings FromDefaults(PluginSettings d, string text) => new()
    {
        Text = text,
        DurationSeconds = d.ReminderDurationSeconds,
        ShowAnimationMs = d.ReminderShowAnimationMs,
        HideAnimationMs = d.ReminderHideAnimationMs,
        AnimTimeUnit = d.ReminderAnimTimeUnit,
        Effect = d.ReminderEffect,
        BackgroundColor = d.ReminderBackgroundColor,
        TextColor = d.ReminderTextColor,
        FontFamily = d.ReminderFontFamily,
        FontSize = d.ReminderFontSize,
        Position = d.ReminderPosition,
        ShrinkToCircle = d.ReminderShrinkToCircle,
        ShrinkOnExit = d.ReminderShrinkOnExit,
        IconGlyph = d.ReminderIconGlyph,
        IconFilePath = d.ReminderIconFilePath,
        IconSize = d.ReminderFontSize,
        ContentEffect = d.ReminderContentEffect
    };
}
