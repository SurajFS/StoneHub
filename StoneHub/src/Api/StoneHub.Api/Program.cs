using System.Text.Json.Serialization;
using Advertising.Infrastructure;
using Billing.Infrastructure;
using Catalog.Infrastructure;
using Identity.Infrastructure;
using Inquiries.Infrastructure;
using Locations.Infrastructure;
using Media.Infrastructure;
using MediatR;
using Messaging.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Moderation.Infrastructure;
using Notifications.Infrastructure;
using SharedKernel;
using StoneHub.Api;
using StoneHub.Api.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services
    .AddIdentityModule(builder.Configuration)
    .AddCatalogModule(builder.Configuration)
    .AddMediaModule(builder.Configuration)
    .AddInquiriesModule(builder.Configuration)
    .AddMessagingModule(builder.Configuration)
    .AddBillingModule(builder.Configuration)
    .AddAdvertisingModule(builder.Configuration)
    .AddNotificationsModule(builder.Configuration)
    .AddLocationsModule(builder.Configuration)
    .AddModerationModule(builder.Configuration);

builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
builder.Services.AddApiRateLimiting(builder.Configuration);

var app = builder.Build();

// First, so everything after (rate-limit partitions, HTTPS redirect, logs) sees the real client.
app.UseForwardedHeaders();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Unset, migrations run only in Development. Production sets Database__MigrateOnStartup=true, so it
// can migrate on deploy without running as Development.
if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
{
    using var migrationScope = app.Services.CreateScope();
    await migrationScope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<MediaDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<InquiryDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<MessagingDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<BillingDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<AdvertisingDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<LocationsDbContext>().Database.MigrateAsync();
    await migrationScope.ServiceProvider.GetRequiredService<ModerationDbContext>().Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();
