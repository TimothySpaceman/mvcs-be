using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class ForbiddenException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status403Forbidden, message, inner);
