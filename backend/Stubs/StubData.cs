using bugtracker.Dtos;
using bugtracker.Enums;

namespace bugtracker.Stubs;

public static class StubData
{
    private static readonly DateTime FixedDeadline = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly UserDto Tester = new(1, "Анна Тестова", Role.Tester);
    public static readonly UserDto Developer = new(2, "Иван Разработов", Role.Developer);
    public static readonly UserDto TeamLead = new(3, "Мария Главная", Role.TeamLead);

    public static readonly IReadOnlyList<UserDto> Users = [Tester, Developer, TeamLead];

    public static readonly SoftwareDto Website = new(
        1, "Сайт университета", "Публичный сайт", "1.4.0", "https://git.example.com/website");

    public static readonly SoftwareDto MobileApp = new(
        2, "Мобильное приложение", "Приложение для студентов", "0.9.2", "https://git.example.com/mobile");

    public static readonly IReadOnlyList<SoftwareDto> Software = [Website, MobileApp];

    public static readonly IReadOnlyList<TicketDetailsDto> Tickets =
    [
        CreateTicket(1, "Не открывается страница входа", TicketStatus.Unassigned, Priority.High, Website, null),

        CreateTicket(2, "Ошибка при загрузке файла", TicketStatus.Assigned, Priority.Medium, Website,
            Developer, FixedDeadline),

        CreateTicket(3, "Неверный расчёт суммы", TicketStatus.InProgress, Priority.Critical, MobileApp,
            Developer, FixedDeadline) with
        {
            Comments = [new CommentDto(1, "Срок обоснован: баг блокирует оплату.", FixedDeadline.AddDays(-10), TeamLead)],
            Attachments = [new AttachmentDto(1, "screenshot.png", "image/png", 204800)]
        },

        CreateTicket(4, "Кнопка не нажимается", TicketStatus.Review, Priority.Low, Website,
            Developer, FixedDeadline, "https://git.example.com/website/commit/abc123"),

        CreateTicket(5, "Неверный формат даты", TicketStatus.AwaitingMerge, Priority.Medium, MobileApp,
            Developer, FixedDeadline, "https://git.example.com/mobile/commit/def456"),

        CreateTicket(6, "Опечатка в заголовке", TicketStatus.Closed, Priority.Low, Website,
            Developer, FixedDeadline, "https://git.example.com/website/commit/fff789", "1.3.0")
    ];

    public static IReadOnlyList<NotificationDto> GetNotifications(int userId)
    {
        if (userId == TeamLead.Id)
        {
            return [new NotificationDto(1, "Создан новый тикет «Не открывается страница входа»", FixedDeadline.AddDays(-3), 1)];
        }

        if (userId == Developer.Id)
        {
            return [new NotificationDto(2, "Вам назначен тикет «Ошибка при загрузке файла»", FixedDeadline.AddDays(-2), 2)];
        }

        return [];
    }

    private static TicketDetailsDto CreateTicket(
        int id,
        string title,
        TicketStatus status,
        Priority priority,
        SoftwareDto software,
        UserDto? assignee,
        DateTime? deadline = null,
        string? commitUrl = null,
        string? fixedInRelease = null) =>
        new(
            id,
            title,
            $"Описание тикета «{title}»",
            "1. Открыть страницу\n2. Нажать кнопку\n3. Увидеть ошибку",
            status,
            priority,
            deadline,
            commitUrl,
            software,
            Tester,
            assignee,
            fixedInRelease,
            [],
            []);
}