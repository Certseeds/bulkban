using System.Text.Json;
using bulkban.Core.Policies;

namespace bulkban.Store;

/// <summary>读取 exe 产物目录里的 manifest.json;CLI 的 install/remove/verify 共用。</summary>
internal static class ManifestStore
{
    /// <summary>与 core 的布局共用同一个文件名,避免两处字面量漂移。</summary>
    internal const string FileName = OutputLayout.ManifestFileName;

    internal static string PathIn(string outputDir) => Path.Combine(outputDir, FileName);

    /// <summary>文件缺失或解析失败时 Manifest 为 null,Error 为对应文案。</summary>
    internal static (Manifest? Manifest, string? Error) Load(string outputDir)
    {
        var path = PathIn(outputDir);
        if (!File.Exists(path))
        {
            return (null, $"找不到 manifest.json:{path}");
        }

        try
        {
            var manifest = JsonSerializer.Deserialize(
                File.ReadAllText(path),
                ManifestJsonContext.Default.Manifest);
            return manifest is null
                ? (null, $"manifest.json 无法解析:{path}")
                : (manifest, null);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return (null, $"manifest.json 无法解析:{path}:{ex.Message}");
        }
    }
}
