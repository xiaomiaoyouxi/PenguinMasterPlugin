using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using PenguinMaster.Settings;
using PenguinMaster.Views;

namespace PenguinMaster.Actions;

/// <summary>
/// 高级提醒：按自定义文本、时长、特效、颜色、字号与位置显示一条提醒。
/// </summary>
[ActionInfo("PenguinMaster.AdvancedReminder", "高级提醒", "\uE4C4", false)]
public class AdvancedReminderAction : ActionBase<AdvancedReminderSettings>
{
    protected override Task OnInvoke()
    {
        var settings = Settings ?? new AdvancedReminderSettings();
        // 复制一份，避免窗口生命周期内设置被外部修改
        var snapshot = new AdvancedReminderSettings
        {
            Text = settings.Text,
            DurationSeconds = settings.DurationSeconds,
            Effect = settings.Effect,
            BackgroundColor = settings.BackgroundColor,
            TextColor = settings.TextColor,
            FontFamily = settings.FontFamily,
            FontSize = settings.FontSize,
            Position = settings.Position
        };
        Dispatcher.UIThread.Post(() =>
        {
            var window = new ReminderWindow(snapshot);
            window.Show();
        });
        return base.OnInvoke();
    }
}
