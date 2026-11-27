using bugtracker.Data;
using bugtracker.Entities;
using bugtracker.Enums;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class EmailTokenService : IEmailTokenService
{
    private readonly AppDbContext _context;

    public EmailTokenService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> IssueAsync(
        int userId,
        EmailTokenPurpose purpose,
        TimeSpan lifetime,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var previous = await _context.EmailTokens
            .Where(token => token.UserId == userId && token.Purpose == purpose && token.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var item in previous)
        {
            item.UsedAt = now;
        }

        var rawToken = SecureToken.Generate();

        _context.EmailTokens.Add(new EmailToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = SecureToken.Hash(rawToken),
            ExpiresAt = now.Add(lifetime)
        });

        await _context.SaveChangesAsync(cancellationToken);

        return rawToken;
    }

    public async Task<EmailToken?> FindValidAsync(
        string rawToken,
        EmailTokenPurpose purpose,
        CancellationToken cancellationToken)
    {
        var hash = SecureToken.Hash(rawToken);
        var now = DateTime.UtcNow;

        return await _context.EmailTokens
            .Include(token => token.User)
            .FirstOrDefaultAsync(
                token => token.TokenHash == hash
                    && token.Purpose == purpose
                    && token.UsedAt == null
                    && token.ExpiresAt > now,
                cancellationToken);
    }
}