using System.Diagnostics;

namespace bulkban.core.tests.Support;

/// <summary>测试侧调用系统 ConfigCI;缺模块时先由调用方检查 <see cref="IsAvailable"/>。</summary>
internal static class ConfigCiRunner
{
    internal static bool IsAvailable()
    {
        // 用 SystemRoot 拼路径:SpecialFolder.System 有时返回 C:\WINDOWS 这类别名。
        var module = Path.Combine(
            SystemRoot, "System32", "WindowsPowerShell", "v1.0", "Modules", "ConfigCI", "ConfigCI.psd1");
        return File.Exists(module);
    }

    /// <summary>把 XML 转成 CIP;失败时抛出带 stderr 的异常。</summary>
    internal static void ConvertToCip(string xmlPath, string cipPath)
    {
        var psi = new ProcessStartInfo(PowerShellPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in new[]
        {
            "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command",
            $"ConvertFrom-CIPolicy -XmlFilePath '{xmlPath}' -BinaryFilePath '{cipPath}'",
        })
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi)!;
        // 两路都要在等待前启动读取:只读 stderr 时,stdout 写满管道会与子进程互等。
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        _ = stdout.GetAwaiter().GetResult();
        var standardError = stderr.GetAwaiter().GetResult();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"ConvertFrom-CIPolicy 失败: {standardError}");
        }
    }

    private static string SystemRoot =>
        Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows";

    private static string PowerShellPath =>
        Path.Combine(SystemRoot, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
}
