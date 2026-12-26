using IdentityRbacVue.Data;
using IdentityRbacVue.Endpoints;
using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;

        // Dopo 5 password sbagliate l'utente resta bloccato 5 minuti
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Ogni quanti secondi rileggere dal database l'utente collegato e i suoi privilegi.
// 0 = a ogni richiesta: i privilegi tolti o aggiunti valgono subito anche per chi e' gia' collegato,
// e un utente cancellato o che ha cambiato password viene scollegato dalle altre sessioni.
int refreshSeconds = builder.Configuration.GetValue("Identity:RefreshSeconds", 0);
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromSeconds(Math.Max(0, refreshSeconds)));

// L'accesso e' tenuto da un cookie non leggibile da JavaScript. Le API non rimandano a pagine:
// rispondono 401 a chi non ha fatto l'accesso e 403 a chi non ha il privilegio.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options => options.HeaderName = "X-XSRF-TOKEN");

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddScoped<ApplicationGroupManager>();

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services, app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// Il client Vue compilato sta in wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// Ogni chiamata alle API che modifica qualcosa deve portare il token anti-CSRF
// nell'intestazione X-XSRF-TOKEN (lo aggiunge il client, in ClientApp/src/core/api.ts).
app.Use(async (context, next) =>
{
    bool modifica = !(HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)
                      || HttpMethods.IsOptions(context.Request.Method) || HttpMethods.IsTrace(context.Request.Method));
    if (modifica && context.Request.Path.StartsWithSegments("/api"))
    {
        try
        {
            await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            await Results.BadRequest(new ErrorResponse(["The anti-forgery token is missing or not valid. Reload the page and try again."]))
                .ExecuteAsync(context);
            return;
        }
    }
    await next();
});

app.MapAccount();
app.MapRoles();
app.MapGroups();
app.MapUsers();
app.MapArticoli();

// Un indirizzo /api sconosciuto e' un errore; ogni altro indirizzo e' una pagina del client Vue
app.Map("/api/{**resto}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
