using System.Data;
using CineTicket.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CineTicket.Infrastructure.Persistence;

public static class LockNames
{
    public static string Screening(Guid id) => $"CineTicket:Screening:{id:N}";

    public static string Hall(Guid id) => $"CineTicket:ScreeningHall:{id:N}";
}

public static class ApplicationLockExtensions
{
    public static async Task AcquireAppLockAsync(this DbContext dbContext, string resource, CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = dbContext.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000; SELECT @result;";
        var resourceParameter = command.CreateParameter();
        resourceParameter.ParameterName = "@resource";
        resourceParameter.DbType = DbType.String;
        resourceParameter.Value = resource;
        command.Parameters.Add(resourceParameter);

        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (result < 0)
        {
            throw new ResourceConflictException("Could not acquire the database lock. Retry the request.");
        }
    }
}
