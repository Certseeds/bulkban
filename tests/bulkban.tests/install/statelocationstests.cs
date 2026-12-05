using bulkban.Install;

namespace bulkban.tests.Install;

public class StateLocationsTests
{
    [Fact]
    public void GlobalDirectoryIsProgramDataNanoseedsBulkban()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "@nanoseeds",
            "bulkban");

        Assert.Equal(expected, StateLocations.GlobalDirectory);
        Assert.True(Path.IsPathFullyQualified(StateLocations.GlobalDirectory));
    }

    [Fact]
    public void GlobalDirectoryUnderBuildsExpectedPath()
    {
        var programData = Path.GetFullPath("ProgramData");

        Assert.Equal(
            Path.Combine(programData, "@nanoseeds", "bulkban"),
            StateLocations.GlobalDirectoryUnder(programData));
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative")]
    public void GlobalDirectoryUnderRejectsNonAbsolutePaths(string programData)
    {
        Assert.Throws<InvalidOperationException>(() => StateLocations.GlobalDirectoryUnder(programData));
    }
}
