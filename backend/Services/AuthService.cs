using bugtracker.Data;
using bugtracker.Dtos;
using bugtracker.Entities;
using bugtracker.Enums;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace bugtracker.Services;

public sealed class AuthService : IAuthService
{
    private static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromMinutes(30);

    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IEmailTokenService _emailTokenService;
    private readonly IAccountMailer _accountMailer;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService,
        IEmailTokenService emailTokenService,
        IAccountMailer accountMailer,
        ILogger<AuthService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _emailTokenService = emailTokenService;
        _accountMailer = accountMailer;
        _logger = logger;
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        var emailTaken = await _context.Users
            .AnyAsync(existing => existing.Email == email, cancellationToken);

        if (emailTaken)
        {
            return new AuthResult(AuthOutcome.EmailTaken);
        }

        var user = new User
        {
            Name = NormalizeName(request.Name),
            Email = email,
            Role = request.Role!.Value,
            EmailConfirmed = false,
            ApprovalStatus = ApprovalStatus.Pending
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return new AuthResult(AuthOutcome.EmailTaken);
        }

        await SendConfirmationAsync(user, cancellationToken);

        var response = new AuthResponse(
            user.Id,
            user.Name,
            user.Email,
            user.Role,
            null,
            null);

        return new AuthResult(AuthOutcome.Success, response);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        var user = await _context.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);

        if (user is null)
        {
            return new AuthResult(AuthOutcome.InvalidCredentials);
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (verification == PasswordVerificationResult.Failed)
        {
            return new AuthResult(AuthOutcome.InvalidCredentials);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _context.SaveChangesAsync(cancellationToken);
        }

        if (!user.EmailConfirmed)
        {
            return new AuthResult(AuthOutcome.EmailNotConfirmed);
        }

        if (user.ApprovalStatus == ApprovalStatus.Pending)
        {
            return new AuthResult(AuthOutcome.ApprovalPending);
        }

        if (user.ApprovalStatus != ApprovalStatus.Approved)
        {
            return new AuthResult(AuthOutcome.ApprovalRejected);
        }

        return new AuthResult(AuthOutcome.Success, BuildResponse(user));
    }

    public async Task<bool> ConfirmEmailAsync(string token, CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var emailToken = await _emailTokenService
            .UseAsync(token, EmailTokenPurpose.ConfirmEmail, cancellationToken);

        if (emailToken is null)
        {
            return false;
        }

        emailToken.User.EmailConfirmed = true;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task ResendConfirmationAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = NormalizeEmail(email);

        var user = await _context.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == normalized, cancellationToken);

        if (user is null || user.EmailConfirmed)
        {
            return;
        }

        await SendConfirmationAsync(user, cancellationToken);
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = NormalizeEmail(email);

        var user = await _context.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == normalized, cancellationToken);

        if (user is null)
        {
            return;
        }

        try
        {
            var token = await _emailTokenService.IssueAsync(
                user.Id,
                EmailTokenPurpose.ResetPassword,
                PasswordResetLifetime,
                cancellationToken);

            await _accountMailer.SendPasswordResetAsync(user, token, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Не удалось отправить письмо сброса пароля пользователю {UserId}.", user.Id);
        }
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var emailToken = await _emailTokenService
            .UseAsync(token, EmailTokenPurpose.ResetPassword, cancellationToken);

        if (emailToken is null)
        {
            return false;
        }

        var user = emailToken.User;

        user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
        user.EmailConfirmed = true;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ChangePasswordAsync(
        int userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return false;
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);

        if (verification == PasswordVerificationResult.Failed)
        {
            return false;
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task SendConfirmationAsync(User user, CancellationToken cancellationToken)
    {
        try
        {
            var token = await _emailTokenService.IssueAsync(
                user.Id,
                EmailTokenPurpose.ConfirmEmail,
                ConfirmationLifetime,
                cancellationToken);

            await _accountMailer.SendConfirmationAsync(user, token, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Не удалось отправить письмо подтверждения пользователю {UserId}.", user.Id);
        }
    }

    private AuthResponse BuildResponse(User user)
    {
        if (!user.EmailConfirmed || user.ApprovalStatus != ApprovalStatus.Approved)
        {
            return new AuthResponse(user.Id, user.Name, user.Email, user.Role, null, null);
        }

        var token = _tokenService.CreateToken(user);

        return new AuthResponse(
            user.Id,
            user.Name,
            user.Email,
            user.Role,
            token.Token,
            token.ExpiresAt);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static string NormalizeName(string name)
    {
        return Regex.Replace(name.Trim(), @"\s+", " ");
    }
}