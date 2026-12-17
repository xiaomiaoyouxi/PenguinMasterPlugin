using System.Text;

namespace PenguinMaster.Services;

/// <summary>
/// 关闭应用 / 息屏动作脚本。
///
/// 关键修复：不再通过 mshta 启动 HTA（该链路在 ClassIsland 进程环境下不稳定，
/// 表现为"双击 HTA 能执行、插件触发却无效"）。改为生成自包含的内联 PowerShell
/// 脚本，直接调用系统 API / powercfg 完成动作，不依赖任何图形窗口或前台焦点。
/// </summary>
public static class ActionCommands
{
    private static string Header() =>
        "$ErrorActionPreference = 'SilentlyContinue';\n";

    /// <summary>
    /// 关闭应用：结束所有带可见窗口的用户程序，
    /// 排除桌面壳、ClassIsland 自身、系统进程与希沃相关进程。
    /// </summary>
    private static string CloseAppsBody() =>
        "$keep = @('explorer','ClassIsland','ClassIsland.Desktop','dwm','winlogon','csrss','lsass'," +
        "'services','System','sihost','ApplicationFrameHost','ShellExperienceHost','SearchHost'," +
        "'StartMenuExperienceHost','TextInputHost','LockApp','LogonUI','powershell','pwsh','cmd'," +
        "'conhost','WindowsTerminal','mshta');\n" +
        "Get-Process | Where-Object { $_.MainWindowHandle -ne 0 -and -not [string]::IsNullOrWhiteSpace($_.MainWindowTitle) } | " +
        "Where-Object { $keep -notcontains $_.Name -and $_.Name -notlike '*seewo*' -and $_.Name -notlike '*classin*' } | " +
        "Stop-Process -Force -ErrorAction SilentlyContinue;\n";

    /// <summary>
    /// 息屏：临时把当前电源计划「关闭显示器」超时设为 2 秒并应用，
    /// 再启动一个隐藏的独立进程在稍后恢复原值。
    /// </summary>
    private static string ScreenOffBody()
    {
        var sb = new StringBuilder();
        sb.AppendLine("$out = powercfg /query SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2>&1 | Out-String;");
        // 兼容中文与英文 Windows 的 powercfg 输出标签
        sb.AppendLine("$acM = [regex]::Match($out, '(Current AC Power Setting Index|当前交流电源设置索引):\\s*0x([0-9a-fA-F]+)');");
        sb.AppendLine("$dcM = [regex]::Match($out, '(Current DC Power Setting Index|当前直流电源设置索引):\\s*0x([0-9a-fA-F]+)');");
        sb.AppendLine("$ac = 1800; $dc = 1800;");
        sb.AppendLine("if ($acM.Success) { $ac = [Convert]::ToInt32($acM.Groups[2].Value,16) };");
        sb.AppendLine("if ($dcM.Success) { $dc = [Convert]::ToInt32($dcM.Groups[2].Value,16) };");
        sb.AppendLine("if ($ac -lt 10 -or $dc -lt 10) {");
        sb.AppendLine("  powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800;");
        sb.AppendLine("  powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800;");
        sb.AppendLine("  powercfg /setactive SCHEME_CURRENT;");
        sb.AppendLine("} else {");
        sb.AppendLine("  powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2;");
        sb.AppendLine("  powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2;");
        sb.AppendLine("  powercfg /setactive SCHEME_CURRENT;");
        // 启动独立隐藏进程，延时恢复原超时值。用 Base64 编码命令避免引号转义问题。
        sb.AppendLine("  $restore = 'powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE ' + $ac + '; powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE ' + $dc + '; powercfg /setactive SCHEME_CURRENT';");
        sb.AppendLine("  $enc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($restore));");
        sb.AppendLine("  $delay = 'Start-Sleep -Seconds 6; ' + $restore;");
        sb.AppendLine("  $enc2 = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($delay));");
        sb.AppendLine("  Start-Process -FilePath 'powershell.exe' -ArgumentList '-NoProfile','-WindowStyle','Hidden','-EncodedCommand',$enc2 | Out-Null;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string CloseApps() => Header() + CloseAppsBody();

    public static string ScreenOff() => Header() + ScreenOffBody();

    public static string CloseAppsAndScreenOff()
    {
        var sb = new StringBuilder();
        sb.Append(Header());
        sb.Append(CloseAppsBody());
        sb.AppendLine("Start-Sleep -Seconds 5;");
        sb.Append(ScreenOffBody());
        return sb.ToString();
    }

    /// <summary>
    /// 立即执行内联脚本（供"立即关闭应用 / 立即息屏"行动使用）。
    /// 写入临时 .ps1 再用 -File 执行，避免命令行转义问题。
    /// </summary>
    private static void RunNow(string body)
    {
        try
        {
            var script = Header() + body;
            var scriptPath = Path.Combine(Path.GetTempPath(), $"penguinmaster_now_{Guid.NewGuid():N}.ps1");
            File.WriteAllText(scriptPath, script, Encoding.UTF8);
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch { /* 静默失败 */ }
    }

    public static void CloseAppsNow() => RunNow(CloseAppsBody());
    public static void ScreenOffNow() => RunNow(ScreenOffBody());
}
