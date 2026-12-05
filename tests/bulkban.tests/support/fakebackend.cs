using bulkban.Install;

namespace bulkban.tests.Support;

internal sealed class FakeBackend : IBackend
{
    public string Name { get; init; } = "fake";

    internal bool InstallResult { get; set; } = true;
    internal bool RemoveResult { get; set; } = true;
    internal Queue<bool>? InstallResults { get; set; }
    internal Action<Guid>? OnInstall { get; set; }

    internal List<Guid> Installed { get; } = new();
    internal List<Guid> Removed { get; } = new();

    public bool Install(string cipPath, Guid policyId)
    {
        Installed.Add(policyId);
        OnInstall?.Invoke(policyId);
        return InstallResults is { Count: > 0 } ? InstallResults.Dequeue() : InstallResult;
    }

    public bool Remove(Guid policyId)
    {
        Removed.Add(policyId);
        return RemoveResult;
    }

    public void Refresh()
    {
    }
}
