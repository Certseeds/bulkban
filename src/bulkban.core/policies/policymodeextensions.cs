namespace bulkban.Core.Policies;

internal static class PolicyModeExtensions
{
    internal static string ToManifestValue(this PolicyMode mode) =>
        mode == PolicyMode.Audit ? "audit" : "enforce";

    /// <summary>解析 manifest 里的模式值;大小写不敏感,未知值返回 null。</summary>
    internal static PolicyMode? FromManifestValue(this string? value) =>
        value?.ToLowerInvariant() switch
        {
            "audit" => PolicyMode.Audit,
            "enforce" => PolicyMode.Enforce,
            _ => null,
        };

    /// <summary>该模式的 XML 中间产物目录,例如 audit-xmls。</summary>
    internal static string XmlDirectory(this PolicyMode mode) =>
        mode.ToManifestValue() + "-xmls";

    /// <summary>该模式的 CIP 产物目录,例如 audit-cips。</summary>
    internal static string CipDirectory(this PolicyMode mode) =>
        mode.ToManifestValue() + "-cips";
}
