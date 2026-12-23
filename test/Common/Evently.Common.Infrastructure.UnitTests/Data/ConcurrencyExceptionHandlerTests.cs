using Evently.Common.Application.Exceptions;
using Evently.Common.Infrastructure.Data;
using FluentAssertions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Evently.Common.Infrastructure.UnitTests.Data;

public sealed class ConcurrencyExceptionHandlerTests
{
    private static async Task<(bool Handled, int Status, string Body)> HandleAsync(Exception exception)
    {
        using var body = new MemoryStream();
        var context = new DefaultHttpContext { Response = { Body = body } };

        bool handled = await new ConcurrencyExceptionHandler(NullLogger<ConcurrencyExceptionHandler>.Instance)
            .TryHandleAsync(context, exception, CancellationToken.None);

        return (handled, context.Response.StatusCode, System.Text.Encoding.UTF8.GetString(body.ToArray()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ALostRace_IsAConflict_WithoutInternals(bool wrappedByThePipeline)
    {
        var lost = new DbUpdateConcurrencyException("UPDATE events.events SET secret");

        (bool handled, int status, string body) = await HandleAsync(
            wrappedByThePipeline ? new EventlyException("ChangeCurrencyCommand", innerException: lost) : lost);

        handled.Should().BeTrue();
        status.Should().Be(StatusCodes.Status409Conflict);
        body.Should().Contain("General.ChangedMeanwhile").And.NotContain("events.events");
    }

    [Fact]
    public async Task TheLog_NamesTheEndpoint_NotWhatTheCallerSent()
    {
        const string path = "/events/1\nwarn: forged entry";
        var logger = new RecordingLogger();
        var context = new DefaultHttpContext { Request = { Path = path } };
        context.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature
        {
            Error = new DbUpdateConcurrencyException(),
            Path = path,
            Endpoint = new Endpoint(null, null, "HTTP: PUT events/{id}")
        });

        await new ConcurrencyExceptionHandler(logger).TryHandleAsync(context, new DbUpdateConcurrencyException(), CancellationToken.None);

        logger.Messages.Should().ContainSingle().Which.Should().Contain("PUT events/{id}").And.NotContain("forged");
    }

    private sealed class RecordingLogger : ILogger<ConcurrencyExceptionHandler>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }

    [Fact]
    public async Task OtherErrors_AreLeftToTheNextHandler()
    {
        (bool handled, _, string body) = await HandleAsync(new InvalidOperationException("Other"));

        handled.Should().BeFalse();
        body.Should().BeEmpty();
    }
}
