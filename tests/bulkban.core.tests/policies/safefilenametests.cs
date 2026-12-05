using bulkban.Core.Policies;

namespace bulkban.core.tests.Policies;

public class SafeFileNameTests
{
    [Theory]
    [InlineData("a:b", "a_b")]
    [InlineData("a<b>c", "a_b_c")]
    [InlineData("a/b\\c", "a_b_c")]
    [InlineData("a|b?c*d\"e", "a_b_c_d_e")]
    [InlineData("name.", "name")]
    [InlineData("a\tb", "a_b")]
    public void ReplacesWindowsInvalidCharactersEvenOnUnix(string input, string expected)
    {
        Assert.Equal(expected, SafeFileName.From(input));
    }

    [Fact]
    public void KeepsNonAsciiNames()
    {
        Assert.Equal("测试-组", SafeFileName.From("测试-组"));
    }
}
