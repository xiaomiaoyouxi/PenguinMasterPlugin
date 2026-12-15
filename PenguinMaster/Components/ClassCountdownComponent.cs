using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Attributes;
using ClassIsland.Shared.Models.Profile;
using PenguinMaster.Settings;

namespace PenguinMaster.Components;

/// <summary>
/// 下课倒计时组件。
/// 显示逻辑与格式串完全参照 ClassIsland 原版「倒计时」组件，
/// 时间来源改为当前课表：目标是当前课程结束时间（或下一节课开始时间）。
/// UI 采用纯代码构建，避免 XAML 编译依赖。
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

    private readonly TextBlock _prefixText;
    private readonly TextBlock _nameText;
    private readonly TextBlock _connectorText;
    private readonly TextBlock _valueText;
    private readonly Panel _circleRoot;
    private readonly Avalonia.Controls.Shapes.Path _progressArc;
    private readonly ProgressBar _progressBar;
    private readonly StackPanel _mainPanel;

    private bool _isLoaded;
    private string _daysLeft = string.Empty;
    private double _percent;

    public ClassCountdownComponent()
    {
        _progressArc = new Avalonia.Controls.Shapes.Path
        {
            Width = 22,
            Height = 22,
            StrokeThickness = 3.1,
            StrokeLineCap = PenLineCap.Round,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _circleRoot = new Panel
        {
            Width = 22,
            Height = 22,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        _circleRoot.Children.Add(new Ellipse
        {
            Width = 21.4,
            Height = 21.4,
            Stroke = new SolidColorBrush(Color.FromArgb(255, 140, 140, 140)),
            StrokeThickness = 2.6,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        _circleRoot.Children.Add(_progressArc);

        _prefixText = new TextBlock { Text = "距离", VerticalAlignment = VerticalAlignment.Center };
        _nameText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        _connectorText = new TextBlock { Text = "还有", VerticalAlignment = VerticalAlignment.Center };
        _valueText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };

        _mainPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center
        };
        _mainPanel.Children.Add(_circleRoot);
        _mainPanel.Children.Add(_prefixText);
        _mainPanel.Children.Add(_nameText);
        _mainPanel.Children.Add(_connectorText);
        _mainPanel.Children.Add(_valueText);

        _progressBar = new ProgressBar
        {
            Maximum = 100,
            Minimum = 0,
            Height = 4,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsVisible = false
        };

        var root = new Grid { VerticalAlignment = VerticalAlignment.Stretch };
        root.Children.Add(_mainPanel);
        root.Children.Add(_progressBar);
        Content = root;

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

    public string DaysLeft
    {
        get => _daysLeft;
        private set
        {
            if (value == _daysLeft) return;
            _daysLeft = value;
            _valueText.Text = value;
        }
    }

    public double Percent
    {
        get => _percent;
        private set
        {
            if (value.Equals(_percent)) return;
            _percent = value;
            _progressBar.Value = value;
            _progressArc.Data = PercentToGeometry(value);
        }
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
        if (Settings is not null) Settings.PropertyChanged += OnSettingsPropertyChanged;
        _lessonsService.PostMainTimerTicked += OnTimerTicked;
        _lessonsService.PropertyChanged += OnLessonsPropertyChanged;
        ApplySettings();
        UpdateContent();
    }

    private void OnUnloaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!_isLoaded) return;
        _isLoaded = false;
        if (Settings is not null) Settings.PropertyChanged -= OnSettingsPropertyChanged;
        if (_lessonsService is not null)
        {
            _lessonsService.PostMainTimerTicked -= OnTimerTicked;
            _lessonsService.PropertyChanged -= OnLessonsPropertyChanged;
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        ApplySettings();
        UpdateContent();
    }

    private void OnTimerTicked(object? sender, EventArgs e) => UpdateContent();

    private void OnLessonsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ILessonsService.CurrentClassPlan)
            or nameof(ILessonsService.CurrentTimeLayoutItem))
        {
            UpdateContent();
        }
    }

    private void ApplySettings()
    {
        var s = Settings;
        if (s is null) return;

        var nameBrush = new SolidColorBrush(s.FontColor);
        _nameText.Text = s.CountDownName;
        _nameText.Foreground = nameBrush;
        _nameText.FontSize = s.FontSize;

        // 三个元素颜色独立设置
        _valueText.Foreground = new SolidColorBrush(s.ValueColor);
        _valueText.FontSize = s.FontSize;

        _prefixText.IsVisible = !s.IsCompactModeEnabled;
        _connectorText.IsVisible = !s.IsCompactModeEnabled;
        _connectorText.Text = s.CountDownConnector;
        _connectorText.Foreground = new SolidColorBrush(s.ConnectorColor);

        var progressBrush = new SolidColorBrush(s.ProgressColor);
        _progressArc.Stroke = progressBrush;
        _progressBar.Foreground = progressBrush;

        _circleRoot.IsVisible = s.ShowProgress && s.ProgressBarMode == 0;
        _progressBar.IsVisible = s.ShowProgress && s.ProgressBarMode == 1;
    }

    private void UpdateContent()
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
            var now = exactTimeService.GetCurrentLocalDateTime();
            var (start, end) = GetTimeRange(now);
            var delta = end - now;
            if (delta < TimeSpan.Zero) delta = TimeSpan.Zero;

            var s = Settings;
            var format = s?.CustomStringFormat ?? "%d天%h时%m分%s秒";
            var totalTime = end - start;
            var totalSeconds = totalTime.TotalSeconds;
            var progress = totalSeconds <= 0
                ? 0.0
                : (s?.IsProgressInverted == true ? delta.TotalSeconds : (now - start).TotalSeconds) / totalSeconds * 100.0;

            // 按当前时段自动切换：上课中显示「下课」，课间显示「上课」
            var currentItem = lessonsService.CurrentTimeLayoutItem;
            var isBreak = currentItem is not null
                && currentItem != TimeLayoutItem.Empty && currentItem.TimeType == 1;
            var baseName = s?.CountDownName ?? "下课";
            _nameText.Text = isBreak ? "上课" : baseName;

            DaysLeft = FormatCountdown(format, delta, totalTime, progress);
            Percent = Math.Clamp(progress, 0, 100);
        }
        catch
        {
            ApplyEmpty();
        }
    }

    /// <summary>
    /// 时间完全自动从课表计算：上课中取当前课程结束时间，课间取下一节课开始时间。
    /// 不提供任何手动设置起始/结束日期的能力。
    /// </summary>
    private (DateTime start, DateTime end) GetTimeRange(DateTime now)
    {
        var lessonsService = _lessonsService!;
        var today = now.Date;
        var currentItem = lessonsService.CurrentTimeLayoutItem;

        if (currentItem is not null && currentItem != TimeLayoutItem.Empty)
        {
            var start = today + currentItem.StartTime;
            var end = today + currentItem.EndTime;
            if (end > now && end - now < TimeSpan.FromHours(24))
            {
                return (start, end);
            }
        }

        var classPlan = lessonsService.CurrentClassPlan;
        if (classPlan?.TimeLayout is not null)
        {
            foreach (var item in classPlan.TimeLayout.Layouts)
            {
                if (item.TimeType != 0) continue;
                var start = today + item.StartTime;
                if (start > now && start - now < TimeSpan.FromHours(24))
                {
                    return (start, today + item.EndTime);
                }
            }
        }

        return (today, today.AddDays(1));
    }

    private static string FormatCountdown(string format, TimeSpan delta, TimeSpan total, double progress)
    {
        var remainingRatio = total <= TimeSpan.Zero ? 0.0 : delta / total;
        var elapsedRatio = total <= TimeSpan.Zero ? 0.0 : 1.0 - remainingRatio;

        return format
            .Replace("%D", Math.Ceiling(delta.TotalDays).ToString(CultureInfo.InvariantCulture))
            .Replace("%H", Math.Ceiling(delta.TotalHours).ToString(CultureInfo.InvariantCulture))
            .Replace("%M", Math.Ceiling(delta.TotalMinutes).ToString(CultureInfo.InvariantCulture))
            .Replace("%S", Math.Ceiling(delta.TotalSeconds).ToString(CultureInfo.InvariantCulture))
            .Replace("%X", Math.Ceiling(delta.TotalMilliseconds).ToString(CultureInfo.InvariantCulture))
            .Replace("%P", Math.Round(elapsedRatio, 2).ToString("P0", CultureInfo.InvariantCulture))
            .Replace("%p", elapsedRatio.ToString("P2", CultureInfo.InvariantCulture))
            .Replace("%L", Math.Round(remainingRatio, 2).ToString("P0", CultureInfo.InvariantCulture))
            .Replace("%d", delta.Days.ToString(CultureInfo.InvariantCulture))
            .Replace("%h", delta.Hours.ToString(CultureInfo.InvariantCulture))
            .Replace("%m", delta.Minutes.ToString("00", CultureInfo.InvariantCulture))
            .Replace("%s", delta.Seconds.ToString("00", CultureInfo.InvariantCulture))
            .Replace("%x", delta.Milliseconds.ToString("000", CultureInfo.InvariantCulture));
    }

    private static Geometry? PercentToGeometry(double percentage)
    {
        const double width = 22;
        const double height = 22;
        const double strokeThickness = 3;
        var radius = width / 2 - strokeThickness / 2;
        var center = new Point(width / 2, height / 2);

        if (percentage >= 100) percentage = 99.9999;
        if (percentage <= 0) return null;

        var angle = percentage / 100 * 360;
        var startPoint = new Point(center.X, center.Y - radius);
        var angleRad = Math.PI / 180 * (angle - 90);
        var endPoint = new Point(
            center.X + radius * Math.Cos(angleRad),
            center.Y + radius * Math.Sin(angleRad));

        var segments = new PathSegments
        {
            new ArcSegment
            {
                Point = endPoint,
                Size = new Size(radius, radius),
                IsLargeArc = angle > 180,
                SweepDirection = SweepDirection.Clockwise,
                IsStroked = true
            }
        };
        var figure = new PathFigure { StartPoint = startPoint, Segments = segments, IsClosed = false };
        var geometry = new PathGeometry();
        geometry.Figures?.Add(figure);
        return geometry;
    }

    private void ApplyEmpty()
    {
        DaysLeft = string.Empty;
        Percent = 0;
    }
}
