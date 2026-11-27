using bugtracker.Data;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class AvatarService : IAvatarService
{
    private const string Folder = "avatars";
    private const long MaxSizeBytes = 2 * 1024 * 1024;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    private readonly AppDbContext _context;
    private readonly IFileStorage _storage;

    public AvatarService(AppDbContext context, IFileStorage storage)
    {
        _context = context;
        _storage = storage;
    }

    public async Task<AvatarResult> SetAsync(
        int userId,
        Stream content,
        long length,
        CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return new AvatarResult(AvatarOutcome.UserNotFound);
        }

        if (length <= 0 || length > MaxSizeBytes)
        {
            return new AvatarResult(AvatarOutcome.InvalidFile, Error: "Размер файла должен быть от 1 байта до 2 МБ.");
        }

        var extension = await DetectExtensionAsync(content, cancellationToken);

        if (extension is null)
        {
            return new AvatarResult(AvatarOutcome.InvalidFile, Error: "Допустимы только изображения PNG и JPEG.");
        }

        content.Seek(0, SeekOrigin.Begin);

        var newKey = await _storage.SaveAsync(Folder, content, extension, cancellationToken);
        var oldKey = user.AvatarKey;

        user.AvatarKey = newKey;
        await _context.SaveChangesAsync(cancellationToken);

        if (oldKey is not null)
        {
            _storage.Delete(Folder, oldKey);
        }

        return new AvatarResult(AvatarOutcome.Success, UserMapper.BuildAvatarUrl(user.Id, newKey));
    }

    public async Task<AvatarFile?> GetAsync(int userId, CancellationToken cancellationToken)
    {
        var key = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.AvatarKey)
            .FirstOrDefaultAsync(cancellationToken);

        if (key is null)
        {
            return null;
        }

        var stream = _storage.Open(Folder, key);

        if (stream is null)
        {
            return null;
        }

        var contentType = key.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? "image/png"
            : "image/jpeg";

        return new AvatarFile(stream, contentType);
    }

    public async Task<bool> RemoveAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return false;
        }

        var oldKey = user.AvatarKey;

        if (oldKey is null)
        {
            return true;
        }

        user.AvatarKey = null;
        await _context.SaveChangesAsync(cancellationToken);
        _storage.Delete(Folder, oldKey);

        return true;
    }

    private static async Task<string?> DetectExtensionAsync(Stream content, CancellationToken cancellationToken)
    {
        var header = new byte[PngSignature.Length];
        var read = await content.ReadAtLeastAsync(header, header.Length, false, cancellationToken);
        var bytes = new ReadOnlySpan<byte>(header, 0, read);

        if (bytes.StartsWith(PngSignature))
        {
            return ".png";
        }

        if (bytes.StartsWith(JpegSignature))
        {
            return ".jpg";
        }

        return null;
    }
}