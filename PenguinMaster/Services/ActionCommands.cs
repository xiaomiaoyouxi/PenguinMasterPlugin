using System.Text;

namespace PenguinMaster.Services;

/// <summary>
/// 生成「到点后由独立 PowerShell 进程直接执行」的动作脚本。
/// 采用用户提供的 HTA 方案：关闭.hta / 息屏.hta 去掉等待与窗口后，
/// 打开即执行。计时到点后由 mshta 静默运行对应 HTA，脱离 ClassIsland UI 线程。
/// </summary>
public static class ActionCommands
{
    private const string CloseHta = "关闭.hta";
    private const string ScreenOffHta = "息屏.hta";

    /// <summary>获取 HTA 脚本所在目录（插件目录）。</summary>
    public static string ScriptsDir => Path.Combine(
        Path.GetDirectoryName(typeof(ActionCommands).Assembly.Location) ?? AppContext.BaseDirectory,
        "scripts");

    private static string HtaPath(string name) => Path.Combine(ScriptsDir, name);

    /// <summary>运行 HTA 的脚本片段（静默、无窗口）。</summary>
    private static string RunHta(string name)
    {
        var path = HtaPath(name).Replace("'", "''");
        return $"Start-Process -FilePath 'mshta.exe' -ArgumentList '\"{path}\"' -WindowStyle Hidden | Out-Null;";
    }

    /// <summary>关闭所有任务栏应用：运行 关闭.hta。</summary>
    public static string CloseApps()
    {
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue';");
        sb.AppendLine(RunHta(CloseHta));
        return sb.ToString();
    }

    /// <summary>熄屏：运行 息屏.hta。</summary>
    public static string ScreenOff()
    {
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue';");
        sb.AppendLine(RunHta(ScreenOffHta));
        return sb.ToString();
    }

    /// <summary>
    /// 关闭应用并息屏：先运行 关闭.hta，5 秒后再运行 息屏.hta。
    /// mshta 启动的 HTA 本身无等待无窗口，打开即执行。
    /// </summary>
    public static string CloseAppsAndScreenOff()
    {
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue';");
        sb.AppendLine(RunHta(CloseHta));
        sb.AppendLine("Start-Sleep -Seconds 5;");
        sb.AppendLine(RunHta(ScreenOffHta));
        return sb.ToString();
    }
}
