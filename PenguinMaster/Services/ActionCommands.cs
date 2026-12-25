using System.Reflection;
using System.Text;

namespace PenguinMaster.Services;

/// <summary>
/// 关闭应用 / 息屏动作脚本。
///
/// 关键修复：直接内嵌用户桌面验证过的原版 HTA 字节（GB2312），不经过任何文本转码。
/// 运行时以 Base64 传入 PowerShell，在 %TEMP% 还原出与原文件逐字节一致的 HTA，
/// 再以可见窗口方式启动 mshta.exe（不能带 -WindowStyle Hidden / CreateNoWindow，
/// 否则 HTA 的倒计时窗口与强制置顶逻辑无法生效）。
/// 若 mshta.exe 启动失败，则退回等价的内联 PowerShell 逻辑；全过程写入日志便于排查。
/// </summary>
public static class ActionCommands
{
    private const string CloseAsset = "PenguinMaster.Assets.close.hta";
    private const string ScreenOffAsset = "PenguinMaster.Assets.screenoff.hta";

    private static string LogFunc(string tag) =>
        "function PM-Log($m) { try { Add-Content -LiteralPath (Join-Path $env:TEMP 'penguinmaster_actions.log') " +
        "-Value ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + ' [" + tag + "] ' + $m) -Encoding UTF8 } catch {} }\n";

    private static string ReadEmbeddedBase64(string name)
    {
        var asm = typeof(ActionCommands).Assembly;
        using var stream = asm.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"缺少内嵌资源：{name}");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return Convert.ToBase64String(ms.ToArray());
    }

    private static string HtaLaunch(string assetName, string fileName, string tag, bool waitExit)
    {
        var b64 = ReadEmbeddedBase64(assetName);
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue';");
        sb.Append(LogFunc(tag));
        sb.AppendLine("PM-Log 'triggered';");
        sb.AppendLine($"$b64 = '{b64}';");
        sb.AppendLine("$bytes = [Convert]::FromBase64String($b64);");
        sb.AppendLine($"$hta = Join-Path $env:TEMP '{fileName}';");
        sb.AppendLine("[IO.File]::WriteAllBytes($hta, $bytes);");
        sb.AppendLine("try {");
        sb.AppendLine("  $p = Start-Process -FilePath 'mshta.exe' -ArgumentList ('\"' + $hta + '\"') -PassThru;");
        sb.AppendLine("  PM-Log ('mshta started pid=' + $p.Id);");
        if (waitExit)
        {
            sb.AppendLine("  if ($p) { $p.WaitForExit(); PM-Log 'mshta exited'; }");
        }
        sb.AppendLine("} catch {");
        sb.AppendLine("  PM-Log ('mshta failed: ' + $_.Exception.Message + '; fallback to PowerShell');");
        sb.Append(FallbackBody(tag));
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>与 关闭.hta 中 KillApps 等价的兜底逻辑。</summary>
    private static string CloseAppsFallback() =>
        "$trayList = @('DingTalk','WeChat','WXWork','EasiNote');\n" +
        "Get-Process | Where-Object { ($_.MainWindowTitle -ne '') -or ($_.Name -in $trayList) } | " +
        "Where-Object { $_.Name -notin @('explorer','mshta','ClassIsland','ClassIsland.Desktop') " +
        "-and $_.Name -notlike '*seewo*' -and $_.Name -notlike '*classin*' } | " +
        "Stop-Process -Force -ErrorAction SilentlyContinue;\n" +
        "PM-Log 'close apps fallback done';\n";

    /// <summary>与 息屏.hta 中 RunTask/RestoreSettings 等价的兜底逻辑。</summary>
    private static string ScreenOffFallback() =>
        "$out = powercfg /query SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2>&1 | Out-String;\n" +
        "$times = [regex]::Matches($out, '[0-9]{2}:[0-9]{2}:[0-9]{2}');\n" +
        "function PM-TimeToSec($s) { $p = $s.Split(':'); return [int]$p[0]*3600 + [int]$p[1]*60 + [int]$p[2] }\n" +
        "$acM = [regex]::Match($out, '(?:Current AC Power Setting Index|当前交流电源设置索引)\\s*:\\s*0x([0-9a-fA-F]+)');\n" +
        "$dcM = [regex]::Match($out, '(?:Current DC Power Setting Index|当前直流电源设置索引)\\s*:\\s*0x([0-9a-fA-F]+)');\n" +
        "$ac = if ($times.Count -ge 1) { PM-TimeToSec $times[0].Value } elseif ($acM.Success) { [Convert]::ToInt32($acM.Groups[1].Value,16) } else { 1800 };\n" +
        "$dc = if ($times.Count -ge 2) { PM-TimeToSec $times[1].Value } elseif ($dcM.Success) { [Convert]::ToInt32($dcM.Groups[1].Value,16) } else { 1800 };\n" +
        "PM-Log ('original idle ac=' + $ac + ' dc=' + $dc);\n" +
        "if ($ac -lt 10 -or $dc -lt 10) {\n" +
        "  powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800;\n" +
        "  powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 1800;\n" +
        "  powercfg /setactive SCHEME_CURRENT;\n" +
        "  PM-Log 'original timeout too small; reset to 1800';\n" +
        "} else {\n" +
        "  powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2;\n" +
        "  powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 2;\n" +
        "  powercfg /setactive SCHEME_CURRENT;\n" +
        "  PM-Log 'display idle set to 2s';\n" +
        "  $restore = 'powercfg /setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE ' + $ac + '; ' +\n" +
        "             'powercfg /setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE ' + $dc + '; ' +\n" +
        "             'powercfg /setactive SCHEME_CURRENT';\n" +
        "  $delay = 'Start-Sleep -Milliseconds 5500; ' + $restore;\n" +
        "  $enc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($delay));\n" +
        "  Start-Process -FilePath 'powershell.exe' -ArgumentList '-NoProfile','-WindowStyle','Hidden','-EncodedCommand',$enc | Out-Null;\n" +
        "}\n";

    private static string FallbackBody(string tag) => tag switch
    {
        "close" => CloseAppsFallback(),
        "screenoff" => ScreenOffFallback(),
        _ => CloseAppsFallback() + "Start-Sleep -Seconds 5;\n" + ScreenOffFallback()
    };

    public static string CloseApps() => HtaLaunch(CloseAsset, "penguinmaster_close.hta", "close", false);

    public static string ScreenOff() => HtaLaunch(ScreenOffAsset, "penguinmaster_screenoff.hta", "screenoff", false);

    public static string CloseAppsAndScreenOff() =>
        HtaLaunch(CloseAsset, "penguinmaster_close.hta", "close_and_screenoff", true) +
        HtaLaunch(ScreenOffAsset, "penguinmaster_screenoff.hta", "close_and_screenoff", false);

    /// <summary>立即执行内联脚本（供「立即关闭应用 / 立即息屏」行动使用）。</summary>
    private static void RunNow(string body)
    {
        try
        {
            var script = "$ErrorActionPreference = 'SilentlyContinue';\n" + body;
            var scriptPath = Path.Combine(Path.GetTempPath(), $"penguinmaster_now_{Guid.NewGuid():N}.ps1");
            // UTF-8 with BOM：Windows PowerShell 5.1 读取无 BOM 的 .ps1 时会按 GB2312 解码，
            // 导致脚本中的中文字面量（powercfg 中文标签）变成乱码。
            File.WriteAllText(scriptPath, script, new UTF8Encoding(true));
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

    public static void CloseAppsNow() => RunNow(CloseApps());
    public static void ScreenOffNow() => RunNow(ScreenOff());
}
