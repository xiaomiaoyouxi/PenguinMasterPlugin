using System.Text;

namespace PenguinMaster.Services;

/// <summary>
/// 生成「到点后由独立 PowerShell 进程直接执行」的动作脚本。
/// HTA 使用英文文件名（close.hta / screenoff.hta）避免中文路径编码问题。
/// </summary>
public static class ActionCommands
{
    private const string CloseHta = "close.hta";
    private const string ScreenOffHta = "screenoff.hta";
    private const string MshtaPath = @"C:\Windows\System32\mshta.exe";

    public static string ScriptsDir => Path.Combine(
        Path.GetDirectoryName(typeof(ActionCommands).Assembly.Location) ?? AppContext.BaseDirectory,
        "scripts");

    private static string HtaPath(string name) => Path.Combine(ScriptsDir, name);

    private static string RunHta(string name)
    {
        var path = HtaPath(name).Replace("'", "''");
        // 必须用 Normal 窗口启动：隐藏窗口会导致 HTA 的 window_onload/focus 失效、
        // SetTopMost 取不到主窗口句柄，这正是关闭应用/息屏不执行的根因。
        return $"Start-Process -FilePath '{MshtaPath}' -ArgumentList '\"{path}\"' -WindowStyle Normal | Out-Null;";
    }

    private static string Header() => "$ErrorActionPreference = 'SilentlyContinue';\n";

    public static string CloseApps() => Header() + RunHta(CloseHta) + "\n";

    public static string ScreenOff() => Header() + RunHta(ScreenOffHta) + "\n";

    public static void RunHtaNow(string name)
    {
        try
        {
            var path = HtaPath(name);
            if (!File.Exists(path)) return;
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = MshtaPath,
                Arguments = $"\"{path}\"",
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch { /* 静默失败 */ }
    }

    public static void CloseAppsNow() => RunHtaNow(CloseHta);
    public static void ScreenOffNow() => RunHtaNow(ScreenOffHta);

    public static string CloseAppsAndScreenOff()
    {
        var sb = new StringBuilder();
        sb.Append(Header());
        sb.AppendLine(RunHta(CloseHta));
        sb.AppendLine("Start-Sleep -Seconds 5;");
        sb.AppendLine(RunHta(ScreenOffHta));
        return sb.ToString();
    }
}
