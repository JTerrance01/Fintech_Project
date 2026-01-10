using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FreelancerFreedom.Infrastructure.Data;

public class ApplicationDbContextSeed
{
    public static async Task SeedDevelopmentDataAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        // Only seed if the database is empty
        if (await context.Users.AnyAsync())
        {
            logger.LogInformation("Database already contains data. Skipping seed.");
            return;
        }

        logger.LogInformation("Seeding development data...");

        // Create demo user
        var demoUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = "demo@freelancerfreedom.dev",
            Email = "demo@freelancerfreedom.dev",
            EmailConfirmed = true,
            FirstName = "Demo",
            LastName = "User",
            BusinessName = "Demo Freelancer LLC",
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(demoUser, "Demo123!");
        if (!result.Succeeded)
        {
            logger.LogError("Failed to create demo user: {Errors}",
                string.Join(", ", result.Errors.Select(e => e.Description)));
            return;
        }

        var tenantId = demoUser.Id;

        // Set tenant ID for seeding (bypass global filter)
        context.SetTenantForQuery(tenantId);

        // Create sample clients
        var clients = new List<Client>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Acme Corporation",
                Email = "billing@acme.example.com",
                Phone = "555-0100",
                Address = "123 Business Ave, Suite 100, San Francisco, CA 94105",
                Company = "Acme Corporation",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "TechStart Inc",
                Email = "accounts@techstart.example.com",
                Phone = "555-0200",
                Address = "456 Innovation Blvd, Austin, TX 78701",
                Company = "TechStart Inc",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Global Media Group",
                Email = "finance@globalmedia.example.com",
                Phone = "555-0300",
                Address = "789 Media Way, New York, NY 10001",
                Company = "Global Media Group",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Clients.AddRange(clients);
        await context.SaveChangesAsync();

        // Create sample invoices
        var invoices = new List<Invoice>
        {
            // Paid invoice for Acme
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[0].Id,
                InvoiceNumber = "INV-2024-001",
                Status = InvoiceStatus.Paid,
                IssueDate = DateTime.UtcNow.AddDays(-45),
                DueDate = DateTime.UtcNow.AddDays(-15),
                PaidDate = DateTime.UtcNow.AddDays(-10),
                TaxRate = 0,
                Notes = "Website redesign project - Phase 1",
                CreatedAt = DateTime.UtcNow.AddDays(-45)
            },
            // Sent invoice for TechStart (due soon)
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[1].Id,
                InvoiceNumber = "INV-2024-002",
                Status = InvoiceStatus.Sent,
                IssueDate = DateTime.UtcNow.AddDays(-15),
                DueDate = DateTime.UtcNow.AddDays(15),
                TaxRate = 0,
                Notes = "Mobile app development - Sprint 1",
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            // Overdue invoice for Global Media (Status=Sent, but past DueDate)
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[2].Id,
                InvoiceNumber = "INV-2024-003",
                Status = InvoiceStatus.Sent,
                IssueDate = DateTime.UtcNow.AddDays(-60),
                DueDate = DateTime.UtcNow.AddDays(-30),
                TaxRate = 0,
                Notes = "Brand identity package",
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            },
            // Draft invoice for Acme
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[0].Id,
                InvoiceNumber = "INV-2024-004",
                Status = InvoiceStatus.Draft,
                IssueDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(30),
                TaxRate = 0,
                Notes = "Website redesign project - Phase 2",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Invoices.AddRange(invoices);

        // Create line items for invoices (using Rate property)
        var lineItems = new List<InvoiceLineItem>
        {
            // Line items for INV-2024-001
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[0].Id,
                Description = "UX/UI Design",
                Quantity = 40,
                Rate = 75.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-45)
            },
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[0].Id,
                Description = "Frontend Development",
                Quantity = 25,
                Rate = 80.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-45)
            },
            // Line items for INV-2024-002
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[1].Id,
                Description = "React Native Development",
                Quantity = 35,
                Rate = 100.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            // Line items for INV-2024-003
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[2].Id,
                Description = "Logo Design",
                Quantity = 1,
                Rate = 2000.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            },
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[2].Id,
                Description = "Brand Guidelines Document",
                Quantity = 1,
                Rate = 3000.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            },
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[2].Id,
                Description = "Social Media Kit",
                Quantity = 1,
                Rate = 3000.00m,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            },
            // Line items for INV-2024-004
            new()
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoices[3].Id,
                Description = "Backend API Development",
                Quantity = 25,
                Rate = 100.00m,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.InvoiceLineItems.AddRange(lineItems);

        // Create sample time entries (using StartTime/EndTime)
        var timeEntries = new List<TimeEntry>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[0].Id,
                Description = "Database schema design",
                StartTime = DateTime.UtcNow.AddDays(-2).AddHours(9),
                EndTime = DateTime.UtcNow.AddDays(-2).AddHours(12).AddMinutes(30),
                HourlyRate = 100.00m,
                IsBilled = false,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[0].Id,
                Description = "API endpoint implementation",
                StartTime = DateTime.UtcNow.AddDays(-1).AddHours(10),
                EndTime = DateTime.UtcNow.AddDays(-1).AddHours(16),
                HourlyRate = 100.00m,
                IsBilled = false,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ClientId = clients[1].Id,
                Description = "Bug fixes and code review",
                StartTime = DateTime.UtcNow.AddHours(9),
                EndTime = DateTime.UtcNow.AddHours(11).AddMinutes(30),
                HourlyRate = 100.00m,
                IsBilled = false,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.TimeEntries.AddRange(timeEntries);

        // Create sample recurring profile
        var recurringProfile = new RecurringProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ClientId = clients[1].Id,
            Name = "Monthly Retainer - TechStart",
            Description = "Monthly retainer for ongoing support and maintenance",
            Amount = 2000.00m,
            Interval = RecurringInterval.Monthly,
            Status = RecurringProfileStatus.Active,
            StartDate = DateTime.UtcNow.AddDays(-30),
            NextRunDate = DateTime.UtcNow.AddDays(15),
            CreatedAt = DateTime.UtcNow.AddDays(-30)
        };

        context.RecurringProfiles.Add(recurringProfile);

        // Create sample payment for the paid invoice
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoices[0].Id,
            GrossAmount = 5000.00m,
            StripeFee = 150.00m,
            StripePaymentIntentId = "pi_demo_1234567890",
            PaidAt = invoices[0].PaidDate!.Value,
            CreatedAt = invoices[0].PaidDate!.Value
        };

        context.Payments.Add(payment);

        await context.SaveChangesAsync();

        logger.LogInformation("Development data seeded successfully.");
        logger.LogInformation("Demo user created: demo@freelancerfreedom.dev / Demo123!");
    }
}
