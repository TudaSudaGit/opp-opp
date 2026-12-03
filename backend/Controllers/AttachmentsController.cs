using bugtracker.Dtos;
using bugtracker.Security;
using bugtracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace bugtracker.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.ProjectMembers)]
[Route("api")]
public sealed class AttachmentsController : ControllerBase
{
    private readonly IAttachmentService _attachments;

    public AttachmentsController(IAttachmentService attachments)
    {
        _attachments = attachments;
    }

    [HttpPost("tickets/{ticketId:int}/attachments")]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [EndpointSummary("Прикрепить файл к тикету")]
    [EndpointDescription("Форматы: PNG, JPG/JPEG, PDF, TXT, LOG. Размер до 15 МБ. Не более 10 файлов на тикет. Поле формы называется file. Доступно автору тикета, ответственному и тимлиду.")]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttachmentDto>> Upload(
        int ticketId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var result = await _attachments.UploadAsync(
            ticketId,
            User.GetUserId(),
            file.FileName,
            stream,
            file.Length,
            cancellationToken);

        switch (result.Outcome)
        {
            case AttachmentOutcome.NotFound:
                return NotFound();
            case AttachmentOutcome.Forbidden:
                return Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Доступ запрещён",
                    detail: result.Error);
            case AttachmentOutcome.Invalid:
                ModelState.AddModelError("file", result.Error ?? "Файл не подходит.");
                return ValidationProblem(ModelState);
            default:
                return CreatedAtAction(nameof(Download), new { id = result.Attachment!.Id }, result.Attachment);
        }
    }

    [HttpGet("attachments/{id:int}")]
    [EndpointSummary("Скачать вложение")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await _attachments.OpenAsync(id, cancellationToken);

        if (file is null)
        {
            return NotFound();
        }

        Response.Headers.XContentTypeOptions = "nosniff";

        return File(file.Content, file.ContentType, file.FileName);
    }
}