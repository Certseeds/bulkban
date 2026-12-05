using System.Text;
using System.Text.Json;
using bulkban.Core;
using bulkban.Core.Certificates;
using bulkban.Core.Policies;
using bulkban.core.tests.Support;

namespace bulkban.core.tests.Policies;

public class OutputLayoutTests
{
    private static readonly Guid PolicyId = Guid.Parse("abcdef01-2345-6789-abcd-ef0123456789");
    private static readonly string[] GroupNames = { "Beta", "alpha", "测试-组" };
    private static readonly string[] EnforceFilePaths =
    {
        "enforce-xmls/stem-a.xml",
        "enforce-xmls/stem-a.xml.sha256",
        "enforce-cips/stem-a.cip",
        "enforce-cips/stem-a.cip.sha256",
    };

    private static PolicyArtifact Artifact(string groupName = "group-a", string fileStem = "stem-a") =>
        new(
            groupName,
            PolicyId,
            fileStem,
            2,
            new[]
            {
                new ClassifiedCertificate(
                    "bad.cer",
                    CertReader.Read(TestCertificates.Der()),
                    false,
                    "因为原因"),
            },
            "<SiPolicy />",
            new byte[] { 1, 2, 3 });

    [Fact]
    public void ToManifestGroupMapsArtifactAndHashes()
    {
        var artifact = Artifact();

        var group = OutputLayout.ToManifestGroup(artifact, PolicyMode.Audit);

        Assert.Equal("group-a", group.Name);
        Assert.Equal("{ABCDEF01-2345-6789-ABCD-EF0123456789}", group.PolicyId);
        Assert.Equal(2, group.CertCount);
        var unsupported = Assert.Single(group.Unsupported);
        Assert.Equal("bad.cer", unsupported.File);
        Assert.Equal(artifact.Unsupported[0].Subject, unsupported.Subject);
        Assert.Equal("因为原因", unsupported.Reason);
        Assert.Equal("audit-xmls/stem-a.xml", group.Xml);
        Assert.Equal("audit-cips/stem-a.cip", group.Cip);
        Assert.Equal(Hashing.Sha256Hex(Encoding.UTF8.GetBytes(artifact.Xml)), group.XmlSha256);
        Assert.Equal(Hashing.Sha256Hex(artifact.Cip), group.CipSha256);
    }

    [Fact]
    public void BuildManifestOrdersGroupsOrdinalAndUsesMode()
    {
        var generatedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var artifacts = GroupNames.Select(n => Artifact(n, n)).ToArray();

        var manifest = OutputLayout.BuildManifest(
            artifacts, PolicyMode.Enforce, "C:/certs", "1.2.3", generatedAt);

        Assert.Equal(1, manifest.SchemaVersion);
        Assert.Equal("1.2.3", manifest.ToolVersion);
        Assert.Equal("2026-01-02T03:04:05.0000000+00:00", manifest.GeneratedAt);
        Assert.Equal("C:/certs", manifest.CertsDir);
        Assert.Equal("enforce", manifest.Mode);
        Assert.Equal(GroupNames, manifest.Groups.Select(g => g.Name));
    }

    [Fact]
    public void EmptyArtifactsProduceNoFilesAndEmptyManifest()
    {
        var generatedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        Assert.Empty(OutputLayout.Arrange(Array.Empty<PolicyArtifact>(), PolicyMode.Audit));

        var manifest = OutputLayout.BuildManifest(
            Array.Empty<PolicyArtifact>(), PolicyMode.Audit, "C:/certs", "1.0", generatedAt);
        Assert.Empty(manifest.Groups);

        var file = OutputLayout.ManifestFile(
            Array.Empty<PolicyArtifact>(), PolicyMode.Audit, "C:/certs", "1.0", generatedAt);
        Assert.Equal("audit-manifest.json", file.Path);
        var parsed = JsonSerializer.Deserialize(
            Encoding.UTF8.GetString(file.Content), ManifestJsonContext.Default.Manifest);
        Assert.NotNull(parsed);
        Assert.Empty(parsed.Groups);
    }

    [Fact]
    public void ArrangeUsesModeDirectoriesAndRelativeSidecars()
    {
        var artifact = Artifact();

        var files = OutputLayout.Arrange(new[] { artifact }, PolicyMode.Enforce);

        Assert.Equal(EnforceFilePaths, files.Select(f => f.Path));

        var xmlSidecar = files.Single(f => f.Path == "enforce-xmls/stem-a.xml.sha256");
        Assert.Equal(
            $"{Hashing.Sha256Hex(Encoding.UTF8.GetBytes(artifact.Xml))}  enforce-xmls/stem-a.xml\n",
            Encoding.UTF8.GetString(xmlSidecar.Content));

        var cipSidecar = files.Single(f => f.Path == "enforce-cips/stem-a.cip.sha256");
        Assert.Equal(
            $"{Hashing.Sha256Hex(artifact.Cip)}  enforce-cips/stem-a.cip\n",
            Encoding.UTF8.GetString(cipSidecar.Content));
    }
}
