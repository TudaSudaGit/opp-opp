using bugtracker.Dtos;

namespace bugtracker.Services;

public enum AttachmentOutcome
{
    Success,
    NotFound,
    Forbidden,
    Invalid
}

public sealed record AttachmentResult(
    AttachmentOutcome Outcome,
    AttachmentDto? Attachment = null,
    string? Error = null);

public sealed record AttachmentDownload(Stream Content, string ContentType, string FileName);

public interface IAttachmentService
{
    Task<AttachmentResult> UploadAsync(
        int ticketId,
        int actorId,
        string originalFileName,
        Stream content,
        long length,
        CancellationToken cancellationToken);

    Task<AttachmentDownload?> OpenAsync(int attachmentId, CancellationToken cancellationToken);
}