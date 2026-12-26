using System.ComponentModel.DataAnnotations;
using IdentityRbacVue.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Endpoints;

public static class ApiHelpers
{
    // Il privilegio richiesto da un endpoint. Con piu' nomi basta averne uno.
    public static TBuilder RequireRoles<TBuilder>(this TBuilder builder, params string[] roles)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(new AuthorizeAttribute { Roles = string.Join(",", roles) });
    }

    // Risposta 400 con l'elenco dei messaggi da mostrare all'utente.
    public static IResult Errors(params string[] errors)
    {
        return Results.BadRequest(new ErrorResponse(errors));
    }

    public static IResult Errors(IdentityResult result)
    {
        return Errors(result.Errors.Select(e => e.Description).ToArray());
    }

    // Controlla gli attributi di validazione dell'oggetto ricevuto.
    public static bool IsInvalid(object model, out IResult problem)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true))
        {
            problem = Results.Empty;
            return false;
        }
        problem = Errors(results.Select(r => r.ErrorMessage ?? "Invalid value.").ToArray());
        return true;
    }

    // Legge dal database solo le righe della pagina richiesta. Il numero di righe per pagina
    // e' la chiave "PageSize" della configurazione.
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> source, int? page, IConfiguration configuration)
    {
        int pageSize = Math.Max(1, configuration.GetValue("PageSize", 5));
        int total = await source.CountAsync();
        int pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        int pageNumber = Math.Clamp(page ?? 1, 1, pageCount);
        var items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T>(items, total, pageNumber, pageSize, pageCount);
    }

    public static UserDto ToDto(this ApplicationUser user)
    {
        return new UserDto(user.Id, user.Email ?? user.UserName ?? "", user.Name, user.SurName);
    }
}
