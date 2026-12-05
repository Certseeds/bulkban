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
        var startInfo = CreateStartInfo(fileName, arguments);

        try
        {
            // Process.Start 在未真正创建进程时会返回 null;显式抛错,避免后续 NRE。
            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"无法启动 {fileName}:进程未创建");

            // 与 CliWrap 的 PipeSource.Null 保持一致:子进程的 stdin 立即读到 EOF,
            // 不会因为等待输入而挂住。
            process.StandardInput.Close();

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            var (standardOutput, standardError) = AwaitReads(stdout, stderr);
            process.WaitForExit();

            return new CommandOutput(
                process.ExitCode,
                Truncate(standardOutput),
                Truncate(standardError));
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException($"无法启动 {fileName}:{ex.Message}", ex);
        }
    }

    internal static ProcessStartInfo CreateStartInfo(string fileName, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            RedirectStandardInput = true,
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

        return startInfo;
    }

    /// <summary>
    /// 两个读取任务在等待前都已启动;GetAwaiter().GetResult() 会保留原始异常类型,
    /// 不用 Task.WaitAll(它会包成 AggregateException,绕过调用方按 IOException 区分的 catch)。
    /// </summary>
    internal static (string StandardOutput, string StandardError) AwaitReads(
        Task<string> stdout,
        Task<string> stderr)
    {
        var standardOutput = stdout.GetAwaiter().GetResult();
        var standardError = stderr.GetAwaiter().GetResult();
        return (standardOutput, standardError);
    }

    private static string Truncate(string value) =>
        value.Length <= MaxCapturedLength
            ? value
            : string.Concat(value.AsSpan(0, MaxCapturedLength), TruncatedSuffix);
}
