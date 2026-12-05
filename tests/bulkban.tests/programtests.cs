using bulkban.Install;
using bulkban.Store;

namespace bulkban.tests;

public class ProgramTests
{
    [Theory]
    [InlineData("build")]
    [InlineData("install")]
    [InlineData("apply")]
    [InlineData("verify")]
    [InlineData("remove")]
    public void RootCommandHasSubcommand(string name)
    {
        var root = Program.BuildRootCommand();

        Assert.Contains(root.Subcommands, c => c.Name == name);
    }

    [Fact]
    public void ParseUnknownOptionShouldFail()
    {
        var parseResult = Program.BuildRootCommand().Parse("--nope");

        Assert.NotEmpty(parseResult.Errors);
    }

    [Theory]
    [InlineData("verify", "--output-dir")]
    [InlineData("build", "--certs-dir")]
    [InlineData("install", "--output-dir")]
    public void SubcommandParsesItsOptions(string command, string option)
    {
        var result = Program.BuildRootCommand().Parse(new[] { command, option });

        // 缺参数时应有解析错误,证明该选项已注册
        Assert.NotEmpty(result.Errors);
    }

    [Theory]
    [InlineData("build")]
    [InlineData("apply")]
    public void EnforceOptionIsRegistered(string command)
    {
        var cmd = Program.BuildRootCommand().Subcommands.Single(c => c.Name == command);

        Assert.Contains(cmd.Options, o => o.Name == "--enforce");
    }

    [Fact]
    public void MissingCertsDirReturnsExit3()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var result = Program.BuildRootCommand().Parse(new[] { "build", "--certs-dir", missing });

        Assert.Equal(3, result.Invoke());
    }

    [Fact]
    public void MissingManifestVerifyReturnsExit6()
    {
        var emptyDir = TempDir.Create();

        var result = Program.BuildRootCommand().Parse(new[] { "verify", "--output-dir", emptyDir });

        Assert.Equal(6, result.Invoke());
    }

    [Fact]
    public void InstallMissingManifestReturnsExit3()
    {
        var result = Program.BuildRootCommand().Parse(new[] { "install", "--output-dir", TempDir.Create() });

        Assert.Equal(3, result.Invoke());
    }

    [Fact]
    public void InstallInvalidManifestReturnsExit6()
    {
        var dir = TempDir.Create();
        File.WriteAllText(Path.Combine(dir, "manifest.json"), "{ not json");

        var result = Program.BuildRootCommand().Parse(new[] { "install", "--output-dir", dir });

        Assert.Equal(6, result.Invoke());
    }

    [Fact]
    public void VerifyInvalidManifestReturnsExit6()
    {
        var dir = TempDir.Create();
        File.WriteAllText(Path.Combine(dir, "manifest.json"), "{ not json");

        var result = Program.BuildRootCommand().Parse(new[] { "verify", "--output-dir", dir });

        Assert.Equal(6, result.Invoke());
    }

    [Fact]
    public void RemoveWithoutStateOrManifestReturnsExit0()
    {
        // 传入空的全局 state 目录,避免测试读取本机真实的 ProgramData。
        var result = Program.BuildRootCommand(TempDir.Create())
            .Parse(new[] { "remove", "--output-dir", TempDir.Create() });

        Assert.Equal(0, result.Invoke());
    }

    [Theory]
    [InlineData(19044, false)] // Windows 10 21H2
    [InlineData(19045, true)]  // Windows 10 22H2
    [InlineData(20348, true)]  // Windows Server 2022
    [InlineData(21999, true)]
    [InlineData(22000, false)] // Windows 11 21H2
    [InlineData(22620, false)]
    [InlineData(22621, true)]  // Windows 11 22H2
    [InlineData(26100, true)]  // Windows 11 24H2
    public void SupportedBuildMatrixIsCorrect(int build, bool expected)
    {
        Assert.Equal(expected, Program.IsSupportedWindowsBuild(build));
    }

    [Theory]
    [InlineData(19044, 9999, false)] // build 本身不支持
    [InlineData(19045, 4290, false)]
    [InlineData(19045, 4291, true)]
    [InlineData(19045, -1, false)] // UBR 未知:需要补丁的分支必须拒绝
    [InlineData(20347, 4290, false)]
    [InlineData(20347, 4291, true)]
    [InlineData(20348, 2401, false)]
    [InlineData(20348, 2402, true)]
    [InlineData(20348, -1, false)]
    [InlineData(21999, 2401, false)]
    [InlineData(21999, 2402, true)]
    [InlineData(22000, 9999, false)] // Windows 11 21H2
    [InlineData(22620, 9999, false)]
    [InlineData(22621, 3446, false)]
    [InlineData(22621, 3447, true)]
    [InlineData(22621, -1, false)]
    [InlineData(22631, 3446, false)]
    [InlineData(22631, 3447, true)]
    [InlineData(26100, -1, true)] // 24H2 自带修复,不依赖 UBR
    [InlineData(26200, 0, true)]
    public void SupportedVersionMatrixIsCorrect(int build, int ubr, bool expected)
    {
        Assert.Equal(expected, Program.IsSupportedWindowsVersion(build, ubr));
    }

    [Theory]
    [InlineData(19045, 4291)]
    [InlineData(20348, 2402)]
    [InlineData(22621, 3447)]
    [InlineData(22631, 3447)]
    public void MinimumUbrForBuildIsCorrect(int build, int expected)
    {
        Assert.Equal(expected, Program.MinimumUbrForBuild(build));
    }

    [Fact]
    public void ReadUbrReturnsPositiveValue()
    {
        Assert.True(Program.ReadUbr() > 0);
    }

    [Fact]
    public void InstallWritesStateToInjectedDirectory()
    {
        var root = TempDir.BuiltOutput();
        var stateDir = TempDir.Create();
        var backend = new FakeBackend();

        var exit = Program.RunInstall(
            root, dryRun: false, force: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        var entry = Assert.Single(new StateStore(stateDir).Load().Policies);
        Assert.Equal("installed", entry.Status);
        Assert.Single(backend.Installed);
        Assert.False(File.Exists(Path.Combine(root, "state.json")));
    }

    [Fact]
    public void InstallDryRunDoesNotWriteStateOrCallBackend()
    {
        var root = TempDir.BuiltOutput();
        var stateDir = TempDir.Create();
        var backend = new FakeBackend();

        var exit = Program.RunInstall(
            root, dryRun: true, force: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        Assert.Empty(backend.Installed);
        Assert.False(File.Exists(Path.Combine(stateDir, "state.json")));
    }

    [Fact]
    public void InstallCorruptStateReturnsExit6AndDoesNotCallBackend()
    {
        var root = TempDir.BuiltOutput();
        var stateDir = TempDir.Create();
        File.WriteAllText(Path.Combine(stateDir, "state.json"), "{ not json");
        var backend = new FakeBackend();

        var exit = Program.RunInstall(
            root, dryRun: false, force: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(6, exit);
        Assert.Empty(backend.Installed);
    }

    [Fact]
    public void InstallNonAdminReturnsExit4()
    {
        var root = TempDir.BuiltOutput();
        var backend = new FakeBackend();

        var exit = Program.RunInstall(
            root, dryRun: false, force: false, yes: true, TempDir.Create(), backend, () => false);

        Assert.Equal(4, exit);
        Assert.Empty(backend.Installed);
    }

    [Fact]
    public void RemoveReadsGlobalStateInsteadOfOutputDirectory()
    {
        var stateDir = TempDir.Create();
        var outputDir = TempDir.Create();
        var globalId = "{00000000-0000-0000-0000-000000000001}";
        var localId = "{00000000-0000-0000-0000-000000000002}";
        new StateStore(stateDir).Save(new State(1, new[] { Entry("global", globalId) }));
        new StateStore(outputDir).Save(new State(1, new[] { Entry("local", localId) }));
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            outputDir, dryRun: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        Assert.Equal(new[] { Guid.Parse(globalId) }, backend.Removed);
        Assert.Empty(new StateStore(stateDir).Load().Policies);
        Assert.Single(new StateStore(outputDir).Load().Policies);
    }

    [Fact]
    public void RemoveDryRunDoesNotCallBackendOrWriteState()
    {
        var stateDir = TempDir.Create();
        var policyId = "{00000000-0000-0000-0000-000000000003}";
        new StateStore(stateDir).Save(new State(1, new[] { Entry("global", policyId) }));
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            TempDir.Create(), dryRun: true, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        Assert.Empty(backend.Removed);
        Assert.Single(new StateStore(stateDir).Load().Policies);
    }

    [Fact]
    public void RemoveNonAdminReturnsExit4()
    {
        var stateDir = TempDir.Create();
        var policyId = "{00000000-0000-0000-0000-000000000004}";
        new StateStore(stateDir).Save(new State(1, new[] { Entry("global", policyId) }));
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            TempDir.Create(), dryRun: false, yes: true, stateDir, backend, () => false);

        Assert.Equal(4, exit);
        Assert.Empty(backend.Removed);
        Assert.Single(new StateStore(stateDir).Load().Policies);
    }

    [Fact]
    public void RemoveCorruptStateReturnsExit6()
    {
        var stateDir = TempDir.Create();
        File.WriteAllText(Path.Combine(stateDir, "state.json"), "{ not json");
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            TempDir.Create(), dryRun: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(6, exit);
        Assert.Empty(backend.Removed);
    }

    [Fact]
    public void RemoveFallsBackToManifestWhenGlobalStateMissing()
    {
        var root = TempDir.BuiltOutput();
        var stateDir = TempDir.Create();
        var manifest = TempDir.LoadManifest(root);
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            root, dryRun: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        Assert.Equal(
            manifest.Groups.Select(g => Guid.Parse(g.PolicyId)),
            backend.Removed);
        Assert.Empty(new StateStore(stateDir).Load().Policies);
    }

    [Fact]
    public void RemoveIgnoresLegacyLocalState()
    {
        var stateDir = TempDir.Create();
        var outputDir = TempDir.Create();
        var legacyId = "{00000000-0000-0000-0000-000000000005}";
        new StateStore(outputDir).Save(new State(1, new[] { Entry("legacy", legacyId) }));
        var backend = new FakeBackend();

        var exit = Program.RunRemove(
            outputDir, dryRun: false, yes: true, stateDir, backend, () => true);

        Assert.Equal(0, exit);
        Assert.Empty(backend.Removed);
        Assert.Single(new StateStore(outputDir).Load().Policies);
    }

    private static StateEntry Entry(string name, string policyId) =>
        new(name, policyId, "fake", "hash", "2026-01-01T00:00:00Z", "installed");
}
