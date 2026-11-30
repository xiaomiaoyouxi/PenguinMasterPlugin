using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Attributes;
using ClassIsland.Shared.Models.Profile;
using PenguinMaster.Settings;

namespace PenguinMaster.Components;

/// <summary>
/// 下课倒计时组件：实时显示距离下课（或课间结束）的时间。
/// 时间计算参考 SystemTools 的 NextClassDisplayComponent，
/// 使用 ILessonsService + IExactTimeService 的官方时间体系。
/// UI 采用纯代码构建，避免对 XAML 编译的依赖。
/// </summary>
[ComponentInfo(
    "A7F3C2D1-5E48-4B90-9A63-1D2E4F7B8C05",
    "下课倒计时",
    "\uE4D2",
    "实时显示距离下课的时间"
)]
public class ClassCountdownComponent : ComponentBase<ClassCountdownSettings>
{
    private readonly ILessonsService? _lessonsService;
    private readonly IProfileService? _profileService;
    private readonly IExactTimeService? _exactTimeService;

    private readonly TextBlock _countdownText;
    private readonly TextBlock _subjectText;

    private bool _isLoaded;

    public ClassCountdownComponent()
    {
        _countdownText = new TextBlock
        {
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center
        };
        _subjectText = new TextBlock
        {
            FontSize = 13,
            Foreground = Brushes.Gray,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 8
        };
        panel.Children.Add(_countdownText);
        panel.Children.Add(_subjectText);
        Content = panel;

        _countdownText.Text = "暂无课程";

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public ClassCountdownComponent(
        ILessonsService lessonsService,
        IProfileService profileService,
        IExactTimeService exactTimeService)
        : this()
    {
        _lessonsService = lessonsService;
        _profileService = profileService;
        _exactTimeService = exactTimeService;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_isLoaded) return;

        if (_lessonsService is null || _exactTimeService is null)
        {
            ApplyEmpty();
            return;
        }

        _isLoaded = true;
        if (Settings is not null)
        {
            Settings.PropertyChanged += OnSettingsPropertyChanged;
        }
        _lessonsService.PostMainTimerTicked += OnTimerTicked;
        _lessonsService.PropertyChanged += OnLessonsPropertyChanged;
        UpdateDisplay();
    }

    private void OnUnloaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!_isLoaded) return;
        _isLoaded = false;

        if (Settings is not null)
        {
            Settings.PropertyChanged -= OnSettingsPropertyChanged;
        }
        if (_lessonsService is not null)
        {
            _lessonsService.PostMainTimerTicked -= OnTimerTicked;
            _lessonsService.PropertyChanged -= OnLessonsPropertyChanged;
        }
    }

    private void OnSettingsPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        UpdateDisplay();
    }

    private void OnTimerTicked(object? sender, EventArgs e) => UpdateDisplay();

    private void OnLessonsPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ILessonsService.CurrentClassPlan)
            or nameof(ILessonsService.CurrentTimeLayoutItem))
        {
            UpdateDisplay();
        }
    }

    private void UpdateDisplay()
    {
        var lessonsService = _lessonsService;
        var exactTimeService = _exactTimeService;
        if (lessonsService is null || exactTimeService is null)
        {
            ApplyEmpty();
            return;
        }

        try
        {
            var now = exactTimeService.GetCurrentLocalDateTime().TimeOfDay;
            var currentItem = lessonsService.CurrentTimeLayoutItem;

            // TimeType: 0 = 上课, 1 = 课间。目标是当前时间段的结束时间。
            if (currentItem is not null && currentItem != TimeLayoutItem.Empty)
            {
                var remaining = currentItem.EndTime - now;
                if (remaining > TimeSpan.Zero && remaining < TimeSpan.FromHours(24))
                {
                    var prefix = Settings?.PrefixText ?? "距离下课";
                    var verb = currentItem.TimeType == 1 ? "距离上课" : prefix;
                    _countdownText.Text = $"{verb} {FormatDuration(remaining)}";

                    var showSubject = Settings?.ShowSubjectName ?? true;
                    var subject = currentItem.TimeType == 1 ? string.Empty : ResolveSubjectName(currentItem);
                    _subjectText.Text = showSubject ? subject : string.Empty;
                    _subjectText.IsVisible = !string.IsNullOrWhiteSpace(_subjectText.Text);
                    return;
                }
            }

            // 当前无正在进行的时间段：从课表中找下一个时间段的开始时间
            var classPlan = lessonsService.CurrentClassPlan;
            if (classPlan?.TimeLayout is not null)
            {
                foreach (var item in classPlan.TimeLayout.Layouts)
                {
                    if (item.StartTime <= now) continue;
                    var until = item.StartTime - now;
                    if (until > TimeSpan.Zero && until < TimeSpan.FromHours(24))
                    {
                        _countdownText.Text = $"距离上课 {FormatDuration(until)}";
                        _subjectText.Text = string.Empty;
                        _subjectText.IsVisible = false;
                        return;
                    }
                }
            }

            ApplyEmpty();
        }
        catch
        {
            ApplyEmpty();
        }
    }

    private string ResolveSubjectName(TimeLayoutItem currentItem)
    {
        var classPlan = _lessonsService?.CurrentClassPlan;
        var profileService = _profileService;
        if (classPlan is null || profileService is null) return string.Empty;

        var classInfo = classPlan.Classes.FirstOrDefault(
            x => ReferenceEquals(x.CurrentTimeLayoutItem, currentItem));
        if (classInfo is null || !classInfo.IsEnabled) return string.Empty;

        if (profileService.Profile.Subjects.TryGetValue(classInfo.SubjectId, out var subject))
        {
            return subject.Name;
        }
        return string.Empty;
    }

    private static string FormatDuration(TimeSpan value)
    {
        var totalSeconds = Math.Max(0, (int)value.TotalSeconds);
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void ApplyEmpty()
    {
        _countdownText.Text = "暂无课程";
        _subjectText.Text = string.Empty;
        _subjectText.IsVisible = false;
    }
}
