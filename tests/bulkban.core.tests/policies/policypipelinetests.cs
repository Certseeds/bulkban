using System.Text;
using bulkban.Core.Certificates;
using bulkban.Core.Policies;
using bulkban.testing;

namespace bulkban.core.tests.Policies;

public class PolicyPipelineTests
{
    private static readonly string[] ExpectedGroups = { "a", "b", "others" };
    private static readonly string[] SkippedThenRsa = { "ecc", "rsa" };

    /// <summary>假的 CIP 转换:把 XML 包一层,便于断言转换被调用过。</summary>
    private static byte[] FakeCip(string xml) => Encoding.UTF8.GetBytes("CIP:" + xml.Length);

    [Fact]
    public void GroupsCertificatesAndProducesArtifacts()
    {
        var certs = new Dictionary<string, byte[]>
        {
            ["a/1.cer"] = TestCertificates.Der(),
            ["b/2.cer"] = TestCertificates.Der(),
            ["3.cer"] = TestCertificates.Der(),
        };

        var artifacts = PolicyPipeline.Build(
            certs.Keys,
            p => certs[p],
            FakeCip,
            PolicyMode.Enforce,
            out var warnings);

        Assert.Equal(ExpectedGroups, artifacts.Select(a => a.GroupName));
        Assert.All(artifacts, a => Assert.Equal(1, a.CertCount));
        Assert.Empty(warnings);
    }

    [Fact]
    public void SkipsGroupsWithoutSupportedCertificates()
    {
        var eccDer = TestCertificates.EcdsaDer();

        var certs = new Dictionary<string, byte[]>
        {
            ["ecc/1.cer"] = eccDer,
            ["rsa/1.cer"] = TestCertificates.Der(),
        };

        var artifacts = PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Enforce, out var warnings);

        Assert.Single(artifacts);
        Assert.Equal("rsa", artifacts[0].GroupName);
        Assert.Contains(warnings, w => w.Contains("ecc", StringComparison.Ordinal));
        Assert.Contains(warnings, w => w.Contains("没有受支持的证书", StringComparison.Ordinal));
    }

    [Fact]
    public void PolicyIdIsDeterministicPerGroup()
    {
        var certs = new Dictionary<string, byte[]> { ["g/1.cer"] = TestCertificates.Der() };

        var first = PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Audit, out _);
        var second = PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Audit, out _);

        Assert.Equal(first[0].PolicyId, second[0].PolicyId);
        Assert.Equal(PolicyId.ForGroup("g"), first[0].PolicyId);
    }

    [Fact]
    public void AuditAndEnforceProduceDifferentXml()
    {
        var certs = new Dictionary<string, byte[]> { ["g/1.cer"] = TestCertificates.Der() };

        var audit = PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Audit, out _);
        var enforce = PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Enforce, out _);

        Assert.Contains("Enabled:Audit Mode", audit[0].Xml, StringComparison.Ordinal);
        Assert.DoesNotContain("Enabled:Audit Mode", enforce[0].Xml, StringComparison.Ordinal);
    }

    [Fact]
    public void ProgressReportsEveryGroupInOrder()
    {
        var certs = new Dictionary<string, byte[]>
        {
            ["a/1.cer"] = TestCertificates.Der(),
            ["b/2.cer"] = TestCertificates.Der(),
            ["3.cer"] = TestCertificates.Der(),
        };
        var reported = new List<string>();

        PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Enforce, out _, reported.Add);

        Assert.Equal(ExpectedGroups, reported);
    }

    [Fact]
    public void ProgressIncludesSkippedGroups()
    {
        var eccDer = TestCertificates.EcdsaDer();

        var certs = new Dictionary<string, byte[]>
        {
            ["ecc/1.cer"] = eccDer,
            ["rsa/1.cer"] = TestCertificates.Der(),
        };
        var reported = new List<string>();

        PolicyPipeline.Build(
            certs.Keys, p => certs[p], FakeCip, PolicyMode.Enforce, out _, reported.Add);

        Assert.Equal(SkippedThenRsa, reported);
    }

    [Fact]
    public void CorruptCertificateThrowsInvalidOperation()
    {
        var certs = new Dictionary<string, byte[]> { ["g/1.cer"] = new byte[] { 0x30, 0x82, 0, 0 } };

        var ex = Assert.Throws<InvalidOperationException>(
            () => PolicyPipeline.Build(
                certs.Keys, p => certs[p], FakeCip, PolicyMode.Enforce, out _));

        Assert.Contains("无法读取证书", ex.Message, StringComparison.Ordinal);
    }
}
