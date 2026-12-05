using System.Text;
using System.Text.Json;
using bulkban.Store;

namespace bulkban.Install;

internal sealed class StateStore
{
    private readonly string _path;

    internal StateStore(string directory)
    {
        _path = Path.Combine(directory, "state.json");
    }

    /// <summary>
    /// 缺失返回空 state;损坏或结构非法时抛出 InvalidOperationException,
    /// 由调用方决定中止还是提示。
    /// </summary>
    internal State Load()
    {
        if (!File.Exists(_path))
        {
            return State.Empty;
        }

        string json;
        try
        {
            json = File.ReadAllText(_path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new InvalidOperationException($"无法读取 state.json:{_path}", ex);
        }

        State? state;
        try
        {
            state = JsonSerializer.Deserialize(json, JsonContext.Default.State);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"state.json 无法解析:{_path}", ex);
        }

        if (state is null || state.Policies is null)
        {
            throw new InvalidOperationException($"state.json 内容无效:{_path}");
        }

        return state;
    }

    internal void Save(State state)
    {
        var dir = Path.GetDirectoryName(_path);
        if (string.IsNullOrEmpty(dir))
        {
            throw new InvalidOperationException($"state.json 路径无效:{_path}");
        }

        Directory.CreateDirectory(dir);

        // 先写唯一临时文件并落盘,再替换;避免中断留下半截 JSON。
        var json = JsonSerializer.Serialize(state, JsonContext.Default.State);
        var temp = Path.Combine(dir, $"state.json.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                try
                {
                    File.Delete(temp);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    // 清理失败不掩蔽主异常;残留的 tmp 文件名唯一,不会影响下一次写入。
                }
            }
        }
    }

    internal void Upsert(StateEntry entry)
    {
        var state = Load();
        var entries = state.Policies.ToList();
        entries.RemoveAll(e => string.Equals(e.PolicyId, entry.PolicyId, StringComparison.OrdinalIgnoreCase));
        entries.Add(entry);
        Save(new State(state.SchemaVersion, entries));
    }

    internal void Remove(string policyId)
    {
        var state = Load();
        var entries = state.Policies
            .Where(e => !string.Equals(e.PolicyId, policyId, StringComparison.OrdinalIgnoreCase))
            .ToList();
        Save(new State(state.SchemaVersion, entries));
    }
}
