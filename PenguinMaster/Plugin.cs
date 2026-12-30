using ClassIsland.Core;
using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using ClassIsland.Core.Models.Automation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PenguinMaster.Actions;
using PenguinMaster.Components;
using PenguinMaster.Controls;
using PenguinMaster.Services;
using PenguinMaster.Triggers;
using PenguinMaster.Views;

namespace PenguinMaster;

/// <summary>
/// 企鹅大师 ClassIsland 超级插件 入口。
/// 注册：下课倒计时组件、高级计时关闭应用、高级计时息屏。
/// </summary>
[PluginEntrance]
public class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        // 若上次息屏过程中宿主退出，恢复原始电源超时设置
        SystemActionService.RestorePendingScreenOff();

        // 注册行动（含设置控件）
        services.AddAction<AdvancedCloseAppsAction, TimedActionSettingsControl>();
        services.AddAction<AdvancedScreenOffAction, TimedActionSettingsControl>();
        services.AddAction<AdvancedCloseAppsAndScreenOffAction, TimedActionSettingsControl>();
        services.AddAction<ImmediateCloseAppsAction>();
        services.AddAction<ImmediateScreenOffAction>();
        services.AddAction<AdvancedReminderAction, AdvancedReminderSettingsControl>();

        // 注册监测类型触发器
        services.AddTrigger<SecondsToClassEndTrigger, CountdownReminderSettingsControl>();
        services.AddTrigger<SecondsToNextClassTrigger, CountdownReminderSettingsControl>();

        // 注册组件（含设置控件）
        services.AddComponent<ClassCountdownComponent, ClassCountdownSettingsControl>();

        // 注册企鹅大师设置页（版本更新公告）
        services.AddSettingsPage<PenguinMasterSettingsPage>();

        // 构建自动化行动菜单树
        var group = new ActionMenuTreeGroup("企鹅大师", "\uE079");
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.AdvancedCloseApps", "高级计时关闭应用", "\uE711"));
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.AdvancedScreenOff", "高级计时息屏", "\uE4D2"));
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.AdvancedCloseAppsAndScreenOff", "高级计时关闭应用并息屏", "\uE711"));
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.ImmediateCloseApps", "立即关闭应用", "\uE711"));
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.ImmediateScreenOff", "立即息屏", "\uE4D2"));
        group.Children.Add(new ActionMenuTreeItem(
            "PenguinMaster.AdvancedReminder", "高级提醒", "\uE4C4"));
        IActionService.ActionMenuTree.Add(group);

        // 订阅应用退出：取消进行中的计时计划
        AppBase.Current.AppStopping += OnAppStopping;
    }

    private void OnAppStopping(object? sender, EventArgs e)
    {
        try
        {
            TimedActionController.CancelAllOnAppStopping();
        }
        catch
        {
            // ignore
        }
    }
}
