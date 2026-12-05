using System.Text;

namespace bulkban.Core.Policies;

/// <summary>
/// 把构建产物整理成待写入的文件列表。
/// 目录结构固定为 &lt;mode&gt;-xmls / &lt;mode&gt;-cips,每个文件配一个 .sha256 sidecar,
/// 外加一份该模式的 manifest 与一个空的 manifest.json 占位文件。
/// </summary>
internal static class OutputLayout
{
    /// <summary>exe 的 install/verify 读这个固定名字;两种模式并存时由用户指定用哪份。</summary>
    internal const string PlaceholderManifestName = "manifest.json";

    internal static IReadOnlyList<OutputFile> Arrange(
        IReadOnlyList<PolicyArtifact> artifacts,
        PolicyMode mode)
    {
        var files = new List<OutputFile>();

        foreach (var artifact in artifacts.OrderBy(a => a.GroupName, StringComparer.Ordinal))
        {
            var xmlPath = XmlPath(artifact, mode);
            var cipPath = CipPath(artifact, mode);

            var xmlBytes = XmlBytes(artifact);
            files.Add(new OutputFile(xmlPath, xmlBytes));
            files.Add(Sidecar(xmlPath, xmlBytes));
            files.Add(new OutputFile(cipPath, artifact.Cip));
            files.Add(Sidecar(cipPath, artifact.Cip));
        }

        return files;
    }

    /// <summary>XML 只编码一次:落盘与 manifest/sidecar 的 hash 必须基于同一份字节。</summary>
    private static byte[] XmlBytes(PolicyArtifact artifact) =>
        Encoding.UTF8.GetBytes(artifact.Xml);

    internal static string XmlPath(PolicyArtifact artifact, PolicyMode mode) =>
        $"{mode.XmlDirectory()}/{artifact.FileStem}.xml";

    internal static string CipPath(PolicyArtifact artifact, PolicyMode mode) =>
        $"{mode.CipDirectory()}/{artifact.FileStem}.cip";

    internal static ManifestGroup ToManifestGroup(PolicyArtifact artifact, PolicyMode mode) =>
        new(
            Name: artifact.GroupName,
            PolicyId: PolicyId.ToPolicyIdString(artifact.PolicyId),
            CertCount: artifact.CertCount,
            Unsupported: artifact.Unsupported
                .Select(u => new UnsupportedCert(u.FileName, u.Subject, u.UnsupportedReason ?? string.Empty))
                .ToList(),
            Xml: XmlPath(artifact, mode),
            XmlSha256: Hashing.Sha256Hex(XmlBytes(artifact)),
            Cip: CipPath(artifact, mode),
            CipSha256: Hashing.Sha256Hex(artifact.Cip));

    /// <summary>CLI 与 web 共用的清单构造;组按名称排序,保证可重复。</summary>
    internal static Manifest BuildManifest(
        IReadOnlyList<PolicyArtifact> artifacts,
        PolicyMode mode,
        string certsDir,
        string toolVersion,
        DateTimeOffset generatedAt) =>
        new(
            SchemaVersion: 1,
            ToolVersion: toolVersion,
            GeneratedAt: generatedAt.ToString("O"),
            CertsDir: certsDir,
            Mode: mode.ToManifestValue(),
            Groups: artifacts
                .OrderBy(a => a.GroupName, StringComparer.Ordinal)
                .Select(a => ToManifestGroup(a, mode))
                .ToList());

    /// <summary>
    /// 写一个模式的 manifest。文件名带模式前缀(audit-manifest.json),
    /// 因为同一个产物包里同时有 audit 与 enforce,不能都叫 manifest.json。
    /// </summary>
    internal static OutputFile ManifestFile(
        IReadOnlyList<PolicyArtifact> artifacts,
        PolicyMode mode,
        string certsDir,
        string toolVersion,
        DateTimeOffset generatedAt)
    {
        var manifest = BuildManifest(artifacts, mode, certsDir, toolVersion, generatedAt);
        var json = SerializeManifest(manifest);
        return new OutputFile(mode.ToManifestValue() + "-manifest.json", Encoding.UTF8.GetBytes(json));
    }

    /// <summary>CLI 与 web 共用的 manifest 序列化。</summary>
    internal static string SerializeManifest(Manifest manifest) =>
        System.Text.Json.JsonSerializer.Serialize(
            manifest, ManifestJsonContext.Default.Manifest);

    /// <summary>
    /// 根目录的 manifest.json 只是占位:一个包里同时有 audit 与 enforce,
    /// 没法用单个文件表达,所以这里写一份解释性的空清单。
    /// </summary>
    internal static OutputFile PlaceholderManifest(PolicyMode[] modes) =>
        new(PlaceholderManifestName, Encoding.UTF8.GetBytes(
            "{\n" +
            "  \"note\": \"This package contains both audit and enforce policies.\",\n" +
            "  \"manifests\": [" +
            string.Join(", ", modes.Select(m => "\"" + m.ToManifestValue() + "-manifest.json\"")) +
            "]\n" +
            "}\n"));

    /// <summary>sidecar 内容按规范写相对路径:`<hex>  <相对路径>`,兼容 sha256sum -c。</summary>
    private static OutputFile Sidecar(string path, byte[] content)
    {
        var line = Hashing.SidecarContent(path, Hashing.Sha256Hex(content));
        return new OutputFile(path + ".sha256", Encoding.UTF8.GetBytes(line));
    }
}
