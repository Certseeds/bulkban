using bulkban.Core.Policies;

namespace bulkban.core.tests.Policies;

public class PolicyIdTests
{
    [Fact]
    public void ToPolicyIdStringWrapsUppercaseGuidInBraces()
    {
        var id = new Guid("abcdef01-2345-6789-abcd-ef0123456789");

        Assert.Equal("{ABCDEF01-2345-6789-ABCD-EF0123456789}", PolicyId.ToPolicyIdString(id));
    }
}
