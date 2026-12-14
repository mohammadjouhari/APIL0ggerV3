using IDoc.BuildingBlocks.Hosting;
using IDoc.Core.Api.Controllers;
using IDoc.Identity;
using IDoc.Identity.Persistence;
using IDoc.Identity.Seeder;
using IDoc.Identity.Services;
using IDoc.Payments;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {

        Name = "Authorization",
        Description = "Enter your JWT access token",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
    builder.AddIDocDefaults();
    builder.Services.AddIdentityModule(builder.Configuration);
    builder.Services.AddPaymentsModule(builder.Configuration);
    builder.Services
    .AddControllers()
    .AddApplicationPart(typeof(AdminUsersController).Assembly);

builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IFamilyLinkService, FamilyLinkService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ISecurityEventQueryService, SecurityEventQueryService>();


builder.Services.AddScoped<IPlatformAdminService, PlatformAdminService>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseIDocDefaults("core");
app.MapIdentityModule();
app.MapPaymentsModule();

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateIdentityDatabaseAsync();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IDoc.Identity.Security.IPasswordHasher>();
    await LocalPlatformAdminSeeder.SeedAsync(db, hasher);

}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
