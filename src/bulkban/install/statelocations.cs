namespace bulkban.Install;

/// <summary>install/remove 的 state 文件位置。</summary>
internal static class StateLocations
{
    /// <summary>%ProgramData%\@nanoseeds\bulkban,与 npm scope 命名空间一致。</summary>
    internal static string GlobalDirectory => GlobalDirectoryUnder(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));

    internal static string GlobalDirectoryUnder(string programData)
    {
        if (string.IsNullOrWhiteSpace(programData) || !Path.IsPathFullyQualified(programData))
        {
            throw new InvalidOperationException($"无法确定 ProgramData 目录:{programData}");
        }

        return Path.Combine(programData, "@nanoseeds", "bulkban");
    }
}
