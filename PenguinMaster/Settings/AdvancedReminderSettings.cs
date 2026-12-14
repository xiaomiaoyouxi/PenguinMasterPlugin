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
}
