using System.Timers;
using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;

namespace PenguinMaster.Triggers;

/// <summary>
/// 监测类型触发器：距离上课还剩 N 秒时触发。
/// </summary>
[TriggerInfo("PenguinMaster.SecondsToNextClass", "距离上课还剩__秒", "\uE4D2")]
public class SecondsToNextClassTrigger : TriggerBase<CountdownReminderSettings>
{
    private readonly ILessonsService _lessons;
    private readonly IExactTimeService _time;
    private readonly ILogger<SecondsToNextClassTrigger> _logger;
    private System.Timers.Timer? _timer;
    private int _triggered;

    public SecondsToNextClassTrigger(ILessonsService lessons, IExactTimeService time,
        ILogger<SecondsToNextClassTrigger> logger)
    {
        _lessons = lessons;
        _time = time;
        _logger = logger;
    }

    public override void Loaded()
    {
        _triggered = 0;
        _timer = new System.Timers.Timer(500);
        _timer.Elapsed += OnElapsed;
        _timer.Start();
    }

    public override void UnLoaded()
    {
        if (_timer is null) return;
        _timer.Elapsed -= OnElapsed;
        _timer.Stop();
        _timer.Dispose();
        _timer = null;
    }

    private void OnElapsed(object? sender, ElapsedEventArgs e)
    {
        try
        {
            var threshold = Math.Max(1, Settings?.Seconds ?? 60);
            var remaining = LessonCountdownHelper.SecondsToNextClass(_lessons, _time);
            if (remaining == int.MaxValue) return;

            if (remaining <= threshold && remaining > 0)
            {
                if (Interlocked.CompareExchange(ref _triggered, 1, 0) != 0) return;
                _logger.LogInformation("[企鹅大师] 距离上课 {Remaining} 秒，触发自动化。", remaining);
                Trigger();
            }
            else if (remaining > threshold)
            {
                Interlocked.Exchange(ref _triggered, 0);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[企鹅大师] 上课监测触发器出错。");
        }
    }
}
