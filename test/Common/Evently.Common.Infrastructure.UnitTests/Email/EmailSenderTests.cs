using System.Net;
using System.Net.Sockets;
using Evently.Common.Application.Email;
using Evently.Common.Infrastructure.Email;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.UnitTests.Email;

/// <summary>Emails carry addresses, names and links. None of that may reach the logs, whichever sender is configured.</summary>
public sealed class EmailSenderTests
{
    private static readonly EmailMessage Message = new("lena@fans.test", "Lena sent you a ticket", "Open https://fans.test/claim/abc");

    [Fact]
    public async Task SendAsync_ShouldNotLogTheMessage_WhenNoSmtpServerIsConfigured()
    {
        // Arrange
        var logger = new RecordingLogger<LoggingEmailSender>();

        // Act
        await new LoggingEmailSender(logger).SendAsync(Message);

        // Assert
        ShouldNotRevealTheMessage(logger.Entries);
    }

    [Fact]
    public async Task SendAsync_ShouldNotLogTheMessage_WhenSentBySmtp()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var server = new LoopbackSmtpServer(timeout.Token);
        var logger = new RecordingLogger<SmtpEmailSender>();
        var options = new SmtpOptions { Host = "127.0.0.1", Port = server.Port };

        // Act
        await new SmtpEmailSender(Options.Create(options), logger).SendAsync(Message, timeout.Token);

        // Assert
        (await server.Received).Should().Contain(Message.To, "the email itself still has to arrive");
        ShouldNotRevealTheMessage(logger.Entries);
    }

    private static void ShouldNotRevealTheMessage(IReadOnlyCollection<string> entries)
    {
        entries.Should().ContainSingle();
        entries.Single().Should().NotContainAny(Message.To, Message.Subject, Message.TextBody);
    }

    /// <summary>Accepts one email on a free loopback port.</summary>
    private sealed class LoopbackSmtpServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, port: 0);

        public LoopbackSmtpServer(CancellationToken cancellationToken)
        {
            _listener.Start();
            Received = ReceiveOneEmailAsync(_listener, cancellationToken);
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public Task<string> Received { get; }

        public void Dispose() => _listener.Dispose();

        private static async Task<string> ReceiveOneEmailAsync(TcpListener listener, CancellationToken cancellationToken)
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
            await using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream);
            await using var writer = new StreamWriter(stream) { NewLine = "\r\n", AutoFlush = true };

            List<string> lines = [];
            bool readingData = false;
            await writer.WriteLineAsync("220 test".AsMemory(), cancellationToken);

            while (await reader.ReadLineAsync(cancellationToken) is { } line && line != "QUIT")
            {
                lines.Add(line);

                if (readingData && line != ".")
                {
                    continue;
                }

                readingData = line == "DATA";
                await writer.WriteLineAsync((readingData ? "354 go on" : "250 ok").AsMemory(), cancellationToken);

                if (line == ".")
                {
                    break;
                }
            }

            return string.Join('\n', lines);
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        private readonly List<string> _entries = [];

        public IReadOnlyCollection<string> Entries => _entries;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            _entries.Add(formatter(state, exception));
    }
}
