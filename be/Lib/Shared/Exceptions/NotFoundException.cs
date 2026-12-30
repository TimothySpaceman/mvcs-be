using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class NotFoundException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status404NotFound, message, inner);
