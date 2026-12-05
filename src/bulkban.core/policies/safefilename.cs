using System.Security.Cryptography;
using System.Text;

namespace bulkban.Core.Policies;

/// <summary>把组名转成安全的文件名。</summary>
internal static class SafeFileName
{
    /// <summary>
    /// 固定按 Windows 的非法字符集清洗。web 端运行在 Unix 字符集下,
    /// 但产出的 zip 最终要在 Windows 上解压/安装,不能依赖宿主 OS 的判断。
    /// </summary>
    private static readonly char[] Invalid =
        Enumerable.Range(0, 32).Select(i => (char)i)
            .Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' })
            .ToArray();

    internal static string From(string groupName)
    {
        var builder = new StringBuilder(groupName.Length);
        foreach (var ch in groupName)
        {
            builder.Append(Array.IndexOf(Invalid, ch) >= 0 ? '_' : ch);
        }

        var result = builder.ToString().Trim().TrimEnd('.');
        return result.Length == 0 ? "group" : result;
    }

    /// <summary>
    /// 清洗后的名字若与已用名冲突,追加原组名的短 hash,
    /// 避免两个组静默覆盖彼此的 XML/CIP。
    /// </summary>
    internal static string Unique(string groupName, HashSet<string> usedNames)
    {
        var candidate = From(groupName);
        if (usedNames.Add(candidate))
        {
            return candidate;
        }

        var suffix = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(groupName)))[..8];
        candidate = From(groupName) + "_" + suffix;

        if (!usedNames.Add(candidate))
        {
            throw new InvalidOperationException($"无法为组 '{groupName}' 生成唯一文件名。");
        }

        return candidate;
    }
}
