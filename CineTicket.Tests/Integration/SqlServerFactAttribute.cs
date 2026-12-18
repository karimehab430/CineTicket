namespace CineTicket.Tests.Integration;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CINETICKET_TEST_CONNECTION")))
        {
            Skip = "Set CINETICKET_TEST_CONNECTION to a SQL Server connection string to run this integration test.";
        }
    }
}
