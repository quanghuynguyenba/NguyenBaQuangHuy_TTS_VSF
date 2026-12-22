using KB.Application.Knowledge;
using Xunit;

namespace KB.Tests.Knowledge;

public sealed class SearchOptionsTests
{
    [Fact]
    public void Default_min_score_matches_spec()
    {
        Assert.Equal(0.63, new SearchOptions().MinScore);
    }
}
