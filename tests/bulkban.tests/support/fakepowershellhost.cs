using System.Text;
using bulkban.Wdac;

namespace bulkban.tests.Support;

/// <summary>不依赖 ConfigCI 的测试替身:只做文件级操作,够验证管线。</summary>
internal sealed class FakePowerShellHost : IPowerShellHost
{
    /// <summary>记录 CIP 转换次数,用于断言失败发生在任何 PowerShell 调用之前。</summary>
    public int ConvertCount { get; private set; }

    public bool IsConfigCiAvailable() => true;

    public void ConvertToCip(string xmlPath, string cipPath)
    {
        ConvertCount++;
        // 模拟真实 CIP 头部:offset 0x26 的 bit 0 表示 Audit Mode,
        // 其余内容附带 XML,便于断言 hash 行为。
        var xml = File.ReadAllText(xmlPath);
        var xmlBytes = Encoding.UTF8.GetBytes(xml);
        var bytes = new byte[64 + xmlBytes.Length];
        bytes[0x26] = xml.Contains("Enabled:Audit Mode", StringComparison.Ordinal)
            ? (byte)0x89
            : (byte)0x88;
        xmlBytes.CopyTo(bytes, 64);
        File.WriteAllBytes(cipPath, bytes);
    }
}
