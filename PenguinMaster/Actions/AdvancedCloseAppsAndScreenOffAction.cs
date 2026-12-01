using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using Microsoft.Extensions.Logging;
using PenguinMaster.Services;
using PenguinMaster.Settings;

namespace PenguinMaster.Actions;

/// <summary>
/// 高级计时关闭应用并息屏：到点后先关闭所有任务栏应用，再让屏幕真正熄屏。
/// 交互逻辑由 TimedActionController 提供（已阅 / 延迟1分钟 / 延迟3分钟 / 取消）。
/// </summary>
[ActionInfo("PenguinMaster.AdvancedCloseAppsAndScreenOff", "高级计时关闭应用并息屏", "\uE711", false)]
public class AdvancedCloseAppsAndScreenOffAction : ActionBase<TimedActionSettings>
{
    private readonly ILogger<AdvancedCloseAppsAndScreenOffAction> _logger;

    public AdvancedCloseAppsAndScreenOffAction(ILogger<AdvancedCloseAppsAndScreenOffAction> logger)
    {
        _logger = logger;
    }

    protected override async Task OnInvoke()
    {
        var minutes = Math.Max(1, Settings?.Minutes ?? 2);

        var controller = new TimedActionController(
            _logger,
            "closeapps_screenoff",
            "关闭应用并息屏",
            "关闭所有任务栏应用并让屏幕熄屏",
            () =>
            {
                var (closed, skipped) = TaskbarAppCloser.CloseAllTaskbarApps();
                _logger.LogInformation("[企鹅大师] 已请求关闭 {Closed} 个任务栏应用（跳过 {Skipped} 个）。", closed, skipped);

                var ok = ScreenOffService.PerformScreenOff();
                _logger.LogInformation("[企鹅大师] 息屏执行结果：{Result}", ok ? "成功" : "跳过或失败");
            });

        await controller.StartAsync(minutes);
        await base.OnInvoke();
    }
}
