using FreelancerFreedom.Application.Common;
using FreelancerFreedom.Application.Common.Interfaces;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using FreelancerFreedom.Infrastructure.Email;
using FreelancerFreedom.Infrastructure.Identity;
using FreelancerFreedom.Infrastructure.Payments;
using FreelancerFreedom.Infrastructure.Pdf;
using FreelancerFreedom.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FreelancerFreedom.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        // Identity
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        // Services
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IPdfService, InvoicePdfService>();
        services.AddSingleton<IStripeService, StripeService>();

        // App settings
        services.Configure<AppSettings>(configuration.GetSection("App"));

        // Email service - use DevEmailService in development, EmailService in production
        services.Configure<EmailSettings>(configuration.GetSection("Email"));
        if (configuration.GetValue<bool>("Email:UseDevelopmentService"))
        {
            services.AddScoped<IEmailService, DevEmailService>();
        }
        else
        {
            services.AddScoped<IEmailService, EmailService>();
        }

        // Register MediatR handlers from this assembly
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }
}
