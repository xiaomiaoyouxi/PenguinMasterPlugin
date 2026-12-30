using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;

namespace PenguinMaster.Actions;

/// <summary>
/// 立即息屏：无倒计时，直接运行 息屏.hta 让屏幕真正熄灭。
/// </summary>
[ActionInfo("PenguinMaster.ImmediateScreenOff", "立即息屏", "\uE4D2", false)]
public class ImmediateScreenOffAction : ActionBase
{
    private readonly ILogger<ImmediateScreenOffAction> _logger;

    public ImmediateScreenOffAction(ILogger<ImmediateScreenOffAction> logger)
    {
        _logger = logger;
    }

    protected override Task OnInvoke()
    {
        _ = Task.Run(() => SystemActionService.ScreenOff());
        _logger.LogInformation("[企鹅大师] 已触发立即息屏。");
        return base.OnInvoke();
    }
}
