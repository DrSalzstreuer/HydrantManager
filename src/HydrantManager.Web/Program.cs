using HydrantManager.Application;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Infrastructure;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using HydrantManager.Web.Components;
using HydrantManager.Web.Hubs;
using HydrantManager.Web.Infrastructure.Authorization;
using HydrantManager.Web.Infrastructure.Services;
using HydrantManager.Web.Infrastructure.Vite;
using HydrantManager.Web.Services.Collaboration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var authBuilder = builder.Services.AddAuthentication();
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
    });
}

var microsoftClientId = builder.Configuration["Authentication:Microsoft:ClientId"];
var microsoftClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"];
if (!string.IsNullOrWhiteSpace(microsoftClientId) && !string.IsNullOrWhiteSpace(microsoftClientSecret))
{
    authBuilder.AddMicrosoftAccount(options =>
    {
        options.ClientId = microsoftClientId;
        options.ClientSecret = microsoftClientSecret;
    });
}

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<IViteAssetService, ViteAssetService>();
builder.Services.AddSingleton<ICollaborationPresenceService, CollaborationPresenceService>();
builder.Services.AddScoped<IConcurrencyNotificationService, SignalRConcurrencyNotificationService>();

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddTelerikBlazor();
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var identityDbContext = scope.ServiceProvider.GetRequiredService<IdentityAppDbContext>();
    if ((await identityDbContext.Database.GetPendingMigrationsAsync()).Any())
    {
        await identityDbContext.Database.MigrateAsync();
    }

    var hydrantDbContext = scope.ServiceProvider.GetRequiredService<HydrantDbContext>();
    if ((await hydrantDbContext.Database.GetPendingMigrationsAsync()).Any())
    {
        await hydrantDbContext.Database.MigrateAsync();
    }

    await IdentitySeeder.SeedAsync(app.Services, seedDemoData: true);
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Path.Equals("/dist/sw.js", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.Append("Service-Worker-Allowed", "/");
        }
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}");

app.MapHub<CollaborationHub>("/hubs/collaboration");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
