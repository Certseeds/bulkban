using bulkban.Core;

namespace bulkban.Store;

internal static class FileHashing
{
    internal static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Hashing.Sha256Hex(stream);
    }

    /// <summary>写 `<hex>  <文件名>` 形式的 sidecar,兼容 sha256sum -c。</summary>
    internal static void WriteSidecar(string path)
    {
        var line = Hashing.SidecarContent(Path.GetFileName(path), Sha256File(path));
        File.WriteAllText(path + ".sha256", line);
    }
}
