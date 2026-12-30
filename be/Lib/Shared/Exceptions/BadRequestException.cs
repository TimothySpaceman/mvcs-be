using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class BadRequestException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status400BadRequest, message, inner);
