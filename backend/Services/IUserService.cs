using bugtracker.Dtos;

namespace bugtracker.Services;

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken cancellationToken);

    Task<List<NotificationDto>?> GetNotificationsAsync(int userId, CancellationToken cancellationToken);
}