using bugtracker.Data;
using bugtracker.Dtos;
using bugtracker.Entities;
using bugtracker.Enums;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class AttachmentService : IAttachmentService
{
    private const string Folder = "attachments";
    private const long MaxFileSizeBytes = 15 * 1024 * 1024;
    private const int MaxFilesPerTicket = 10;
    private const int MaxFileNameLength = 200;

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".pdf"] = "application/pdf",
        [".txt"] = "text/plain",
        [".log"] = "text/plain"
    };

    private readonly AppDbContext _db;
    private readonly IFileStorage _storage;

    public AttachmentService(AppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<AttachmentResult> UploadAsync(
        int ticketId,
        int actorId,
        string originalFileName,
        Stream content,
        long length,
        CancellationToken cancellationToken)
    {
        var ticket = await _db.Tickets
            .AsNoTracking()
            .Where(item => item.Id == ticketId)
            .Select(item => new { item.AuthorId, item.AssigneeId })
            .FirstOrDefaultAsync(cancellationToken);

        if (ticket is null)
        {
            return new AttachmentResult(AttachmentOutcome.NotFound);
        }

        var actorRole = await _db.Users
            .AsNoTracking()
            .Where(user => user.Id == actorId)
            .Select(user => (Role?)user.Role)
            .FirstOrDefaultAsync(cancellationToken);

        var allowed = actorId == ticket.AuthorId
            || actorId == ticket.AssigneeId
            || actorRole == Role.TeamLead;

        if (!allowed)
        {
            return new AttachmentResult(
                AttachmentOutcome.Forbidden,
                Error: "Файлы может добавлять автор тикета, ответственный или тимлид.");
        }

        var fileName = SanitizeFileName(originalFileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!ContentTypes.TryGetValue(extension, out var contentType))
        {
            return Invalid("Недопустимый формат файла. Разрешены: PNG, JPG, JPEG, PDF, TXT, LOG.");
        }

        if (length <= 0)
        {
            return Invalid("Файл пустой.");
        }

        if (length > MaxFileSizeBytes)
        {
            return Invalid("Размер файла превышает 15 МБ.");
        }

        var header = new byte[8192];
        var read = 0;

        while (read < header.Length)
        {
            var chunk = await content.ReadAsync(header.AsMemory(read), cancellationToken);

            if (chunk == 0)
            {
                break;
            }

            read += chunk;
        }

        if (!HasValidSignature(header, read, extension))
        {
            return Invalid("Содержимое файла не соответствует его расширению.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM "Tickets" WHERE "Id" = {ticketId} FOR UPDATE""",
            cancellationToken);

        var count = await _db.Attachments.CountAsync(
            item => item.TicketId == ticketId,
            cancellationToken);

        if (count >= MaxFilesPerTicket)
        {
            return Invalid($"К тикету можно прикрепить не более {MaxFilesPerTicket} файлов.");
        }

        content.Seek(0, SeekOrigin.Begin);

        var key = await _storage.SaveAsync(Folder, content, extension, cancellationToken);

        var attachment = new Attachment
        {
            TicketId = ticketId,
            FileName = fileName,
            StorageKey = key,
            ContentType = contentType,
            SizeBytes = length
        };

        try
        {
            _db.Attachments.Add(attachment);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            _storage.Delete(Folder, key);
            throw;
        }

        await transaction.CommitAsync(cancellationToken);

        return new AttachmentResult(
            AttachmentOutcome.Success,
            new AttachmentDto(
                attachment.Id,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes));
    }

    public async Task<AttachmentDownload?> OpenAsync(int attachmentId, CancellationToken cancellationToken)
    {
        var attachment = await _db.Attachments
            .AsNoTracking()
            .Where(item => item.Id == attachmentId)
            .Select(item => new { item.FileName, item.StorageKey, item.ContentType })
            .FirstOrDefaultAsync(cancellationToken);

        if (attachment is null)
        {
            return null;
        }

        var stream = _storage.Open(Folder, attachment.StorageKey);

        return stream is null
            ? null
            : new AttachmentDownload(stream, attachment.ContentType, attachment.FileName);
    }

    private static AttachmentResult Invalid(string message) =>
        new(AttachmentOutcome.Invalid, Error: message);

    private static string SanitizeFileName(string? raw)
    {
        var name = Path.GetFileName((raw ?? string.Empty).Replace('\\', '/'));
        name = new string(name.Where(symbol => !char.IsControl(symbol)).ToArray()).Trim();

        if (name.Length > MaxFileNameLength)
        {
            var extension = Path.GetExtension(name);
            var stemLength = Math.Max(0, MaxFileNameLength - extension.Length);
            name = string.Concat(name.AsSpan(0, stemLength), extension);
        }

        return name;
    }

    private static bool HasValidSignature(byte[] buffer, int length, string extension)
    {
        var header = buffer.AsSpan(0, length);

        return extension switch
        {
            ".png" => header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".pdf" => header.StartsWith("%PDF-"u8),
            ".txt" or ".log" => !header.Contains((byte)0),
            _ => false
        };
    }
}