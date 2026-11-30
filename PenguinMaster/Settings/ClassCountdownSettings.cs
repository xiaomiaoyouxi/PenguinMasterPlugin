using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PenguinMaster.Settings;

/// <summary>
/// 下课倒计时组件设置。
/// </summary>
public class ClassCountdownSettings : INotifyPropertyChanged
{
    private string _prefixText = "距离下课";
    private bool _showSubjectName = true;

    /// <summary>前缀文字。</summary>
    public string PrefixText
    {
        get => _prefixText;
        set
        {
            if (_prefixText == value) return;
            _prefixText = value;
            OnPropertyChanged();
        }
    }

    /// <summary>是否显示课程名称。</summary>
    public bool ShowSubjectName
    {
        get => _showSubjectName;
        set
        {
            if (_showSubjectName == value) return;
            _showSubjectName = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
