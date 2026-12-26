using System.Net;
using System.Security.Claims;
using System.Text;
using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace IdentityRbacVue.Endpoints;

// Accesso, registrazione, conferma dell'email, cambio password e profilo dell'utente collegato.
public static class AccountEndpoints
{
    // Cookie letto dal client Vue, che ne rimanda il valore nell'intestazione X-XSRF-TOKEN
    public const string XsrfCookieName = "XSRF-TOKEN";

    public static void MapAccount(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/account");

        // Chi e' l'utente collegato. E' la prima chiamata del client: consegna anche il token anti-CSRF,
        // che cambia quando cambia l'utente, quindi va richiamata dopo l'accesso e dopo l'uscita.
        group.MapGet("/me", async (HttpContext context, IAntiforgery antiforgery,
            UserManager<ApplicationUser> userManager, ApplicationGroupManager groupManager) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            context.Response.Cookies.Append(XsrfCookieName, tokens.RequestToken!, new CookieOptions
            {
                HttpOnly = false,
                SameSite = SameSiteMode.Strict,
                Secure = context.Request.IsHttps,
                Path = "/"
            });

            var user = await userManager.GetUserAsync(context.User);
            if (user == null)
            {
                return Results.Ok(new MeResponse());
            }
            return Results.Ok(new MeResponse
            {
                Authenticated = true,
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? "",
                Name = user.Name,
                SurName = user.SurName,
                Groups = (await groupManager.GetUserGroupsAsync(user.Id)).Select(g => g.Name).ToList(),
                Roles = (await userManager.GetRolesAsync(user)).OrderBy(r => r).ToList()
            });
        });

        group.MapPost("/login", async (LoginRequest request, SignInManager<ApplicationUser> signInManager) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            // Le password sbagliate contano per il blocco dell'utente (solo per chi ha LockoutEnabled)
            var result = await signInManager.PasswordSignInAsync(request.Email, request.Password, request.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                return Results.NoContent();
            }
            if (result.IsLockedOut)
            {
                return Results.Json(new ErrorResponse(["Locked out. This account has been locked out, please try again later."]),
                    statusCode: StatusCodes.Status423Locked);
            }
            return ApiHelpers.Errors("Invalid login attempt.");
        });

        group.MapPost("/logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        group.MapPost("/register", async (RegisterRequest request, HttpContext context, UserManager<ApplicationUser> userManager,
            IEmailService emailService, IWebHostEnvironment environment, IConfiguration configuration) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            // Chi si registra da solo non sceglie i propri gruppi: GroupIds viene ignorato
            var user = new ApplicationUser { UserName = request.Email, Email = request.Email, Name = request.Name, SurName = request.SurName };
            var result = await userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return ApiHelpers.Errors(result);
            }
            string code = Encode(await userManager.GenerateEmailConfirmationTokenAsync(user));
            string link = PublicUrl(context, configuration) + "/account/confirm-email?userId=" + user.Id + "&code=" + code;
            await emailService.SendAsync(request.Email, "Confirm your account",
                "Please confirm your account by clicking this link: <a href=\"" + WebUtility.HtmlEncode(link) + "\">link</a>");
            return Results.Ok(new LinkResponse(DemoLink(link, context, emailService, environment)));
        });

        group.MapPost("/confirm-email", async (ConfirmEmailRequest request, UserManager<ApplicationUser> userManager) =>
        {
            string? token = Decode(request.Code);
            var user = request.UserId > 0 ? await userManager.FindByIdAsync(request.UserId.ToString()) : null;
            if (user == null || token == null)
            {
                return ApiHelpers.Errors("The confirmation link is not valid.");
            }
            var result = await userManager.ConfirmEmailAsync(user, token);
            return result.Succeeded ? Results.NoContent() : ApiHelpers.Errors("The confirmation link is not valid.");
        });

        group.MapPost("/forgot-password", async (ForgotPasswordRequest request, HttpContext context, UserManager<ApplicationUser> userManager,
            IEmailService emailService, IWebHostEnvironment environment, IConfiguration configuration) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            // La risposta e' la stessa anche quando l'utente non esiste o non ha confermato l'email:
            // non si rivela chi e' registrato
            var nothing = Results.Ok(new LinkResponse(null));

            var user = await userManager.FindByNameAsync(request.Email);
            if (user == null)
            {
                return nothing;
            }
            if (context.User.IsInRole(ApplicationGroupManager.AdminRoleName))
            {
                // L'amministratore conosce l'email degli utenti che ha creato: la conferma lui
                if (!user.EmailConfirmed)
                {
                    await userManager.ConfirmEmailAsync(user, await userManager.GenerateEmailConfirmationTokenAsync(user));
                }
            }
            else if (!await userManager.IsEmailConfirmedAsync(user))
            {
                return nothing;
            }
            string code = Encode(await userManager.GeneratePasswordResetTokenAsync(user));
            string link = PublicUrl(context, configuration) + "/account/reset-password?code=" + code;
            await emailService.SendAsync(request.Email, "Reset Password",
                "Please reset your password by clicking here: <a href=\"" + WebUtility.HtmlEncode(link) + "\">link</a>");
            return Results.Ok(new LinkResponse(DemoLink(link, context, emailService, environment)));
        });

        group.MapPost("/reset-password", async (ResetPasswordRequest request, UserManager<ApplicationUser> userManager) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            var user = await userManager.FindByNameAsync(request.Email);
            if (user == null)
            {
                // Non si rivela che l'utente non esiste
                return Results.NoContent();
            }
            var result = await userManager.ResetPasswordAsync(user, Decode(request.Code) ?? "", request.Password);
            return result.Succeeded ? Results.NoContent() : ApiHelpers.Errors(result);
        });

        group.MapPost("/change-password", async (ChangePasswordRequest request, ClaimsPrincipal principal,
            UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            var user = await userManager.GetUserAsync(principal);
            if (user == null)
            {
                return Results.Unauthorized();
            }
            var result = await userManager.ChangePasswordAsync(user, request.OldPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                return ApiHelpers.Errors(result);
            }
            // Chi cambia la password resta collegato; le sue altre sessioni vengono chiuse
            await signInManager.RefreshSignInAsync(user);
            return Results.NoContent();
        }).RequireAuthorization();
    }

    // Indirizzo del sito da scrivere nei link delle email. In produzione va impostato "PublicUrl":
    // altrimenti si usa l'indirizzo della richiesta, che il chiamante puo' falsificare.
    private static string PublicUrl(HttpContext context, IConfiguration configuration)
    {
        string? configured = configuration["PublicUrl"];
        return string.IsNullOrWhiteSpace(configured)
            ? context.Request.Scheme + "://" + context.Request.Host
            : configured.TrimEnd('/');
    }

    // Il link di conferma o di cambio password va solo nell'email. Restituirlo al client permetterebbe
    // a chiunque di cambiare la password di un altro utente: lo si fa soltanto in sviluppo, cioe'
    // nell'ambiente Development, senza posta configurata e per le richieste dal computer locale.
    private static string? DemoLink(string link, HttpContext context, IEmailService emailService, IWebHostEnvironment environment)
    {
        var remote = context.Connection.RemoteIpAddress;
        bool local = remote != null && IPAddress.IsLoopback(remote);
        return environment.IsDevelopment() && !emailService.IsConfigured && local ? link : null;
    }

    // I codici di Identity contengono caratteri non adatti a un indirizzo: si trasportano in Base64 URL
    private static string Encode(string token)
    {
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    private static string? Decode(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
