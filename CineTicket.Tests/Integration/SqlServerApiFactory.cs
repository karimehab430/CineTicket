using System.Security.Cryptography;
using CineTicket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CineTicket.Tests.Integration;

public sealed class SqlServerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string? _baseConnectionString = Environment.GetEnvironmentVariable("CINETICKET_TEST_CONNECTION");
    private string? _testConnectionString;

    public string TestConnectionString => _testConnectionString
        ?? throw new InvalidOperationException("SQL Server integration tests are not configured.");

    public CineTicketDbContext CreateDbContextForTests()
    {
        var options = new DbContextOptionsBuilder<CineTicketDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;
        return new CineTicketDbContext(options);
    }

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(_baseConnectionString))
        {
            return;
        }

        var connection = new SqlConnectionStringBuilder(_baseConnectionString)
        {
            InitialCatalog = $"CineTicketTest_{Guid.NewGuid():N}"
        };
        _testConnectionString = connection.ConnectionString;

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();

        // Program.cs reads these before the host is built, so in-memory overrides are too late.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", TestConnectionString);
        Environment.SetEnvironmentVariable("Authentication__Jwt__Issuer", "CineTicket.Tests");
        Environment.SetEnvironmentVariable("Authentication__Jwt__Audience", "CineTicket.Tests.Client");
        Environment.SetEnvironmentVariable("Authentication__Jwt__SigningKey",
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
        using var client = CreateClient();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(_baseConnectionString))
        {
            return;
        }

        builder.UseEnvironment("Testing");
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (!string.IsNullOrWhiteSpace(_testConnectionString))
        {
            await using var dbContext = CreateDbContext();
            await dbContext.Database.EnsureDeletedAsync();
        }
    }

    private CineTicketDbContext CreateDbContext() => CreateDbContextForTests();
}
