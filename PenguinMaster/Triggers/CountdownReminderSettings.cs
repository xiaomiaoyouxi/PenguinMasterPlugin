namespace PenguinMaster.Triggers;

/// <summary>
/// 距离下课/上课还剩 N 秒触发器的设置。
/// </summary>
public class CountdownReminderSettings
{
    /// <summary>剩余秒数阈值（整数秒）。</summary>
    public int Seconds { get; set; } = 60;
}
