using bulkban.Core.Policies;

namespace bulkban.core.tests.Policies;

public class PolicyIdTests
{
    [Fact]
    public void ToPolicyIdStringWrapsUppercaseGuidInBraces()
    {
        var id = new Guid("11111111-2222-4333-8444-555555555555");

        Assert.Equal("{11111111-2222-4333-8444-555555555555}", PolicyId.ToPolicyIdString(id));
    }
}
