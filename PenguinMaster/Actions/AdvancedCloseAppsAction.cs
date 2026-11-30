using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;
using PenguinMaster.Settings;

namespace PenguinMaster.Actions;

/// <summary>
/// 高级计时关闭应用：到点后关闭所有任务栏应用。
/// 交互逻辑由 TimedActionController 提供（延迟1分钟 / 延迟3分钟 / 取消）。
/// </summary>
[ActionInfo("PenguinMaster.AdvancedCloseApps", "高级计时关闭应用", "\uE711", false)]
public class AdvancedCloseAppsAction : ActionBase<TimedActionSettings>
{
    private readonly ILogger<AdvancedCloseAppsAction> _logger;

    public AdvancedCloseAppsAction(ILogger<AdvancedCloseAppsAction> logger)
    {
        _logger = logger;
    }

    protected override async Task OnInvoke()
    {
        var minutes = Math.Max(1, Settings?.Minutes ?? 2);

        var controller = new TimedActionController(
            _logger,
            "closeapps",
            "关闭应用",
            "关闭所有任务栏应用",
            () =>
            {
                var (closed, skipped) = TaskbarAppCloser.CloseAllTaskbarApps();
                _logger.LogInformation("[企鹅大师] 已请求关闭 {Closed} 个任务栏应用（跳过 {Skipped} 个）。", closed, skipped);
            });

        await controller.StartAsync(minutes);
        await base.OnInvoke();
    }
}
