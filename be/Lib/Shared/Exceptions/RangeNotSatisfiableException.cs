using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Exceptions;

public class RangeNotSatisfiableException(string message, Exception? inner = null)
    : ApiException(StatusCodes.Status416RangeNotSatisfiable, message, inner);
