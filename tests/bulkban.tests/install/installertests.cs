using bulkban.Install;
using bulkban.Store;

namespace bulkban.tests.Install;

public class InstallerTests
{
    private static readonly bool[] FirstSucceedsSecondFails = { true, false };
    [Fact]
    public void SelectsActiveWhenCiToolMissing()
    {
        var root = TempDir.Create();
        Directory.CreateDirectory(Path.Combine(root, "System32", "CodeIntegrity", "CiPolicies", "Active"));

        Assert.IsType<ActiveDirectoryBackend>(BackendSelector.Select(root));
    }

    [Fact]
    public void SelectsCiToolWhenPresent()
    {
        var root = TempDir.Create();
        var system32 = Path.Combine(root, "System32");
        Directory.CreateDirectory(system32);
        File.WriteAllText(Path.Combine(system32, "CiTool.exe"), string.Empty);

        Assert.IsType<CiToolBackend>(BackendSelector.Select(root));
    }

    [Fact]
    public void SelectReturnsNullWhenNeitherExists()
    {
        Assert.Null(BackendSelector.Select(TempDir.Create()));
    }

    [Fact]
    public void PlanListsEveryGroupOnce()
    {
        var manifest = TempDir.ManifestWithTwoGroups();
        var backend = new ActiveDirectoryBackend(Path.Combine(TempDir.Create(), "Active"));

        var plan = Installer.Plan(manifest, TempDir.Create(), backend);

        Assert.Equal(2, plan.Groups.Count);
    }

    [Fact]
    public void InstallWritesCipAndState()
    {
        var root = TempDir.BuiltOutput();
        var activeDir = Path.Combine(root, "Active");
        var backend = new ActiveDirectoryBackend(activeDir);
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);

        var outcome = Installer.Execute(Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: true);

        Assert.True(outcome.AllSucceeded);
        Assert.Single(store.Load().Policies);
        Assert.Equal("pending-reboot", store.Load().Policies[0].Status);
        Assert.Single(Directory.GetFiles(activeDir, "*.cip"));
    }

    [Fact]
    public void RemoveDeletesCipAndStateEntry()
    {
        var root = TempDir.BuiltOutput();
        var activeDir = Path.Combine(root, "Active");
        var backend = new ActiveDirectoryBackend(activeDir);
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);
        Installer.Execute(Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: true);

        var outcome = Installer.RemoveAll(store.Load(), backend, store);

        Assert.True(outcome.AllSucceeded);
        Assert.Empty(store.Load().Policies);
        Assert.Empty(Directory.GetFiles(activeDir, "*.cip"));
    }

    [Fact]
    public void ExecuteReportsEachGroupOnce()
    {
        var root = TempDir.BuiltOutput();
        var backend = new ActiveDirectoryBackend(Path.Combine(root, "Active"));
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);
        var reported = new List<string>();

        Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store,
            requireReboot: true, progress: reported.Add);

        Assert.Equal(manifest.Groups.Select(g => g.Name), reported);
    }

    [Fact]
    public void ExecuteReportsFailedGroupToo()
    {
        var root = TempDir.BuiltOutput();
        var backend = new ActiveDirectoryBackend(Path.Combine(root, "Active"));
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);
        var broken = manifest with
        {
            Groups = new[] { manifest.Groups[0] with { PolicyId = "not-a-guid" } },
        };
        var reported = new List<string>();

        var outcome = Installer.Execute(
            Installer.Plan(broken, root, backend), root, backend, store,
            requireReboot: false, progress: reported.Add);

        Assert.False(outcome.AllSucceeded);
        Assert.Equal(broken.Groups.Select(g => g.Name), reported);
        Assert.Empty(store.Load().Policies);
    }

    [Fact]
    public void RemoveReportsEachEntryOnce()
    {
        var root = TempDir.BuiltOutput();
        var backend = new ActiveDirectoryBackend(Path.Combine(root, "Active"));
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);
        Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: true);

        var state = store.Load();
        var expected = state.Policies.Select(p => p.Name).ToList();
        var reported = new List<string>();

        Installer.RemoveAll(state, backend, store, reported.Add);

        Assert.Equal(expected, reported);
    }

    [Fact]
    public void RemoveMissingPolicyIsWarningNotFailure()
    {
        var root = TempDir.Create();
        var activeDir = Path.Combine(root, "Active");
        Directory.CreateDirectory(activeDir);
        var backend = new ActiveDirectoryBackend(activeDir);
        var store = new StateStore(root);
        store.Upsert(new StateEntry(
            "a",
            "{00000000-0000-0000-0000-000000000001}",
            "active",
            "x",
            "2026-10-28T00:00:00Z",
            "installed"));

        var outcome = Installer.RemoveAll(store.Load(), backend, store);

        Assert.True(outcome.AllSucceeded);
        Assert.Contains("未找到", outcome.Results[0].Message);
        Assert.Single(store.Load().Policies);
    }

    [Fact]
    public void InstallWritesPendingStateBeforeBackendCall()
    {
        var root = TempDir.BuiltOutput();
        var backend = new FakeBackend();
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);
        StateEntry? pendingAtInstall = null;
        backend.OnInstall = _ => pendingAtInstall = store.Load().Policies.Single();

        var outcome = Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: false);

        Assert.True(outcome.AllSucceeded);
        Assert.NotNull(pendingAtInstall);
        Assert.Equal("installing", pendingAtInstall!.Status);
        Assert.Equal("installed", store.Load().Policies.Single().Status);
    }

    [Fact]
    public void InstallFailureRemovesPendingStateEntry()
    {
        var root = TempDir.BuiltOutput();
        var backend = new FakeBackend { InstallResult = false };
        var store = new StateStore(root);
        var manifest = TempDir.LoadManifest(root);

        var outcome = Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: false);

        Assert.False(outcome.AllSucceeded);
        Assert.Empty(store.Load().Policies);
    }

    [Fact]
    public void StateWriteFailurePreventsBackendInstall()
    {
        var root = TempDir.BuiltOutput();
        var blocked = Path.Combine(TempDir.Create(), "blocked");
        File.WriteAllText(blocked, "x");
        var store = new StateStore(blocked);
        var backend = new FakeBackend();
        var manifest = TempDir.LoadManifest(root);

        var outcome = Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: false);

        Assert.False(outcome.AllSucceeded);
        Assert.Empty(backend.Installed);
    }

    [Fact]
    public void ExecuteOnlyRecordsSuccessfulGroups()
    {
        var root = TempDir.Create();
        var manifest = TempDir.ManifestWithTwoGroups();
        Directory.CreateDirectory(Path.Combine(root, "audit-cips"));
        File.WriteAllBytes(Path.Combine(root, "audit-cips", "a.cip"), new byte[] { 1 });
        File.WriteAllBytes(Path.Combine(root, "audit-cips", "others.cip"), new byte[] { 2 });
        var store = new StateStore(root);
        var backend = new FakeBackend
        {
            InstallResults = new Queue<bool>(FirstSucceedsSecondFails),
        };

        var outcome = Installer.Execute(
            Installer.Plan(manifest, root, backend), root, backend, store, requireReboot: false);

        Assert.False(outcome.AllSucceeded);
        var entry = Assert.Single(store.Load().Policies);
        Assert.Equal(manifest.Groups[0].Name, entry.Name);
    }
}
