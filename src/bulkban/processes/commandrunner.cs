using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace bulkban.Processes;

/// <summary>子进程执行结果;单条输出超过上限时会被截断。</summary>
internal sealed record CommandOutput(int ExitCode, string StandardOutput, string StandardError);

internal static class CommandRunner
{
    /// <summary>stdout/stderr 各自保留的最大字符数,避免把整段输出拼进异常信息。</summary>
    internal const int MaxCapturedLength = 8 * 1024;

    private const string TruncatedSuffix = "...(truncated)";

    /// <summary>
    /// 用 Process 执行命令:stdout 和 stderr 会被并发读取,不会出现
    /// "先读 stdout、stderr 写满管道缓冲区后互等" 的死锁。
    /// </summary>
    internal static CommandOutput Run(string fileName, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(startInfo)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            Task.WaitAll(stdout, stderr);
            process.WaitForExit();

            return new CommandOutput(
                process.ExitCode,
                Truncate(stdout.Result),
                Truncate(stderr.Result));
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException($"无法启动 {fileName}:{ex.Message}", ex);
        }
    }

    private static string Truncate(string value) =>
        value.Length <= MaxCapturedLength
            ? value
            : string.Concat(value.AsSpan(0, MaxCapturedLength), TruncatedSuffix);
}
