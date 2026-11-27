using bugtracker.Dtos;
using bugtracker.Entities;

namespace bugtracker.Services;

internal static class TicketMapper
{
    public static UserDto ToUserDto(User user) =>
        new(user.Id, user.Name, user.Role, UserMapper.BuildAvatarUrl(user.Id, user.AvatarKey));

    public static TicketListItemDto ToListItem(Ticket ticket) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.Status,
            ticket.Priority,
            ticket.SoftwareId,
            ToUserDto(ticket.Author),
            ticket.Assignee is null ? null : ToUserDto(ticket.Assignee),
            ticket.Deadline);

    public static TicketDetailsDto ToDetails(Ticket ticket) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.StepsToReproduce,
            ticket.Status,
            ticket.Priority,
            ticket.Deadline,
            ticket.CommitOrMergeRequestUrl,
            new SoftwareDto(
                ticket.Software.Id,
                ticket.Software.Name,
                ticket.Software.Description,
                ticket.Software.CurrentVersion,
                ticket.Software.RepositoryUrl),
            ToUserDto(ticket.Author),
            ticket.Assignee is null ? null : ToUserDto(ticket.Assignee),
            ticket.Release?.Version,
            ticket.Comments
                .OrderBy(comment => comment.CreatedAt)
                .Select(comment => new CommentDto(
                    comment.Id,
                    comment.Text,
                    comment.CreatedAt,
                    ToUserDto(comment.Author)))
                .ToList(),
            ticket.Attachments
                .OrderBy(attachment => attachment.Id)
                .Select(attachment => new AttachmentDto(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.SizeBytes))
                .ToList());
}