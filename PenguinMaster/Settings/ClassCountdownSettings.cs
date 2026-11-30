using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;

namespace PenguinMaster.Settings;

/// <summary>
/// 下课倒计时组件设置。
/// 字段与 ClassIsland 原版倒计时组件保持一致，便于复用原版显示逻辑与用户习惯。
/// </summary>
public class ClassCountdownSettings : INotifyPropertyChanged
{
    private string _countDownName = "下课";
    private string _countDownConnector = "还有";
    private string _customStringFormat = "%d天%h时%m分%s秒";
    private Color _fontColor = Color.FromArgb(255, 255, 0, 0);
    private int _fontSize = 16;
    private bool _isCompactModeEnabled;
    private bool _isConnectorColorEmphasized;
    private bool _useAccentOnProgressBar = true;
    private int _progressBarMode; // 0 - 进度环; 1 - 进度条
    private bool _showProgress;
    private bool _isProgressInverted;

    /// <summary>事件名称（如"下课"）。</summary>
    public string CountDownName
    {
        get => _countDownName;
        set => Set(ref _countDownName, value ?? string.Empty);
    }

    /// <summary>倒计时连接词（如"还有"）。</summary>
    public string CountDownConnector
    {
        get => _countDownConnector;
        set => Set(ref _countDownConnector, value ?? string.Empty);
    }

    /// <summary>倒计时格式串。支持原版占位符。</summary>
    public string CustomStringFormat
    {
        get => _customStringFormat;
        set => Set(ref _customStringFormat, value ?? string.Empty);
    }

    /// <summary>强调色（事件名称与倒计时的字体颜色）。</summary>
    public Color FontColor
    {
        get => _fontColor;
        set => Set(ref _fontColor, value);
    }

    /// <summary>字体大小。</summary>
    public int FontSize
    {
        get => _fontSize;
        set => Set(ref _fontSize, value);
    }

    /// <summary>紧凑模式：隐藏前缀与连接词。</summary>
    public bool IsCompactModeEnabled
    {
        get => _isCompactModeEnabled;
        set => Set(ref _isCompactModeEnabled, value);
    }

    /// <summary>连接词使用强调色。</summary>
    public bool IsConnectorColorEmphasized
    {
        get => _isConnectorColorEmphasized;
        set => Set(ref _isConnectorColorEmphasized, value);
    }

    /// <summary>进度条使用强调色。</summary>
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

    /// <summary>是否显示进度。</summary>
    public bool ShowProgress
    {
        get => _showProgress;
        set => Set(ref _showProgress, value);
    }

    /// <summary>进度是否反向。</summary>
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
