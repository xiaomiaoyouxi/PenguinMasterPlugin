using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using PenguinMaster.Services;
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
        var s = Settings ?? new AdvancedReminderSettings();
        var snapshot = new AdvancedReminderSettings
        {
            Text = s.Text,
            DurationSeconds = s.DurationSeconds,
            ShowAnimationMs = s.ShowAnimationMs,
            HideAnimationMs = s.HideAnimationMs,
            AnimTimeUnit = s.AnimTimeUnit,
            Effect = s.Effect,
            BackgroundColor = s.BackgroundColor,
            TextColor = s.TextColor,
            FontFamily = s.FontFamily,
            FontSize = s.FontSize,
            Position = s.Position,
            ShrinkToCircle = s.ShrinkToCircle,
            ShrinkOnExit = s.ShrinkOnExit,
            IconGlyph = s.IconGlyph,
            IconFilePath = s.IconFilePath,
            IconSize = s.IconSize,
            ContentEffect = s.ContentEffect
        };
        Dispatcher.UIThread.Post(() =>
        {
            var window = new ReminderWindow(snapshot);
            window.Show();
        });
        return base.OnInvoke();
    }
}
