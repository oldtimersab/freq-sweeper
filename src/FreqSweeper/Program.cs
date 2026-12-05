using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FreqSweeper.Components;
using FreqSweeper.Components.Account;
using FreqSweeper.Application;
using FreqSweeper.Data;
using FreqSweeper.Data.Repositories;
using FreqSweeper.Data.Seeding;
using FreqSweeper.Services;
using FreqSweeper.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<InstrumentService>();
builder.Services.AddScoped<CircuitContext>();
builder.Services.AddScoped<CircuitHandler>(services =>
    services.GetRequiredService<CircuitContext>());
builder.Services.AddScoped<AccessController>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddSingleton<SessionFactory>();
builder.Services.AddSingleton<IInstrumentManager, MockInstrumentManager>();

// Repositories create their own DbContext from the factory (ApplicationDbContext
// is registered via AddDbContextFactory, not as a scoped service) and dispose
// it when their DI scope ends.
builder.Services.AddScoped(sp => new MeasurementRepository(
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext()));

builder.Services.AddIdentityCore<User>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<User>, DisplayNameClaimsPrincipalFactory>();
builder.Services.AddSingleton<IEmailSender<User>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Apply any pending migrations first so the schema is up to date.
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContextFactory = scope.ServiceProvider
        .GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
    await using var dbContext = await dbContextFactory.CreateDbContextAsync();
    await dbContext.Database.MigrateAsync();
}

// Seed mock measurement data so the measurement pages can be developed
// without a physical RTB22. Development only; never runs in Production.
// Runs after migrations so the schema already includes the latest changes.
if (builder.Environment.IsDevelopment())
{
    try
    {
        using var seedScope = app.Services.CreateScope();
        await MockMeasurementSeeder.SeedAsync(seedScope.ServiceProvider);
    }
    catch (Exception ex)
    {
        // Don't prevent the app from starting (e.g. migrations not applied yet;
        // apply them via /efcore-migrations and restart).
        app.Logger.LogError(
            ex, "Mock measurement seeding failed; continuing without seeded data.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
