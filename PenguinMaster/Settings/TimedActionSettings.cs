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
            // 旧配置反序列化时走这里，记录原本的分钟值供 ToSeconds 兼容
            if (value > 0) MinutesLegacy = value;
            if (Unit == 1) Value = value;
        }
    }

    /// <summary>
    /// 按当前单位换算为秒数（至少 1 秒）。
    /// </summary>
    public int ToSeconds()
    {
        // 兼容旧配置：旧格式只有 Minutes 字段，反序列化后 Value=0 且 Unit=0(秒)，
        // 若不处理会得到「1 秒」导致倒计时瞬间结束、看起来毫无反应。
        // 此时按旧语义「分钟」换算。
        if (Value <= 0)
        {
            var legacyMinutes = Math.Max(1, MinutesLegacy);
            return legacyMinutes * 60;
        }

        var v = Math.Max(1, Value);
        var seconds = Unit switch
        {
            0 => v,             // 秒
            2 => v * 3600,      // 小时
            _ => v * 60         // 分钟
        };
        return Math.Max(1, seconds);
    }

    /// <summary>旧配置里反序列化的分钟值（新格式下 Minutes getter 依赖 Unit，故单独保存）。</summary>
    private int MinutesLegacy { get; set; } = 2;
}
