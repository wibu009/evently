using Evently.Common.Application.Exceptions;
using Evently.Common.Infrastructure.Data;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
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
    public async Task OtherErrors_AreLeftToTheNextHandler()
    {
        (bool handled, _, string body) = await HandleAsync(new InvalidOperationException("Other"));

        handled.Should().BeFalse();
        body.Should().BeEmpty();
    }
}
