using bulkban.Store;

namespace bulkban.Install;

internal static class Installer
{
    internal static InstallPlan Plan(Manifest manifest, string systemRoot, IBackend backend)
    {
        _ = systemRoot;
        return new InstallPlan(manifest.Groups, backend.Name);
    }

    /// <summary>逐组安装;单组失败不中断,结果写入 state。</summary>
    internal static InstallOutcome Execute(
        InstallPlan plan,
        string outputDir,
        IBackend backend,
        StateStore store,
        bool requireReboot,
        Action<string>? progress = null)
    {
        var results = new List<(string Group, bool Success, string Message)>();

        foreach (var group in plan.Groups)
        {
            results.Add(InstallOne(group));
            progress?.Invoke(group.Name);
        }

        if (results.Any(r => r.Success))
        {
            backend.Refresh();
        }

        return new InstallOutcome(results);

        (string Group, bool Success, string Message) InstallOne(ManifestGroup group)
        {
            try
            {
                if (!Guid.TryParse(group.PolicyId, out var guid))
                {
                    return (group.Name, false, $"manifest 中的 policyId 无效:{group.PolicyId}");
                }

                var cip = Path.Combine(outputDir, group.Cip.Replace('/', Path.DirectorySeparatorChar));

                // 先写 pending 记录再改系统:state 写失败时不会有“已安装但无记录”的策略。
                var installedAt = DateTimeOffset.UtcNow.ToString("O");
                var pending = new StateEntry(
                    group.Name,
                    group.PolicyId,
                    backend.Name,
                    FileHashing.Sha256File(cip),
                    installedAt,
                    "installing");
                store.Upsert(pending);

                if (!backend.Install(cip, guid))
                {
                    TryRemovePending(store, group.PolicyId);
                    return (group.Name, false, $"{backend.Name} 返回失败");
                }

                var status = requireReboot ? "pending-reboot" : "installed";
                store.Upsert(pending with { Status = status });

                var message = requireReboot ? "已写入,需要重启后生效" : "已安装";
                return (group.Name, true, message);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or FormatException)
            {
                return (group.Name, false, ex.Message);
            }
        }
    }

    /// <summary>按 state 卸载;not found 视为警告并继续。</summary>
    internal static RemoveOutcome RemoveAll(
        State state,
        IBackend backend,
        StateStore store,
        Action<string>? progress = null)
    {
        var results = new List<(string Group, bool Success, string Message)>();

        foreach (var entry in state.Policies)
        {
            results.Add(RemoveOne(entry));
            progress?.Invoke(entry.Name);
        }

        backend.Refresh();
        return new RemoveOutcome(results);

        (string Group, bool Success, string Message) RemoveOne(StateEntry entry)
        {
            try
            {
                if (!Guid.TryParse(entry.PolicyId, out var guid))
                {
                    return (entry.Name, false, $"state.json 中的 policyId 无效:{entry.PolicyId}");
                }

                if (backend.Remove(guid))
                {
                    store.Remove(entry.PolicyId);
                    return (entry.Name, true, "已移除");
                }

                return (entry.Name, true, "未找到(可能已移除)");
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or FormatException)
            {
                return (entry.Name, false, ex.Message);
            }
        }
    }

    private static void TryRemovePending(StateStore store, string policyId)
    {
        try
        {
            store.Remove(policyId);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            // 保留 pending 记录:策略可能已部分写入,后续 remove 仍可按 PolicyId 尝试清理。
        }
    }
}
