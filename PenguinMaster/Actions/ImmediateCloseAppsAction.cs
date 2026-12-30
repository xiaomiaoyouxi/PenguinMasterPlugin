using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;

namespace PenguinMaster.Actions;

/// <summary>
/// 立即关闭应用：无倒计时，直接运行 关闭.hta 关闭所有任务栏应用。
/// </summary>
[ActionInfo("PenguinMaster.ImmediateCloseApps", "立即关闭应用", "\uE711", false)]
public class ImmediateCloseAppsAction : ActionBase
{
    private readonly ILogger<ImmediateCloseAppsAction> _logger;

    public ImmediateCloseAppsAction(ILogger<ImmediateCloseAppsAction> logger)
    {
        _logger = logger;
    }

    protected override Task OnInvoke()
    {
        _ = Task.Run(() => SystemActionService.CloseApps());
        _logger.LogInformation("[企鹅大师] 已触发立即关闭应用。");
        return base.OnInvoke();
    }
}
