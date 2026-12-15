using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ClassIsland.Core.Controls;

namespace PenguinMaster.Views;

/// <summary>
/// 高级计时行动共用的倒计时对话框。
/// 提供：左下角「已阅」按钮（收起到悬浮窗）、右上角取消按钮、右下角「延迟1分钟」「延迟3分钟」按钮。
/// </summary>
public partial class TimedActionDialog : MyWindow
{
    public TimedActionDialog()
    {
        InitializeComponent();
    }

    public TextBlock? CountdownTextBlock => this.FindControl<TextBlock>("CountdownTextBlockElement");
    public ProgressBar? CountdownProgressBar => this.FindControl<ProgressBar>("CountdownProgressBarElement");
    public Button? CancelButton => this.FindControl<Button>("CancelButtonElement");
    public Button? ReadButton => this.FindControl<Button>("ReadButtonElement");
    public Button? ExtendOneMinuteButton => this.FindControl<Button>("ExtendOneMinuteButtonElement");
    public Button? ExtendThreeMinutesButton => this.FindControl<Button>("ExtendThreeMinutesButtonElement");
    public TextBlock? TitleTextBlock => this.FindControl<TextBlock>("TitleTextBlockElement");
    public TextBlock? HintTextBlock => this.FindControl<TextBlock>("HintTextBlockElement");

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
