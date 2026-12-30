using System.Text.Json;
using Core.Exceptions;
using Lib.Shared.Exceptions;
using Lib.Shared.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Tests.Shared;

public class GlobalExceptionMiddlewareTests
{
    private readonly ILogger<GlobalExceptionMiddleware> _logger =
        Substitute.For<ILogger<GlobalExceptionMiddleware>>();

    public static TheoryData<Exception, int> ExpectedErrors => new()
    {
        { new BadRequestException("Message"), 400 },
        { new UnauthorizedException("Message"), 401 },
        { new ForbiddenException("Message"), 403 },
        { new NotFoundException("Message"), 404 },
        { new CommitNotFoundException("Message"), 404 },
        { new ConflictException("Message"), 409 },
        { new RangeNotSatisfiableException("Message"), 416 }
    };

    [Theory]
    [MemberData(nameof(ExpectedErrors))]
    public async Task ExpectedErrorsKeepMessage(Exception exception, int status)
    {
        Assert.Equal((status, "Message"), await HandleAsync(exception));
        Assert.DoesNotContain(LogLevel.Error, GetLogLevels());
    }

    [Fact]
    public async Task UnexpectedErrorsAreHiddenAndLogged()
    {
        Assert.Equal((500, "Internal server error"), await HandleAsync(new InvalidOperationException("Secret")));
        Assert.Contains(LogLevel.Error, GetLogLevels());
    }

    private async Task<(int, string?)> HandleAsync(Exception exception)
    {
        var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        await new GlobalExceptionMiddleware(_ => throw exception, _logger).InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, body.RootElement.GetProperty("message").GetString());
    }

    private IEnumerable<LogLevel> GetLogLevels()
    {
        return _logger.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ILogger.Log))
            .Select(c => (LogLevel)c.GetArguments()[0]!);
    }
}
