namespace bulkban.Wdac;

internal interface IPowerShellHost
{
    bool IsConfigCiAvailable();

    void ConvertToCip(string xmlPath, string cipPath);
}
