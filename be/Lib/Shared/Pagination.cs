using Lib.Shared.Exceptions;

namespace Lib.Shared;

public static class Pagination
{
    public const int MinPage = 1;
    public const int DefaultItemsPerPage = 20;

    private const int MinItemsPerPage = 1;
    private const int MaxItemsPerPage = 100;

    public static void Validate(int page, int itemsPerPage)
    {
        if (page < MinPage || itemsPerPage is < MinItemsPerPage or > MaxItemsPerPage)
        {
            throw new BadRequestException("Invalid pagination parameters");
        }
    }
}
