using System.Security.Cryptography;

namespace bulkban.Core;

/// <summary>
/// manifest、sidecar 与校验共用的 SHA-256 文本形式(小写 hex)。
/// 文件读写留给调用方:core 也会跑在浏览器里。
/// </summary>
internal static class Hashing
{
    internal static string Sha256Hex(byte[] content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    internal static string Sha256Hex(Stream content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    /// <summary>sidecar 内容:`&lt;hex&gt;  &lt;文件名&gt;\n`,兼容 sha256sum -c。</summary>
    internal static string SidecarContent(string fileName, string hash) =>
        $"{hash}  {fileName}\n";
}
