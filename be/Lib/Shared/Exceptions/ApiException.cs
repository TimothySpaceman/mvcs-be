namespace Lib.Shared.Exceptions;

public abstract class ApiException(int statusCode, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public int StatusCode => statusCode;
}
