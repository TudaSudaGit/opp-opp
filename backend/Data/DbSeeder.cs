using bugtracker.Entities;
using bugtracker.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Data;

public static class DbSeeder
{
    private const string TestPassword = "Test12345";

    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken = default)
    {
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var tester = CreateUser("Anna Tester", "tester@example.com", Role.Tester, passwordHasher);
        var developer = CreateUser("Ivan Developer", "developer@example.com", Role.Developer, passwordHasher);
        var teamLead = CreateUser("Maria TeamLead", "teamlead@example.com", Role.TeamLead, passwordHasher);

        var website = new Software
        {
            Name = "Website",
            Description = "Корпоративный сайт",
            CurrentVersion = "1.4.0",
            RepositoryUrl = "https://git.example.com/team/website"
        };

        var mobileApp = new Software
        {
            Name = "MobileApp",
            Description = "Мобильное приложение",
            CurrentVersion = "2.0.1",
            RepositoryUrl = "https://git.example.com/team/mobile-app"
        };

        var ticket = new Ticket
        {
            Title = "Не открывается страница входа",
            Description = "После нажатия на кнопку ничего не происходит",
            StepsToReproduce = "1. Открыть сайт. 2. Нажать «Войти».",
            Status = TicketStatus.Unassigned,
            Priority = Priority.High,
            Software = website,
            Author = tester
        };

        var notification = new Notification
        {
            Text = "Создан новый тикет без исполнителя",
            CreatedAt = DateTime.UtcNow,
            User = teamLead,
            Ticket = ticket
        };

        context.Users.AddRange(tester, developer, teamLead);
        context.Software.AddRange(website, mobileApp);
        context.Tickets.Add(ticket);
        context.Notifications.Add(notification);

        await context.SaveChangesAsync(cancellationToken);
    }

    public static async Task EnsureTeamLeadAsync(
    AppDbContext context,
    IPasswordHasher<User> passwordHasher,
    string? name,
    string? email,
    string? password,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return;
        }

        if (await context.Users.AnyAsync(user => user.Role == Role.TeamLead, cancellationToken))
        {
            return;
        }

        var teamLead = CreateUser(
            string.IsNullOrWhiteSpace(name) ? "Главный Тимлид" : name.Trim(),
            email.Trim().ToLowerInvariant(),
            Role.TeamLead,
            passwordHasher,
            password);

        context.Users.Add(teamLead);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static User CreateUser(
        string name,
        string email,
        Role role,
        IPasswordHasher<User> passwordHasher,
        string password = TestPassword)
    {
        var user = new User
        {
            Name = name,
            Email = email,
            Role = role,
            EmailConfirmed = true
        };

        user.PasswordHash = passwordHasher.HashPassword(user, password);

        return user;
    }
}