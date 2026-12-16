using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Shared.Models.Profile;

namespace PenguinMaster.Services;

/// <summary>
/// 从课表计算「距离下课」「距离上课」剩余秒数，供监测类型触发器使用。
/// 逻辑与下课倒计时组件一致：上课中取下课时间，课间取下一节课开始时间。
/// </summary>
public static class LessonCountdownHelper
{
    /// <summary>距离下课剩余秒数（当前课程结束）；无课时返回 int.MaxValue。</summary>
    public static int SecondsToClassEnd(ILessonsService lessons, IExactTimeService time)
    {
        try
        {
            var now = time.GetCurrentLocalDateTime();
            var item = lessons.CurrentTimeLayoutItem;
            if (item is null || item == TimeLayoutItem.Empty) return int.MaxValue;
            var end = now.Date + item.EndTime;
            if (end <= now) return int.MaxValue;
            return (int)Math.Ceiling((end - now).TotalSeconds);
        }
        catch { return int.MaxValue; }
    }

    /// <summary>
    /// 距离上课剩余秒数。仅统计「从休息切换到上课」的真正上课开始时刻：
    /// - 连堂（前一节也是上课）不算新的上课开始，避免下节课前误触发；
    /// - 连续多个休息时，取最后一个休息结束后真正上课的时刻，避免第一个休息误触发。
    /// 无符合条件的时刻返回 int.MaxValue。
    /// </summary>
    public static int SecondsToNextClass(ILessonsService lessons, IExactTimeService time)
    {
        try
        {
            var now = time.GetCurrentLocalDateTime();
            var today = now.Date;
            var plan = lessons.CurrentClassPlan;
            if (plan?.TimeLayout is null) return int.MaxValue;

            var sorted = plan.TimeLayout.Layouts
                .OrderBy(x => x.StartTime)
                .ToList();

            for (var i = 0; i < sorted.Count; i++)
            {
                var item = sorted[i];
                if (item.TimeType != 0) continue; // 只看上课项

                var start = today + item.StartTime;
                if (start <= now || start - now >= TimeSpan.FromHours(24)) continue;

                // 真正的上课开始：前一项不是上课（即前面是休息或为当天第一项）。
                // 连堂时前一项也是上课，跳过，避免在两节连堂之间误触发。
                if (i > 0 && sorted[i - 1].TimeType == 0) continue;

                return (int)Math.Ceiling((start - now).TotalSeconds);
            }
            return int.MaxValue;
        }
        catch { return int.MaxValue; }
    }
}
