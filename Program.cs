using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.Auth;
using HealthNexus.Endpoints;
using HealthNexus.ApplicationLayer.MedicalRecords.Abstractions;
using HealthNexus.Data;
using HealthNexus.Infrastructure.DependencyInjection;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Seeds;
using HealthNexus.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using HealthNexus.ExceptionHandling;
using HealthNexus;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AntiforgeryStateProvider, HttpContextAntiforgeryStateProvider>();
builder.Services.AddExceptionHandler<HealthNexusExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        HttpLoggingFields.RequestMethod |
        HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode |
        HttpLoggingFields.Duration;
});
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".HealthNexus.Auth";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy =
            builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.Redirect("/login?error=forbidden");
            return Task.CompletedTask;
        };
    });
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = ".HealthNexus.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy =
        builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUserContext, BlazorCurrentUserContext>();
builder.Services.AddScoped<PatientDataAuthorization>();

// Register Services
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.MedicalRecords.Abstractions.IMedicalRecordService,
    HealthNexus.ApplicationLayer.MedicalRecords.Services.MedicalRecordService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Treatments.Abstractions.ITreatmentService,
    HealthNexus.ApplicationLayer.Treatments.Services.TreatmentService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Billing.Abstractions.IBillService,
    HealthNexus.ApplicationLayer.Billing.Services.BillService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Rooms.Abstractions.IRoomService,
    HealthNexus.ApplicationLayer.Rooms.Services.RoomService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Equipment.Abstractions.IEquipmentService,
    HealthNexus.ApplicationLayer.Equipment.Services.EquipmentService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Appointments.Abstractions.IAppointmentService,
    HealthNexus.ApplicationLayer.Appointments.Services.AppointmentService>();
builder.Services.AddScoped<
    HealthNexus.ApplicationLayer.Reports.Abstractions.IReportService,
    HealthNexus.ApplicationLayer.Reports.Services.ReportService>();

// Demo service
builder.Services.AddSingleton<WeatherForecastService>();

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var migrationScope = app.Services.CreateAsyncScope();
    var migrationContext = migrationScope.ServiceProvider.GetRequiredService<HealthNexusDbContext>();
    await migrationContext.Database.MigrateAsync();
}

// Seed database on startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<HealthNexusDbContext>();
    var passwordHashService = scope.ServiceProvider.GetRequiredService<HealthNexus.ApplicationLayer.Auth.Abstractions.IPasswordHashService>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<DataSeeder>>();
    await DataSeeder.SeedAsync(
        context,
        passwordHashService,
        logger,
        app.Environment.IsDevelopment());
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseHttpLogging();
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    await next();
    stopwatch.Stop();

    if (stopwatch.ElapsedMilliseconds >= 1000)
    {
        app.Logger.LogWarning(
            new EventId(8201, "SlowRequest"),
            "Request exceeded the slow-request threshold. StatusCode={StatusCode} DurationMs={DurationMs}",
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }
});
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] =
        "camera=(), microphone=(), geolocation=(), payment=()";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapAuthenticationEndpoints();
app.MapBlazorHub().RequireAuthorization();
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
}).AllowAnonymous();
app.MapFallbackToPage("/_Host");

app.Run();
