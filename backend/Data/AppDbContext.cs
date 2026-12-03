using bugtracker.Entities;
using Microsoft.EntityFrameworkCore;
using bugtracker.Enums;

namespace bugtracker.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Software> Software => Set<Software>();

    public DbSet<Release> Releases => Set<Release>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<Attachment> Attachments => Set<Attachment>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<EmailToken> EmailTokens => Set<EmailToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(user => user.Name).HasMaxLength(100);
            entity.Property(user => user.ApprovalStatus)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(ApprovalStatus.Pending);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(user => user.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(user => user.Email).HasMaxLength(254);
            entity.Property(user => user.PasswordHash).HasMaxLength(500);
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.AvatarKey).HasMaxLength(100);
        });

        modelBuilder.Entity<Software>(entity =>
        {
            entity.Property(software => software.Name).HasMaxLength(200);
            entity.Property(software => software.Description).HasMaxLength(2000);
            entity.Property(software => software.CurrentVersion).HasMaxLength(50);
            entity.Property(software => software.RepositoryUrl).HasMaxLength(500);
        });

        modelBuilder.Entity<Release>(entity =>
        {
            entity.Property(release => release.Version).HasMaxLength(50);
            entity.HasIndex(release => new { release.SoftwareId, release.Version }).IsUnique();
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.Property(ticket => ticket.Title).HasMaxLength(200);
            entity.Property(ticket => ticket.Description).HasMaxLength(4000);
            entity.Property(ticket => ticket.StepsToReproduce).HasMaxLength(4000);
            entity.Property(ticket => ticket.CommitOrMergeRequestUrl).HasMaxLength(500);
            entity.Property(ticket => ticket.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property<uint>("Version").IsRowVersion();
            entity.Property(ticket => ticket.Priority).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(ticket => ticket.Status);

            entity.HasOne(ticket => ticket.Software)
                .WithMany(software => software.Tickets)
                .HasForeignKey(ticket => ticket.SoftwareId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ticket => ticket.Author)
                .WithMany()
                .HasForeignKey(ticket => ticket.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ticket => ticket.Assignee)
                .WithMany()
                .HasForeignKey(ticket => ticket.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ticket => ticket.Release)
                .WithMany(release => release.Tickets)
                .HasForeignKey(ticket => ticket.ReleaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.Property(comment => comment.Text).HasMaxLength(2000);

            entity.HasOne(comment => comment.Author)
                .WithMany()
                .HasForeignKey(comment => comment.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.Property(attachment => attachment.FileName).HasMaxLength(260);
            entity.Property(attachment => attachment.StorageKey).HasMaxLength(100);
            entity.Property(attachment => attachment.ContentType).HasMaxLength(100);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(notification => notification.Text).HasMaxLength(500);

            entity.HasOne(notification => notification.User)
                .WithMany()
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailToken>(entity =>
        {
            entity.Property(token => token.TokenHash).HasMaxLength(64);
            entity.Property(token => token.Purpose).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(token => token.TokenHash).IsUnique();

            entity.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}