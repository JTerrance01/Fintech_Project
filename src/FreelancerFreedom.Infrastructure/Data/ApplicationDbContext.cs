using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    private readonly ICurrentTenantService _currentTenantService;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<RecurringProfile> RecurringProfiles => Set<RecurringProfile>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply Global Query Filters for tenant isolation (CRITICAL)
        var tenantId = _currentTenantService.TenantId;

        modelBuilder.Entity<Client>()
            .HasQueryFilter(x => tenantId == null || x.TenantId == tenantId);

        modelBuilder.Entity<Invoice>()
            .HasQueryFilter(x => tenantId == null || x.TenantId == tenantId);

        modelBuilder.Entity<TimeEntry>()
            .HasQueryFilter(x => tenantId == null || x.TenantId == tenantId);

        modelBuilder.Entity<RecurringProfile>()
            .HasQueryFilter(x => tenantId == null || x.TenantId == tenantId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        // Auto-set TenantId on new tenant entities
        var tenantId = _currentTenantService.TenantId;
        if (tenantId.HasValue)
        {
            foreach (var entry in ChangeTracker.Entries<TenantEntity>())
            {
                if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
                {
                    entry.Entity.TenantId = tenantId.Value;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
