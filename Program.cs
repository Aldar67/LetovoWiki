using LetovoWiki.Components;
using LetovoWiki.Data;
using LetovoWiki.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- База данных -------------------------------------------------------------------------
// Строка подключения хранится в user-secrets (dev) или переменной окружения (prod), не в Git.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Не задана строка подключения ConnectionStrings:Default. См. docs/project-guide.md (dotnet user-secrets).");

// Фабрика контекстов — рекомендованный способ для Blazor Server: компонент живёт долго,
// а DbContext должен быть коротким. Фабрика также регистрирует scoped-AppDbContext для Identity.
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(connectionString));

// --- Identity ----------------------------------------------------------------------------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        o.SignIn.RequireConfirmedEmail = false;      // SMTP ещё не настроен: вход без подтверждения почты
        o.User.RequireUniqueEmail = true;
        o.Password.RequireDigit = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredLength = 8;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<RuIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/account/login";
    o.AccessDeniedPath = "/account/login";
});

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationHandler, MaterialOwnerHandler>();
builder.Services.AddCascadingAuthenticationState();

// --- Регистрация и почта -----------------------------------------------------------------
builder.Services.Configure<RegistrationOptions>(builder.Configuration.GetSection("Registration"));
builder.Services.AddSingleton<RegistrationPolicy>();
if (!string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"]))
    builder.Services.AddSingleton<IEmailSender<ApplicationUser>, SmtpEmailSender>();
else
    builder.Services.AddSingleton<IEmailSender<ApplicationUser>, DevEmailSender>();

// --- Прикладные сервисы ------------------------------------------------------------------
builder.Services.AddScoped<ArticleService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<ModerationService>();
builder.Services.AddScoped<WikiText>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // В разработке схема применяется автоматически (используются уже существующие миграции) и заполняются демо-данные.
    using (var scope = app.Services.CreateScope())
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await DbSeeder.SeedAsync(app.Services);
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

// Выход: POST с antiforgery-токеном (параметр из формы включает проверку токена).
app.MapPost("/account/logout", async (SignInManager<ApplicationUser> signInManager, [FromForm] string? returnUrl) =>
{
    await signInManager.SignOutAsync();
    return Results.LocalRedirect(string.IsNullOrEmpty(returnUrl) || !returnUrl.StartsWith('/') || returnUrl.StartsWith("//") ? "/" : returnUrl);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
