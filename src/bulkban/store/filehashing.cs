using bulkban.Core;

namespace bulkban.Store;

internal static class FileHashing
{
    internal static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Hashing.Sha256Hex(stream);
    }
}
