using System.Diagnostics;

namespace PenguinMaster.Services;

/// <summary>
/// 关闭任务栏中的应用窗口。
/// 任务栏应用可通过「进程具有非零 MainWindowHandle 且标题非空」快速识别。
/// </summary>
public static class TaskbarAppCloser
{
    /// <summary>
    /// 优雅关闭所有带可见任务栏窗口的应用。
    /// 会跳过系统关键进程、ClassIsland 自身以及无窗口的后台进程。
    /// </summary>
    /// <returns>(已请求关闭数, 跳过数)</returns>
    public static (int closed, int skipped) CloseAllTaskbarApps()
    {
        var closed = 0;
        var skipped = 0;
        var ownProcessId = Environment.ProcessId;

        // 这些进程即使有窗口也不应被自动关闭
        var protectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer",      // 桌面壳
            "ClassIsland",
            "ClassIsland.Desktop",
            "dwm",
            "winlogon",
            "csrss",
            "lsass",
            "services",
            "System",
            "sihost",
            "ApplicationFrameHost",
            "ShellExperienceHost",
            "SearchHost",
            "StartMenuExperienceHost",
            "TextInputHost",
            "LockApp",
            "LogonUI",
            "PowerShell",    // 避免关闭执行本任务的宿主
            "pwsh",
            "cmd",
            "conhost",
            "WindowsTerminal",
            "mshta",         // 避免关闭息屏脚本自身
            "penguinmaster"  // 本插件宿主（若以独立进程存在）
        };

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                if (process.Id == ownProcessId)
                {
                    skipped++;
                    continue;
                }

                if (protectedNames.Contains(process.ProcessName))
                {
                    skipped++;
                    continue;
                }

                // 任务栏应用的可识别特征：拥有主窗口句柄且标题非空
                if (process.MainWindowHandle == IntPtr.Zero || string.IsNullOrWhiteSpace(process.MainWindowTitle))
                {
                    skipped++;
                    continue;
                }

                if (process.CloseMainWindow())
                {
                    closed++;
                }
                else
                {
                    skipped++;
                }
            }
            catch
            {
                // 进程可能已退出或无权访问，忽略
                skipped++;
            }
            finally
            {
                process.Dispose();
            }
        }

        return (closed, skipped);
    }
}
