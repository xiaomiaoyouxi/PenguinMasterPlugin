namespace PenguinMaster.Settings;

/// <summary>
/// 高级计时关闭应用 / 高级计时息屏 共用的行动设置。
/// </summary>
public class TimedActionSettings
{
    /// <summary>
    /// 倒计时数值。
    /// </summary>
    public int Value { get; set; } = 2;

    /// <summary>
    /// 时间单位：0-秒 1-分钟 2-小时。
    /// </summary>
    public int Unit { get; set; } = 1;

    /// <summary>
    /// 兼容旧配置的分钟属性：优先使用新的 Value/Unit。
    /// </summary>
    public int Minutes
    {
        get => Unit switch
        {
            0 => (int)Math.Ceiling(Value / 60.0),
            2 => Value * 60,
            _ => Value
        };
        set
        {
            if (Unit == 1) Value = value;
        }
    }

    /// <summary>
    /// 按当前单位换算为秒数（至少 1 秒）。
    /// </summary>
    public int ToSeconds()
    {
        var v = Math.Max(1, Value);
        var seconds = Unit switch
        {
            0 => v,             // 秒
            2 => v * 3600,      // 小时
            _ => v * 60         // 分钟
        };
        return Math.Max(1, seconds);
    }
}
