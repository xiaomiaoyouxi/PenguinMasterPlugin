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

    /// <summary>距离上课剩余秒数（下一节课开始）；无课时返回 int.MaxValue。</summary>
    public static int SecondsToNextClass(ILessonsService lessons, IExactTimeService time)
    {
        try
        {
            var now = time.GetCurrentLocalDateTime();
            var today = now.Date;

            // 当前处于课间且下一节上课时间已知时直接取
            var current = lessons.CurrentTimeLayoutItem;
            if (current is not null && current != TimeLayoutItem.Empty && current.TimeType == 1)
            {
                var nextStart = today + current.EndTime;
                if (nextStart > now) return (int)Math.Ceiling((nextStart - now).TotalSeconds);
            }

            var plan = lessons.CurrentClassPlan;
            if (plan?.TimeLayout is not null)
            {
                foreach (var item in plan.TimeLayout.Layouts)
                {
                    if (item.TimeType != 0) continue;
                    var start = today + item.StartTime;
                    if (start > now && start - now < TimeSpan.FromHours(24))
                        return (int)Math.Ceiling((start - now).TotalSeconds);
                }
            }
            return int.MaxValue;
        }
        catch { return int.MaxValue; }
    }
}
