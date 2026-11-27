namespace bugtracker.Services;

public static class UserMapper
{
    public static string? BuildAvatarUrl(int userId, string? avatarKey)
    {
        return avatarKey is null ? null : $"/api/users/{userId}/avatar?v={avatarKey}";
    }
}