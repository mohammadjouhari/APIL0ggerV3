using IDoc.BuildingBlocks.Hosting;
using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Admin;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Persistence;
using IDoc.Identity.Security;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IDoc.Identity;


public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {

        services.AddModuleDbContext<IdentityDbContext>(configuration, "Identity", IdentityDbContext.Schema);
        services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>("identity-db");

        services.AddScoped<IReferenceDataService, ReferenceDataService>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IPasswordVerifier, PasswordVerifier>();
        services.AddScoped<IIdentityAuthService, IdentityAuthService>();

        services.AddControllers().AddApplicationPart(typeof(IdentityModule).Assembly);

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app) =>
        app.MapModule("identity", mapAdmin: RoleAdminEndpoints.Map);

    public static async Task MigrateIdentityDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await database.Database.MigrateAsync(cancellationToken);
    }
}