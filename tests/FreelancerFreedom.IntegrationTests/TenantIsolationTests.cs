using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FreelancerFreedom.IntegrationTests;

/// <summary>
/// Integration tests proving tenant isolation via EF Core Global Query Filters.
/// STORY-103 Acceptance Criteria: "Integration Test proves that User A cannot fetch User B's invoices."
/// </summary>
public class TenantIsolationTests : IDisposable
{
    private readonly ApplicationDbContext _contextTenantA;
    private readonly ApplicationDbContext _contextTenantB;
    private readonly ApplicationDbContext _contextNoTenant;
    private readonly Guid _tenantAId = Guid.NewGuid();
    private readonly Guid _tenantBId = Guid.NewGuid();

    public TenantIsolationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        // Create context for Tenant A
        var tenantAService = new Mock<ICurrentTenantService>();
        tenantAService.Setup(x => x.TenantId).Returns(_tenantAId);
        _contextTenantA = new ApplicationDbContext(options, tenantAService.Object);

        // Create context for Tenant B
        var tenantBService = new Mock<ICurrentTenantService>();
        tenantBService.Setup(x => x.TenantId).Returns(_tenantBId);
        _contextTenantB = new ApplicationDbContext(options, tenantBService.Object);

        // Create context with no tenant (simulating unauthenticated request)
        var noTenantService = new Mock<ICurrentTenantService>();
        noTenantService.Setup(x => x.TenantId).Returns((Guid?)null);
        _contextNoTenant = new ApplicationDbContext(options, noTenantService.Object);

        // Seed test data
        SeedTestData();
    }

    private void SeedTestData()
    {
        // Create clients for Tenant A
        var clientA1 = new Client
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantAId,
            Name = "Tenant A - Client 1",
            Email = "clienta1@example.com",
            CreatedAt = DateTime.UtcNow
        };
        var clientA2 = new Client
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantAId,
            Name = "Tenant A - Client 2",
            Email = "clienta2@example.com",
            CreatedAt = DateTime.UtcNow
        };

        // Create clients for Tenant B
        var clientB1 = new Client
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantBId,
            Name = "Tenant B - Client 1",
            Email = "clientb1@example.com",
            CreatedAt = DateTime.UtcNow
        };

        // Create invoices for Tenant A
        var invoiceA1 = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantAId,
            ClientId = clientA1.Id,
            InvoiceNumber = "INV-A-001",
            Status = Core.Enums.InvoiceStatus.Draft,
            IssueDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            TaxRate = 0,
            CreatedAt = DateTime.UtcNow
        };
        var invoiceA2 = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantAId,
            ClientId = clientA2.Id,
            InvoiceNumber = "INV-A-002",
            Status = Core.Enums.InvoiceStatus.Sent,
            IssueDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            TaxRate = 0,
            CreatedAt = DateTime.UtcNow
        };

        // Create invoices for Tenant B
        var invoiceB1 = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantBId,
            ClientId = clientB1.Id,
            InvoiceNumber = "INV-B-001",
            Status = Core.Enums.InvoiceStatus.Paid,
            IssueDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            TaxRate = 0,
            CreatedAt = DateTime.UtcNow
        };

        // Use IgnoreQueryFilters to seed data (bypass tenant filter for seeding)
        _contextTenantA.Clients.Add(clientA1);
        _contextTenantA.Clients.Add(clientA2);
        _contextTenantA.Clients.Add(clientB1);
        _contextTenantA.Invoices.Add(invoiceA1);
        _contextTenantA.Invoices.Add(invoiceA2);
        _contextTenantA.Invoices.Add(invoiceB1);
        _contextTenantA.SaveChanges();
    }

    [Fact]
    public async Task TenantA_CanOnlySeeOwnInvoices()
    {
        // Act
        var invoices = await _contextTenantA.Invoices.ToListAsync();

        // Assert
        Assert.Equal(2, invoices.Count);
        Assert.All(invoices, i => Assert.Equal(_tenantAId, i.TenantId));
        Assert.Contains(invoices, i => i.InvoiceNumber == "INV-A-001");
        Assert.Contains(invoices, i => i.InvoiceNumber == "INV-A-002");
        Assert.DoesNotContain(invoices, i => i.InvoiceNumber == "INV-B-001");
    }

    [Fact]
    public async Task TenantB_CanOnlySeeOwnInvoices()
    {
        // Act
        var invoices = await _contextTenantB.Invoices.ToListAsync();

        // Assert
        Assert.Single(invoices);
        Assert.All(invoices, i => Assert.Equal(_tenantBId, i.TenantId));
        Assert.Contains(invoices, i => i.InvoiceNumber == "INV-B-001");
        Assert.DoesNotContain(invoices, i => i.InvoiceNumber == "INV-A-001");
    }

    [Fact]
    public async Task TenantA_CannotSeeTenantBInvoices()
    {
        // Act - Try to find Tenant B's invoice from Tenant A's context
        var tenantBInvoice = await _contextTenantA.Invoices
            .FirstOrDefaultAsync(i => i.InvoiceNumber == "INV-B-001");

        // Assert
        Assert.Null(tenantBInvoice);
    }

    [Fact]
    public async Task TenantA_CanOnlySeeOwnClients()
    {
        // Act
        var clients = await _contextTenantA.Clients.ToListAsync();

        // Assert
        Assert.Equal(2, clients.Count);
        Assert.All(clients, c => Assert.Equal(_tenantAId, c.TenantId));
        Assert.DoesNotContain(clients, c => c.Name == "Tenant B - Client 1");
    }

    [Fact]
    public async Task TenantB_CanOnlySeeOwnClients()
    {
        // Act
        var clients = await _contextTenantB.Clients.ToListAsync();

        // Assert
        Assert.Single(clients);
        Assert.All(clients, c => Assert.Equal(_tenantBId, c.TenantId));
        Assert.Contains(clients, c => c.Name == "Tenant B - Client 1");
    }

    [Fact]
    public async Task NoTenant_CannotSeeAnyInvoices()
    {
        // Act - With no tenant ID, the filter should return NO results
        var invoices = await _contextNoTenant.Invoices.ToListAsync();

        // Assert - Critical: unauthenticated context should see ZERO records
        Assert.Empty(invoices);
    }

    [Fact]
    public async Task NoTenant_CannotSeeAnyClients()
    {
        // Act
        var clients = await _contextNoTenant.Clients.ToListAsync();

        // Assert
        Assert.Empty(clients);
    }

    [Fact]
    public async Task IgnoreQueryFilters_AllowsAccessToAllData()
    {
        // Act - Explicitly bypass filters (for admin operations)
        var allInvoices = await _contextTenantA.Invoices
            .IgnoreQueryFilters()
            .ToListAsync();

        // Assert
        Assert.Equal(3, allInvoices.Count);
        Assert.Contains(allInvoices, i => i.TenantId == _tenantAId);
        Assert.Contains(allInvoices, i => i.TenantId == _tenantBId);
    }

    [Fact]
    public async Task FindById_RespectsGlobalFilter()
    {
        // Arrange - Get the ID of Tenant B's invoice
        var tenantBInvoiceId = await _contextTenantB.Invoices
            .Select(i => i.Id)
            .FirstAsync();

        // Act - Try to find it using Tenant A's context
        var invoice = await _contextTenantA.Invoices
            .FirstOrDefaultAsync(i => i.Id == tenantBInvoiceId);

        // Assert - Should not be able to find it
        Assert.Null(invoice);
    }

    public void Dispose()
    {
        _contextTenantA.Database.EnsureDeleted();
        _contextTenantA.Dispose();
        _contextTenantB.Dispose();
        _contextNoTenant.Dispose();
    }
}
