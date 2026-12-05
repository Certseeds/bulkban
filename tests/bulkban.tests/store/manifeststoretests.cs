using bulkban.Store;
using bulkban.tests.Support;

namespace bulkban.tests.Store;

public class ManifestStoreTests
{
    [Fact]
    public void MissingManifestReturnsError()
    {
        var dir = TempDir.Create();

        var (manifest, error) = ManifestStore.Load(dir);

        Assert.Null(manifest);
        Assert.Equal($"找不到 manifest.json:{ManifestStore.PathIn(dir)}", error);
    }

    [Fact]
    public void InvalidManifestReturnsParseErrorIncludingPath()
    {
        var dir = TempDir.Create();
        File.WriteAllText(ManifestStore.PathIn(dir), "{ not json");

        var (manifest, error) = ManifestStore.Load(dir);

        Assert.Null(manifest);
        Assert.NotNull(error);
        Assert.StartsWith($"manifest.json 无法解析:{ManifestStore.PathIn(dir)}", error, StringComparison.Ordinal);
    }

    [Fact]
    public void NullJsonManifestReturnsParseError()
    {
        var dir = TempDir.Create();
        File.WriteAllText(ManifestStore.PathIn(dir), "null");

        var (manifest, error) = ManifestStore.Load(dir);

        Assert.Null(manifest);
        Assert.Equal($"manifest.json 无法解析:{ManifestStore.PathIn(dir)}", error);
    }

    [Fact]
    public void ValidManifestIsLoaded()
    {
        var dir = TempDir.BuiltOutput();

        var (manifest, error) = ManifestStore.Load(dir);

        Assert.NotNull(manifest);
        Assert.Null(error);
        Assert.NotEmpty(manifest.Groups);
    }
}
