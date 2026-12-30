using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class UnauthorizedException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status401Unauthorized, message, inner);
