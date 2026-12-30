using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class ConflictException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status409Conflict, message, inner);
