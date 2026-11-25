using IDoc.BuildingBlocks.Hosting;
using IDoc.Identity;
using IDoc.Payments;
using Microsoft.AspNetCore.Identity;
using IDoc.Identity.Seeder;
using IDoc.Identity.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddIDocDefaults();
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddPaymentsModule(builder.Configuration);

var app = builder.Build();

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

app.Run();
