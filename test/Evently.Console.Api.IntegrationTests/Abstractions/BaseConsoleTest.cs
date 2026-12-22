using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Evently.Console.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Console.Api.IntegrationTests.Abstractions;

#pragma warning disable CA1515, CA1711
[CollectionDefinition(nameof(ConsoleApiCollection))]
public sealed class ConsoleApiCollection : ICollectionFixture<ConsoleApiFactory>;

[Collection(nameof(ConsoleApiCollection))]
public abstract class BaseConsoleTest(ConsoleApiFactory factory) : IDisposable
#pragma warning restore CA1515, CA1711
{
    protected const string Reason = "Support case 4711, caller verified";

    private readonly List<IDisposable> _disposables = [];

    protected ConsoleApiFactory Factory { get; } = factory;

    /// <summary>A client signed in as a member of staff nobody has seen before, unless <paramref name="spec"/> says otherwise.</summary>
    internal HttpClient Staff(out Guid staffId, TokenSpec? spec = null)
    {
        TokenSpec token = spec ?? new TokenSpec(Guid.NewGuid());
        staffId = token.StaffId;
        HttpClient client = Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ConsoleApiFactory.Token(token));

        return client;
    }

    protected HttpClient Anonymous()
    {
        HttpClient client = Factory.CreateClient();
        _disposables.Add(client);

        return client;
    }

    protected static async Task<HttpResponseMessage> GetWithReasonAsync(HttpClient client, string path, string? reason = Reason)
    {
        ArgumentNullException.ThrowIfNull(client);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        if (reason is not null)
        {
            request.Headers.Add("X-Access-Reason", Uri.EscapeDataString(reason));
        }

        return await client.SendAsync(request);
    }

    protected static Task<HttpResponseMessage> PutAsync(HttpClient client, string path, string? reason = Reason)
    {
        ArgumentNullException.ThrowIfNull(client);

        return client.PutAsJsonAsync(new Uri(path, UriKind.Relative), new { reason });
    }

    protected static async Task<string?> TitleAsync(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.GetProperty("title").GetString();
    }

    protected async Task<T> QueryAsync<T>(FormattableString sql)
    {
        using IServiceScope scope = Factory.Services.CreateScope();

        return (await scope.ServiceProvider.GetRequiredService<ConsoleDbContext>().Database.SqlQuery<T>(sql).ToListAsync()).Single();
    }

    protected async Task<int> ExecuteAsync(FormattableString sql)
    {
        using IServiceScope scope = Factory.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ConsoleDbContext>().Database.ExecuteSqlAsync(sql);
    }

    protected async Task<Guid> CreateUserAsync(string email)
    {
        var id = Guid.NewGuid();
        await ExecuteAsync(
            $"INSERT INTO users.users (id, email, first_name, last_name, identity_id) VALUES ({id}, {email}, 'Linh', 'Tran', {id.ToString()})");

        return id;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposables.ForEach(d => d.Dispose());
        }
    }
}
