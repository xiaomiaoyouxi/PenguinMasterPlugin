using System.Text;

namespace PenguinMaster.Services;

/// <summary>
/// 生成「到点后由独立 PowerShell 进程直接执行」的动作脚本。
/// 动作脱离 ClassIsland UI 线程运行，确保倒计时到点必然执行，
/// 与 SystemTools 原版「计时进程到点直接执行 shutdown.exe」的思路一致。
/// </summary>
public static class ActionCommands
{
    /// <summary>保护名单：即使有窗口也不关闭的系统/宿主进程。</summary>
    private static readonly string[] ProtectedNames =
    {
        "explorer", "ClassIsland", "ClassIsland.Desktop", "dwm", "winlogon", "csrss",
        "lsass", "services", "System", "sihost", "ApplicationFrameHost",
        "ShellExperienceHost", "SearchHost", "StartMenuExperienceHost", "TextInputHost",
        "LockApp", "LogonUI", "powershell", "pwsh", "cmd", "conhost", "WindowsTerminal",
        "mshta"
    };

    /// <summary>关闭所有任务栏应用的 PowerShell 脚本片段。</summary>
    public static string CloseApps()
    {
        var protectedList = string.Join(",", ProtectedNames.Select(n => $"'{n}'"));
        var sb = new StringBuilder();
        sb.AppendLine($"$_protected = @({protectedList});");
        sb.AppendLine("Get-Process | Where-Object {");
        sb.AppendLine("    $_.MainWindowHandle -ne 0 -and");
        sb.AppendLine("    -not [string]::IsNullOrWhiteSpace($_.MainWindowTitle) -and");
        sb.AppendLine("    $_.ProcessName -notin $_protected -and");
        sb.AppendLine("    $_.Id -ne $PID");
        sb.AppendLine("} | ForEach-Object { try { $_.CloseMainWindow() | Out-Null } catch {} };");
        return sb.ToString();
    }

    /// <summary>
    /// 熄屏的 PowerShell 脚本片段：临时把「关闭显示器」超时设为 2 秒并立即应用，
    /// 数秒后恢复原值。复刻 ScreenOffService / 息屏.hta 的逻辑。
    /// </summary>
    public static string ScreenOff()
    {
        var sb = new StringBuilder();
        sb.AppendLine("$ac = 1800; $dc = 1800;");
        sb.AppendLine("$q = & powercfg /query SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2>$null;");
        sb.AppendLine("foreach ($line in $q) {");
        sb.AppendLine("  if ($line -match 'Current AC Power Setting Index:\\s*0x([0-9a-fA-F]+)') { $ac = [Convert]::ToInt32($Matches[1],16) }");
        sb.AppendLine("  if ($line -match 'Current DC Power Setting Index:\\s*0x([0-9a-fA-F]+)') { $dc = [Convert]::ToInt32($Matches[1],16) }");
        sb.AppendLine("}");
        sb.AppendLine("if ($ac -ge 10 -and $dc -ge 10) {");
        sb.AppendLine("  & powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2 | Out-Null;");
        sb.AppendLine("  & powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2 | Out-Null;");
        sb.AppendLine("  & powercfg /setactive SCHEME_CURRENT | Out-Null;");
        sb.AppendLine("  Start-Sleep -Milliseconds 5500;");
        sb.AppendLine("  & powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE $ac | Out-Null;");
        sb.AppendLine("  & powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE $dc | Out-Null;");
        sb.AppendLine("  & powercfg /setactive SCHEME_CURRENT | Out-Null;");
        sb.AppendLine("} else {");
        sb.AppendLine("  & powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800 | Out-Null;");
        sb.AppendLine("  & powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800 | Out-Null;");
        sb.AppendLine("  & powercfg /setactive SCHEME_CURRENT | Out-Null;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>关闭应用并息屏：先关应用再熄屏。</summary>
    public static string CloseAppsAndScreenOff() => CloseApps() + ScreenOff();
}
