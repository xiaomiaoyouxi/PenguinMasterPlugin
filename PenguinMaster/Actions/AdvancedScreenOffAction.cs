using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;
using PenguinMaster.Settings;

namespace PenguinMaster.Actions;

/// <summary>
/// 高级计时息屏：到点后通过 powercfg 让希沃白板真正熄屏（非软件黑屏）。
/// 交互逻辑由 TimedActionController 提供（延迟1分钟 / 延迟3分钟 / 取消）。
/// </summary>
[ActionInfo("PenguinMaster.AdvancedScreenOff", "高级计时息屏", "\uE4D2", false)]
public class AdvancedScreenOffAction : ActionBase<TimedActionSettings>
{
    private readonly ILogger<AdvancedScreenOffAction> _logger;

    public AdvancedScreenOffAction(ILogger<AdvancedScreenOffAction> logger)
    {
        _logger = logger;
    }

    protected override async Task OnInvoke()
    {
        var minutes = Math.Max(1, Settings?.Minutes ?? 2);

        var controller = new TimedActionController(
            _logger,
            "screenoff",
            "息屏",
            "让希沃白板熄屏",
            () =>
            {
                var ok = ScreenOffService.PerformScreenOff();
                _logger.LogInformation("[企鹅大师] 息屏执行结果：{Result}", ok ? "成功" : "跳过或失败");
            });

        await controller.StartAsync(minutes);
        await base.OnInvoke();
    }
}
