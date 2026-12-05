using bulkban.Install;
using bulkban.Store;

namespace bulkban.tests.Install;

public class StateStoreTests
{
    [Fact]
    public void LoadMissingReturnsEmpty()
    {
        var store = new StateStore(TempDir.Create());

        Assert.Empty(store.Load().Policies);
    }

    [Fact]
    public void SaveOverwritesExistingStateAndLeavesNoTempFiles()
    {
        var dir = TempDir.Create();
        var store = new StateStore(dir);
        store.Save(new State(1, new[] { Entry("first") }));

        store.Save(new State(1, new[] { Entry("second") }));

        var state = store.Load();
        Assert.Equal("second", Assert.Single(state.Policies).Name);
        Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
    }

    [Fact]
    public void LoadRejectsCorruptJson()
    {
        var store = StoreWithJson("{ not json");

        Assert.Throws<InvalidOperationException>(() => store.Load());
    }

    [Fact]
    public void LoadRejectsNullPolicies()
    {
        var store = StoreWithJson("""{"schemaVersion":1,"policies":null}""");

        Assert.Throws<InvalidOperationException>(() => store.Load());
    }

    private static StateStore StoreWithJson(string json)
    {
        var dir = TempDir.Create();
        File.WriteAllText(Path.Combine(dir, "state.json"), json);
        return new StateStore(dir);
    }

    private static StateEntry Entry(string name) =>
        new(name, "{00000000-0000-0000-0000-000000000001}", "fake", "hash", "2026-01-01T00:00:00Z", "installed");
}
