using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using CineTicket.Application.Auth.Dtos;
using CineTicket.Application.Auth.Interfaces;
using CineTicket.Application.Common.Exceptions;
using CineTicket.Infrastructure.Identity;
using CineTicket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CineTicket.Infrastructure.Services;

public sealed class AuthenticationService(
    CineTicketDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IAccessTokenGenerator tokenGenerator) : IAuthenticationService
{
    private const string CustomerRole = "Customer";

    public async Task<AuthenticationResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRegistration(request);
        var user = new ApplicationUser
        {
            Email = request.Email.Trim(),
            UserName = request.Email.Trim()
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        IdentityResult createResult;
        try
        {
            createResult = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException exception) when (IsDuplicateIdentityEmail(exception))
        {
            throw new ResourceConflictException("An account with this email address already exists.");
        }

        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ResourceConflictException("An account with this email address already exists.");
            }

            throw new RequestValidationException(string.Join(" ", createResult.Errors.Select(error => error.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(user, CustomerRole);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("The default customer role could not be assigned.");
        }

        await transaction.CommitAsync(cancellationToken);
        return CreateAuthenticationResponse(user, await userManager.GetRolesAsync(user));
    }

    public async Task<AuthenticationResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new RequestValidationException("Email and password are required.");
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new AuthenticationFailureException();
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            throw new AuthenticationFailureException();
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new AuthenticationFailureException();
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return CreateAuthenticationResponse(user, await userManager.GetRolesAsync(user));
    }

    public async Task<AuthenticatedUserDto> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            throw new ResourceNotFoundException("User", userId);
        }

        var roles = await userManager.GetRolesAsync(user);
        return new AuthenticatedUserDto(user.Id, user.Email ?? string.Empty, roles.ToArray());
    }

    private AuthenticationResponse CreateAuthenticationResponse(ApplicationUser user, IList<string> roles)
    {
        var token = tokenGenerator.Issue(user.Id, user.Email ?? string.Empty, roles.ToArray());
        return new AuthenticationResponse(user.Id, user.Email ?? string.Empty, token.Value, token.ExpiresAtUtc);
    }

    private static void ValidateRegistration(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Email) ||
            !new EmailAddressAttribute().IsValid(request.Email.Trim()))
        {
            throw new RequestValidationException("A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new RequestValidationException("Password is required.");
        }
    }

    private static bool IsDuplicateIdentityEmail(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                sqlException.Errors.Cast<SqlError>().Any(error => error.Number is 2601 or 2627) &&
                (sqlException.Message.Contains("EmailIndex", StringComparison.OrdinalIgnoreCase) ||
                 sqlException.Message.Contains("UserNameIndex", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }
}
