using bulkban.Core.Policies;

namespace bulkban.core.tests.Policies;

public class PolicyModeExtensionsTests
{
    [Theory]
    [InlineData("audit", "audit")]
    [InlineData("AUDIT", "audit")]
    [InlineData("enforce", "enforce")]
    [InlineData("Enforce", "enforce")]
    public void ParsesManifestValuesCaseInsensitively(string value, string expected)
    {
        Assert.Equal(expected, value.FromManifestValue()?.ToManifestValue());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ban")]
    public void UnknownValuesReturnNull(string? value)
    {
        Assert.Null(value.FromManifestValue());
    }

    [Theory]
    [InlineData("audit")]
    [InlineData("enforce")]
    public void ToManifestValueRoundTrips(string value)
    {
        var mode = value.FromManifestValue();

        Assert.NotNull(mode);
        Assert.Equal(value, mode.Value.ToManifestValue());
    }
}
