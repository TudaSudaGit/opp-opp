using bugtracker.Entities;
using bugtracker.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration config,
        CancellationToken cancellationToken = default)
    {
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        User DemoUser(Role role)
        {
            var section = config.GetSection($"Seed:DemoUsers:{role}");
            var email = section["Email"]?.Trim().ToLowerInvariant();
            var password = section["Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                throw new InvalidOperationException(
                    $"Для демороли {role} задайте Email и Password (от 8 символов) в {section.Path}.");
            }

            return CreateUser(section["Name"]?.Trim() ?? role.ToString(), email, role, passwordHasher, password);
        }

        var tester = DemoUser(Role.Tester);
        var developer = DemoUser(Role.Developer);
        var teamLead = DemoUser(Role.TeamLead);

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

    public static async Task EnsureSystemAdminAsync(
    AppDbContext context,
    IPasswordHasher<User> passwordHasher,
    string? name,
    string? email,
    string? password,
    CancellationToken cancellationToken = default)
    {
        var adminExists = await context.Users.AnyAsync(
            user => user.Role == Role.SystemAdmin
                && user.ApprovalStatus == ApprovalStatus.Approved
                && user.EmailConfirmed,
            cancellationToken);

        if (adminExists)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || password.Length < 8)
        {
            throw new InvalidOperationException(
                "Для первого запуска задайте Seed:AdminEmail и Seed:AdminPassword " +
                "с паролем длиной не менее 8 символов.");
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await context.Users.AnyAsync(user => user.Email == normalizedEmail, cancellationToken))
        {
            throw new InvalidOperationException(
                "Email первого системного администратора уже занят. " +
                "Укажите отдельный административный адрес.");
        }

        var admin = CreateUser(
            string.IsNullOrWhiteSpace(name) ? "Системный администратор" : name.Trim(),
            normalizedEmail,
            Role.SystemAdmin,
            passwordHasher,
            password);

        context.Users.Add(admin);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static User CreateUser(
        string name,
        string email,
        Role role,
        IPasswordHasher<User> passwordHasher,
        string password)
    {
        var user = new User
        {
            Name = name,
            Email = email,
            Role = role,
            EmailConfirmed = true,
            ApprovalStatus = ApprovalStatus.Approved
        };

        user.PasswordHash = passwordHasher.HashPassword(user, password);

        return user;
    }
}