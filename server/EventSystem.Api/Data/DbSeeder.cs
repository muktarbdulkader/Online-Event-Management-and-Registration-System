using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        await context.Database.MigrateAsync();

        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { RoleName = RoleName.Administrator },
                new Role { RoleName = RoleName.Organizer },
                new Role { RoleName = RoleName.Participant });
            await context.SaveChangesAsync();
        }

        var adminRole = await context.Roles.FirstAsync(r => r.RoleName == RoleName.Administrator);
        var organizerRole = await context.Roles.FirstAsync(r => r.RoleName == RoleName.Organizer);
        var participantRole = await context.Roles.FirstAsync(r => r.RoleName == RoleName.Participant);

        if (!await context.Users.AnyAsync())
        {
            var now = DateTime.UtcNow;
            context.Users.AddRange(
                new User
                {
                    FullName = "System Administrator",
                    Email = "admin@event.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Phone = "+251911000001",
                    RoleId = adminRole.RoleId,
                    AccountStatus = AccountStatus.Active,
                    CreatedAt = now
                },
                new User
                {
                    FullName = "Haramaya Event Organizer",
                    Email = "organizer@event.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Organizer@123"),
                    Phone = "+251911000002",
                    RoleId = organizerRole.RoleId,
                    AccountStatus = AccountStatus.Active,
                    CreatedAt = now
                },
                new User
                {
                    FullName = "Sample Participant",
                    Email = "participant@event.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Participant@123"),
                    Phone = "+251911000003",
                    RoleId = participantRole.RoleId,
                    AccountStatus = AccountStatus.Active,
                    CreatedAt = now
                });
            await context.SaveChangesAsync();
        }

        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { CategoryName = "Seminar", Description = "Academic and professional knowledge-sharing seminars." },
                new Category { CategoryName = "Workshop", Description = "Hands-on practical training sessions and labs." },
                new Category { CategoryName = "Conference", Description = "Multi-session research and industry conferences." },
                new Category { CategoryName = "Training", Description = "Structured skill-building and certification programs." },
                new Category { CategoryName = "Social", Description = "Community, cultural, and networking gatherings." });
            await context.SaveChangesAsync();
        }

        if (!await context.Events.AnyAsync())
        {
            var admin = await context.Users.FirstAsync(u => u.Email == "admin@event.com");
            var organizer = await context.Users.FirstAsync(u => u.Email == "organizer@event.com");
            var seminar = await context.Categories.FirstAsync(c => c.CategoryName == "Seminar");
            var workshop = await context.Categories.FirstAsync(c => c.CategoryName == "Workshop");
            var conference = await context.Categories.FirstAsync(c => c.CategoryName == "Conference");
            var training = await context.Categories.FirstAsync(c => c.CategoryName == "Training");
            var social = await context.Categories.FirstAsync(c => c.CategoryName == "Social");
            var now = DateTime.UtcNow;

            var events = new List<Event>
            {
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = conference.CategoryId,
                    Title = "Haramaya Tech & Innovation Summit 2027",
                    Description = "Annual university-wide summit showcasing student software projects, AI research, and keynote talks from industry leaders.",
                    Location = "Main Campus Auditorium",
                    StartDateTime = now.AddDays(30),
                    EndDateTime = now.AddDays(30).AddHours(6),
                    Capacity = 150,
                    RegistrationDeadline = now.AddDays(25),
                    Status = EventStatus.Published,
                    ReviewedBy = admin.UserId,
                    ReviewedAt = now.AddDays(-5),
                    PublishedAt = now.AddDays(-4),
                    CreatedAt = now.AddDays(-7)
                },
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = workshop.CategoryId,
                    Title = "ASP.NET Core Web API Hands-On Workshop",
                    Description = "Build secure REST APIs using ASP.NET Core, Entity Framework Core, SQL Server, and JWT authentication.",
                    Location = "CCI Lab 204",
                    StartDateTime = now.AddDays(20),
                    EndDateTime = now.AddDays(20).AddHours(4),
                    Capacity = 40,
                    RegistrationDeadline = now.AddDays(16),
                    Status = EventStatus.Published,
                    ReviewedBy = admin.UserId,
                    ReviewedAt = now.AddDays(-4),
                    PublishedAt = now.AddDays(-3),
                    CreatedAt = now.AddDays(-6)
                },
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = seminar.CategoryId,
                    Title = "Event-Driven Architecture Seminar",
                    Description = "Explore modern event-driven programming patterns, message brokers, and asynchronous system design.",
                    Location = "Engineering Hall B",
                    StartDateTime = now.AddDays(45),
                    EndDateTime = now.AddDays(45).AddHours(2),
                    Capacity = 80,
                    RegistrationDeadline = now.AddDays(40),
                    Status = EventStatus.Pending,
                    CreatedAt = now.AddDays(-2)
                },
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = training.CategoryId,
                    Title = "Cloud Deployment & DevOps Bootcamp",
                    Description = "Practical training covering CI/CD pipelines, Docker fundamentals, and cloud hosting best practices.",
                    Location = "Innovation Center Room 101",
                    StartDateTime = now.AddDays(35),
                    EndDateTime = now.AddDays(35).AddHours(5),
                    Capacity = 50,
                    RegistrationDeadline = now.AddDays(30),
                    Status = EventStatus.Approved,
                    ReviewedBy = admin.UserId,
                    ReviewedAt = now.AddDays(-1),
                    CreatedAt = now.AddDays(-5)
                },
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = social.CategoryId,
                    Title = "Unscheduled Weekend Mixer",
                    Description = "An informal gathering submitted with incomplete schedule coordination.",
                    Location = "Student Lounge",
                    StartDateTime = now.AddDays(28),
                    EndDateTime = now.AddDays(28).AddHours(3),
                    Capacity = 60,
                    RegistrationDeadline = now.AddDays(24),
                    Status = EventStatus.Rejected,
                    RejectionReason = "Venue conflicts with scheduled midterm examinations. Please propose a new date.",
                    ReviewedBy = admin.UserId,
                    ReviewedAt = now.AddDays(-2),
                    CreatedAt = now.AddDays(-6)
                },
                new Event
                {
                    OrganizerId = organizer.UserId,
                    CategoryId = seminar.CategoryId,
                    Title = "Database Optimization Clinic",
                    Description = "Deep dive into indexing strategies, execution plans, and transaction isolation levels in SQL Server.",
                    Location = "CCI Room 110",
                    StartDateTime = now.AddDays(15),
                    EndDateTime = now.AddDays(15).AddHours(3),
                    Capacity = 60,
                    RegistrationDeadline = now.AddDays(12),
                    Status = EventStatus.Cancelled,
                    ReviewedBy = admin.UserId,
                    ReviewedAt = now.AddDays(-8),
                    PublishedAt = now.AddDays(-7),
                    CancelledAt = now.AddDays(-1),
                    CreatedAt = now.AddDays(-10)
                }
            };

            context.Events.AddRange(events);
            await context.SaveChangesAsync();

            var participant = await context.Users.FirstAsync(u => u.Email == "participant@event.com");
            var publishedEvents = events.Where(e => e.Status == EventStatus.Published).ToList();
            var cancelledEvent = events.First(e => e.Status == EventStatus.Cancelled);

            var year = now.Year;
            var reg1 = new Registration
            {
                RegistrationCode = $"EVT-{year}-{publishedEvents[0].EventId:D4}-SEED1",
                EventId = publishedEvents[0].EventId,
                ParticipantId = participant.UserId,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddDays(-2)
            };
            var reg2 = new Registration
            {
                RegistrationCode = $"EVT-{year}-{publishedEvents[1].EventId:D4}-SEED2",
                EventId = publishedEvents[1].EventId,
                ParticipantId = participant.UserId,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddDays(-1)
            };
            var reg3 = new Registration
            {
                RegistrationCode = $"EVT-{year}-{cancelledEvent.EventId:D4}-SEED3",
                EventId = cancelledEvent.EventId,
                ParticipantId = participant.UserId,
                Status = RegistrationStatus.Cancelled,
                RegisteredAt = now.AddDays(-5),
                CancelledAt = now.AddDays(-1)
            };

            context.Registrations.AddRange(reg1, reg2, reg3);
            await context.SaveChangesAsync();

            context.Attendance.Add(new Attendance
            {
                RegistrationId = reg1.RegistrationId,
                CheckedInAt = now.AddHours(-2)
            });

            context.Notifications.AddRange(
                new Notification
                {
                    UserId = participant.UserId,
                    Type = NotificationType.RegistrationConfirmed,
                    Message = $"Your registration for '{publishedEvents[0].Title}' is confirmed. Code: {reg1.RegistrationCode}",
                    IsRead = false,
                    CreatedAt = now.AddDays(-2)
                },
                new Notification
                {
                    UserId = organizer.UserId,
                    Type = NotificationType.EventApproved,
                    Message = "Your event 'Cloud Deployment & DevOps Bootcamp' has been approved and is ready to publish.",
                    IsRead = false,
                    CreatedAt = now.AddDays(-1)
                },
                new Notification
                {
                    UserId = organizer.UserId,
                    Type = NotificationType.EventRejected,
                    Message = "Your event 'Unscheduled Weekend Mixer' was rejected. Reason: Venue conflicts with scheduled midterm examinations. Please propose a new date.",
                    IsRead = false,
                    CreatedAt = now.AddDays(-2)
                },
                new Notification
                {
                    UserId = participant.UserId,
                    Type = NotificationType.EventCancelled,
                    Message = $"The event '{cancelledEvent.Title}' has been cancelled.",
                    IsRead = false,
                    CreatedAt = now.AddDays(-1)
                });

            context.ActivityLogs.Add(new ActivityLog
            {
                UserId = admin.UserId,
                Action = "Database seeded",
                Details = "Initial development seed data created.",
                CreatedAt = now
            });

            await context.SaveChangesAsync();
        }
    }
}
