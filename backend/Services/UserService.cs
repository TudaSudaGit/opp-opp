using bugtracker.Data;
using bugtracker.Dtos;
using bugtracker.Enums;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class UserService : IUserService
{
    private readonly AppDbContext _context;

    public UserService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Where(user =>
                user.EmailConfirmed
                && user.ApprovalStatus == ApprovalStatus.Approved
                && user.Role != Role.SystemAdmin)
            .OrderBy(user => user.Id)
            .Select(user => new { user.Id, user.Name, user.Role, user.AvatarKey })
            .ToListAsync(cancellationToken);

        return users
            .Select(user => new UserDto(
                user.Id,
                user.Name,
                user.Role,
                UserMapper.BuildAvatarUrl(user.Id, user.AvatarKey)))
            .ToList();
    }

    public async Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.Name,
                candidate.Email,
                candidate.Role,
                candidate.AvatarKey
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        return new ProfileDto(
            user.Id,
            user.Name,
            user.Email,
            user.Role,
            UserMapper.BuildAvatarUrl(user.Id, user.AvatarKey));
    }

    public async Task<List<NotificationDto>?> GetNotificationsAsync(int userId, CancellationToken cancellationToken)
    {
        var userExists = await _context.Users.AnyAsync(user => user.Id == userId, cancellationToken);

        if (!userExists)
        {
            return null;
        }

        return await _context.Notifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Text,
                notification.CreatedAt,
                notification.TicketId))
            .ToListAsync(cancellationToken);
    }
}