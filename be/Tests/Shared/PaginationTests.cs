using Lib.Shared;
using Lib.Shared.Exceptions;

namespace Tests.Shared;

public class PaginationTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(50, 20)]
    public void AcceptsValuesWithinLimits(int page, int itemsPerPage)
    {
        Pagination.Validate(page, itemsPerPage);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void RejectsValuesOutsideLimits(int page, int itemsPerPage)
    {
        Assert.Throws<BadRequestException>(() => Pagination.Validate(page, itemsPerPage));
    }
}
