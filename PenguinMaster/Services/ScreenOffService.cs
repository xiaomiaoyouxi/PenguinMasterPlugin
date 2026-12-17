using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PenguinMaster.Services;

/// <summary>
/// 希沃白板「真正熄屏」服务。
///
/// 原理：临时把当前电源计划的「关闭显示器」超时改为 2 秒并立即应用，
/// 让显示器进入硬件级休眠（而不是用软件盖一层黑屏），等待数秒后再恢复原值。
/// 该逻辑源自用户提供的 息屏.hta 脚本，用 C# 忠实复刻。
/// </summary>
public static class ScreenOffService
{
    private const int TriggerSeconds = 2;       // 触发熄屏的超时（秒）
    private const int RestoreDelayMs = 5500;    // 熄屏后恢复原设置的等待时间
    private const int DefaultSeconds = 1800;    // 读取失败时的默认超时（30 分钟）

    /// <summary>
    /// 执行熄屏：保存当前 AC/DC 显示器超时 → 临时改为 2 秒 → 等待 → 恢复。
    /// </summary>
    /// <returns>是否成功发起熄屏</returns>
    public static bool PerformScreenOff()
    {
        try
        {
            var (ac, dc) = QueryVideoIdleTimeouts();

            // 若原设置本来就小于 10 秒，按 HTA 原逻辑：改为 30 分钟并退出，
            // 避免把已经很短的超时进一步破坏。
            if (ac < 10 || dc < 10)
            {
                SetVideoIdleTimeouts(DefaultSeconds, DefaultSeconds);
                ApplyActiveScheme();
                return false;
            }

            // 临时改为 2 秒并立即应用 → 显示器真正熄灭
            SetVideoIdleTimeouts(TriggerSeconds, TriggerSeconds);
            ApplyActiveScheme();

            // 让屏幕保持熄灭 RestoreDelayMs 毫秒后恢复原设置
            _ = RestoreAfterDelayAsync(ac, dc);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task RestoreAfterDelayAsync(int ac, int dc)
    {
        await Task.Delay(RestoreDelayMs);
        try
        {
            SetVideoIdleTimeouts(ac, dc);
            ApplyActiveScheme();
        }
        catch
        {
            // 恢复失败时静默处理，避免影响主程序
        }
    }

    /// <summary>
    /// 读取当前电源计划的 AC/DC「关闭显示器」超时（秒）。
    /// 兼容两种输出格式：十六进制索引（现代 powercfg）与 HH:MM:SS（部分系统）。
    /// </summary>
    private static (int ac, int dc) QueryVideoIdleTimeouts()
    {
        var output = RunPowerCfg("/query SCHEME_CURRENT SUB_VIDEO VIDEOIDLE");

        // 兼容中文与英文 Windows 的 powercfg 标签
        var ac = ParseTimeout(output, "(?:Current AC Power Setting Index|当前交流电源设置索引)", isHex: true);
        var dc = ParseTimeout(output, "(?:Current DC Power Setting Index|当前直流电源设置索引)", isHex: true);

        if (ac is null || dc is null)
        {
            // 回退：尝试从全文匹配 HH:MM:SS（与 HTA 脚本一致）
            var timeMatches = Regex.Matches(output, @"\d{2}:\d{2}:\d{2}");
            if (timeMatches.Count >= 2)
            {
                ac = TimeToSeconds(timeMatches[0].Value);
                dc = TimeToSeconds(timeMatches[1].Value);
            }
            else if (timeMatches.Count == 1)
            {
                ac = TimeToSeconds(timeMatches[0].Value);
                dc = DefaultSeconds;
            }
        }

        return (ac ?? DefaultSeconds, dc ?? DefaultSeconds);
    }

    private static int? ParseTimeout(string output, string label, bool isHex)
    {
        var match = Regex.Match(output, label + @":\s*0x([0-9a-fA-F]+)");
        if (!match.Success)
        {
            return null;
        }

        if (int.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }
        return null;
    }

    private static int TimeToSeconds(string time)
    {
        var parts = time.Split(':');
        if (parts.Length == 3 &&
            int.TryParse(parts[0], out var h) &&
            int.TryParse(parts[1], out var m) &&
            int.TryParse(parts[2], out var s))
        {
            return h * 3600 + m * 60 + s;
        }
        return DefaultSeconds;
    }

    private static void SetVideoIdleTimeouts(int acSeconds, int dcSeconds)
    {
        RunPowerCfg($"/setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE {acSeconds}");
        RunPowerCfg($"/setdcvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE {dcSeconds}");
    }

    private static void ApplyActiveScheme()
    {
        RunPowerCfg("/setactive SCHEME_CURRENT");
    }

    private static string RunPowerCfg(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powercfg",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return string.Empty;
        }

        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(3000);
        return output;
    }
}
