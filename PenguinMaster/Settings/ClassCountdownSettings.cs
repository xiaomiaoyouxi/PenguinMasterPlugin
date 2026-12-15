using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;

namespace PenguinMaster.Settings;

/// <summary>
/// 下课倒计时组件设置。
/// 字段与 ClassIsland 原版倒计时组件保持一致：既支持自动从课表计算，
/// 也支持手动指定倒计时来源（固定时间/周期/今天/本周）与起始、结束日期。
/// </summary>
public class ClassCountdownSettings : INotifyPropertyChanged
{
    private string _countDownName = "下课";
    private string _countDownConnector = "还有";
    private string _customStringFormat = "%d天%h时%m分%s秒";
    private Color _fontColor = Color.FromArgb(255, 255, 0, 0);
    private Color _connectorColor = Color.FromArgb(255, 128, 128, 128);
    private Color _progressColor = Color.FromArgb(255, 0, 120, 212);
    private Color _valueColor = Color.FromArgb(255, 255, 0, 0);
    private int _fontSize = 16;
    private bool _isCompactModeEnabled;
    private bool _isConnectorColorEmphasized;
    private bool _useAccentOnProgressBar = true;
    private int _progressBarMode; // 0 - 进度环; 1 - 进度条
    private bool _showProgress;
    private bool _isProgressInverted;

    public string CountDownName
    {
        get => _countDownName;
        set => Set(ref _countDownName, value ?? string.Empty);
    }

    public string CountDownConnector
    {
        get => _countDownConnector;
        set => Set(ref _countDownConnector, value ?? string.Empty);
    }

    public string CustomStringFormat
    {
        get => _customStringFormat;
        set => Set(ref _customStringFormat, value ?? string.Empty);
    }

    /// <summary>事件名称颜色。</summary>
    public Color FontColor
    {
        get => _fontColor;
        set => Set(ref _fontColor, value);
    }

    /// <summary>倒计时连接词颜色。</summary>
    public Color ConnectorColor
    {
        get => _connectorColor;
        set => Set(ref _connectorColor, value);
    }

    /// <summary>倒计时进度条/进度环颜色。</summary>
    public Color ProgressColor
    {
        get => _progressColor;
        set => Set(ref _progressColor, value);
    }

    /// <summary>倒计时数值颜色。</summary>
    public Color ValueColor
    {
        get => _valueColor;
        set => Set(ref _valueColor, value);
    }

    public int FontSize
    {
        get => _fontSize;
        set => Set(ref _fontSize, value);
    }

    public bool IsCompactModeEnabled
    {
        get => _isCompactModeEnabled;
        set => Set(ref _isCompactModeEnabled, value);
    }

    public bool IsConnectorColorEmphasized
    {
        get => _isConnectorColorEmphasized;
        set => Set(ref _isConnectorColorEmphasized, value);
    }

    public bool UseAccentOnProgressBar
    {
        get => _useAccentOnProgressBar;
        set => Set(ref _useAccentOnProgressBar, value);
    }

    /// <summary>0 - 进度环; 1 - 进度条。</summary>
    public int ProgressBarMode
    {
        get => _progressBarMode;
        set => Set(ref _progressBarMode, value);
    }

    public bool ShowProgress
    {
        get => _showProgress;
        set => Set(ref _showProgress, value);
    }

    public bool IsProgressInverted
    {
        get => _isProgressInverted;
        set => Set(ref _isProgressInverted, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
