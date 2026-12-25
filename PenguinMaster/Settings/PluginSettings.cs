using Avalonia.Media;

namespace PenguinMaster.Settings;

/// <summary>
/// 企鹅大师插件全局设置：保存高级提醒的默认值。
/// 存放于插件配置目录，由设置页编辑，高级提醒新建时读取。
/// </summary>
public class PluginSettings
{
    /// <summary>高级提醒默认文本（不可在设置页修改，保留占位）。</summary>
    public string ReminderText { get; set; } = "即将下课，请做好准备";

    /// <summary>默认提醒时长（秒）。</summary>
    public double ReminderDurationSeconds { get; set; } = 3.0;

    /// <summary>默认出现动画时长（毫秒）。</summary>
    public double ReminderShowAnimationMs { get; set; } = 900;

    /// <summary>默认消失动画时长（毫秒）。</summary>
    public double ReminderHideAnimationMs { get; set; } = 700;

    /// <summary>默认动画时长单位：0-毫秒 1-秒。</summary>
    public int ReminderAnimTimeUnit { get; set; } = 0;

    /// <summary>默认特效：0-渐显渐出 1-弹入弹出 2-滑入滑出 3-打字机。</summary>
    public int ReminderEffect { get; set; } = 0;

    /// <summary>默认背景颜色。</summary>
    public Color ReminderBackgroundColor { get; set; } = Color.FromArgb(220, 30, 30, 30);

    /// <summary>默认文字颜色。</summary>
    public Color ReminderTextColor { get; set; } = Color.FromArgb(255, 255, 255, 255);

    /// <summary>默认字体。</summary>
    public string ReminderFontFamily { get; set; } = "Microsoft YaHei";

    /// <summary>默认字体大小。</summary>
    public int ReminderFontSize { get; set; } = 28;

    /// <summary>默认位置：0-上 1-下 2-左 3-右。</summary>
    public int ReminderPosition { get; set; } = 0;

    /// <summary>弹入时是否缩小成圆圈。</summary>
    public bool ReminderShrinkToCircle { get; set; } = false;

    /// <summary>弹出时是否缩小成圆圈。</summary>
    public bool ReminderShrinkOnExit { get; set; } = false;

    /// <summary>图标动画内官方图标字形（ClassIsland 官方图标字体）。"default"=企鹅抠图。</summary>
    public string ReminderIconGlyph { get; set; } = "default";

    /// <summary>圆圈内本地图标文件路径。非空优先于官方字形。</summary>
    public string ReminderIconFilePath { get; set; } = string.Empty;

    /// <summary>圆圈内图标大小。默认等于字体大小。</summary>
    public int ReminderIconSize { get; set; } = 28;

    /// <summary>圆圈展开后内容出现效果：0-打字机 1-渐显渐出。</summary>
    public int ReminderContentEffect { get; set; } = 1;
}
