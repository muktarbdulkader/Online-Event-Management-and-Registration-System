using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Attendance> Attendance => Set<Attendance>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles", t =>
                t.HasCheckConstraint(
                    "CK_Roles_RoleName",
                    "[RoleName] IN ('Administrator','Organizer','Participant')"));

            entity.HasKey(r => r.RoleId);
            entity.Property(r => r.RoleId).UseIdentityColumn();
            entity.Property(r => r.RoleName)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();
            entity.HasIndex(r => r.RoleName).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", t =>
                t.HasCheckConstraint(
                    "CK_Users_AccountStatus",
                    "[AccountStatus] IN ('Active','Suspended')"));

            entity.HasKey(u => u.UserId);
            entity.Property(u => u.UserId).UseIdentityColumn();
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(u => u.Phone).HasMaxLength(20);
            entity.Property(u => u.AccountStatus)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValueSql("'Active'")
                .IsRequired();
            entity.Property(u => u.CreatedAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");

            entity.HasKey(c => c.CategoryId);
            entity.Property(c => c.CategoryId).UseIdentityColumn();
            entity.Property(c => c.CategoryName).HasMaxLength(80).IsRequired();
            entity.HasIndex(c => c.CategoryName).IsUnique();
            entity.Property(c => c.Description).HasMaxLength(250);
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("Events", t =>
            {
                t.HasCheckConstraint(
                    "CK_Events_Status",
                    "[Status] IN ('Pending','Approved','Rejected','Published','Cancelled')");
                t.HasCheckConstraint(
                    "CK_Events_Capacity",
                    "[Capacity] > 0");
                t.HasCheckConstraint(
                    "CK_Events_RegistrationDeadline",
                    "[RegistrationDeadline] < [StartDateTime]");
                t.HasCheckConstraint(
                    "CK_Events_EndDateTime",
                    "[EndDateTime] IS NULL OR [EndDateTime] > [StartDateTime]");
                t.HasCheckConstraint(
                    "CK_Events_RejectionReason",
                    "[Status] <> 'Rejected' OR [RejectionReason] IS NOT NULL");
            });

            entity.HasKey(e => e.EventId);
            entity.Property(e => e.EventId).UseIdentityColumn();
            entity.Property(e => e.Title).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(200).IsRequired();
            entity.Property(e => e.StartDateTime).HasColumnType("DATETIME2").IsRequired();
            entity.Property(e => e.EndDateTime).HasColumnType("DATETIME2");
            entity.Property(e => e.Capacity).IsRequired();
            entity.Property(e => e.RegistrationDeadline).HasColumnType("DATETIME2").IsRequired();
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValueSql("'Pending'")
                .IsRequired();
            entity.Property(e => e.RejectionReason).HasMaxLength(300);
            entity.Property(e => e.ReviewedAt).HasColumnType("DATETIME2");
            entity.Property(e => e.PublishedAt).HasColumnType("DATETIME2");
            entity.Property(e => e.CancelledAt).HasColumnType("DATETIME2");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.HasOne(e => e.Organizer)
                .WithMany(u => u.OrganizedEvents)
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Reviewer)
                .WithMany(u => u.ReviewedEvents)
                .HasForeignKey(e => e.ReviewedBy)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Events)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Registration>(entity =>
        {
            entity.ToTable("Registrations", t =>
                t.HasCheckConstraint(
                    "CK_Registrations_Status",
                    "[Status] IN ('Confirmed','Cancelled')"));

            entity.HasKey(r => r.RegistrationId);
            entity.Property(r => r.RegistrationId).UseIdentityColumn();
            entity.Property(r => r.RegistrationCode).HasMaxLength(30).IsRequired();
            entity.HasIndex(r => r.RegistrationCode).IsUnique();
            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValueSql("'Confirmed'")
                .IsRequired();
            entity.Property(r => r.RegisteredAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();
            entity.Property(r => r.CancelledAt).HasColumnType("DATETIME2");

            entity.HasIndex(r => new { r.EventId, r.ParticipantId })
                .IsUnique()
                .HasFilter("[Status] = 'Confirmed'")
                .HasDatabaseName("IX_Registrations_EventId_ParticipantId_Confirmed");

            entity.HasOne(r => r.Event)
                .WithMany(e => e.Registrations)
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Participant)
                .WithMany(u => u.Registrations)
                .HasForeignKey(r => r.ParticipantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.ToTable("Attendance");

            entity.HasKey(a => a.AttendanceId);
            entity.Property(a => a.AttendanceId).UseIdentityColumn();
            entity.Property(a => a.CheckedInAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.HasIndex(a => a.RegistrationId).IsUnique();

            entity.HasOne(a => a.Registration)
                .WithOne(r => r.Attendance)
                .HasForeignKey<Attendance>(a => a.RegistrationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications", t =>
                t.HasCheckConstraint(
                    "CK_Notifications_Type",
                    "[Type] IN ('RegistrationConfirmed','EventApproved','EventRejected','EventUpdated','EventCancelled')"));

            entity.HasKey(n => n.NotificationId);
            entity.Property(n => n.NotificationId).UseIdentityColumn();
            entity.Property(n => n.Type)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();
            entity.Property(n => n.Message).HasMaxLength(300).IsRequired();
            entity.Property(n => n.IsRead)
                .HasDefaultValue(false)
                .IsRequired();
            entity.Property(n => n.CreatedAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.ToTable("ActivityLogs");

            entity.HasKey(l => l.LogId);
            entity.Property(l => l.LogId).UseIdentityColumn();
            entity.Property(l => l.Action).HasMaxLength(100).IsRequired();
            entity.Property(l => l.Details).HasMaxLength(300);
            entity.Property(l => l.CreatedAt)
                .HasColumnType("DATETIME2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.HasOne(l => l.User)
                .WithMany(u => u.ActivityLogs)
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
