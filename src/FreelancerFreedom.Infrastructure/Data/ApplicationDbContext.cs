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
    private Guid? _tenantId;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    /// <summary>
    /// Gets the current tenant ID. Uses cached value if set, otherwise gets from service.
    /// This property is used by Global Query Filters to enforce tenant isolation.
    /// </summary>
    public Guid? TenantId => _tenantId ?? _currentTenantService.TenantId;

    /// <summary>
    /// Allows bypassing tenant filter for admin/migration operations.
    /// Use with extreme caution - only for legitimate cross-tenant operations.
    /// </summary>
    public void SetTenantForQuery(Guid? tenantId)
    {
        _tenantId = tenantId;
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<RecurringProfile> RecurringProfiles => Set<RecurringProfile>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply Global Query Filters for tenant isolation (CRITICAL SECURITY)
        // Filters reference TenantId property which evaluates at query time, not model creation time.
        // When TenantId is null (no authenticated user), queries will return NO tenant data.
        // Use IgnoreQueryFilters() explicitly when cross-tenant access is legitimately needed.
        modelBuilder.Entity<Client>()
            .HasQueryFilter(x => TenantId != null && x.TenantId == TenantId);

        modelBuilder.Entity<Invoice>()
            .HasQueryFilter(x => TenantId != null && x.TenantId == TenantId);

        modelBuilder.Entity<TimeEntry>()
            .HasQueryFilter(x => TenantId != null && x.TenantId == TenantId);

        modelBuilder.Entity<RecurringProfile>()
            .HasQueryFilter(x => TenantId != null && x.TenantId == TenantId);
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
