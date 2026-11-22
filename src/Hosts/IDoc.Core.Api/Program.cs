using IDoc.BuildingBlocks.Hosting;
using IDoc.Identity;
using IDoc.Payments;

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
}

app.Run();
