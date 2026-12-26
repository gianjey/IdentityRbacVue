using System.Security.Claims;
using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Endpoints;

// Gestione degli utenti e dei gruppi a cui appartengono.
public static class UsersEndpoints
{
    public static void MapUsers(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").RequireRoles(ApplicationGroupManager.AdminRoleName);

        group.MapGet("/", async (string? sort, string? search, int? page, UserManager<ApplicationUser> userManager, IConfiguration configuration) =>
        {
            IQueryable<ApplicationUser> users = userManager.Users.AsNoTracking();
            if (!string.IsNullOrEmpty(search))
            {
                users = users.Where(u => u.UserName!.Contains(search) || u.Name!.Contains(search) || u.SurName!.Contains(search));
            }
            users = sort switch
            {
                "email_desc" => users.OrderByDescending(u => u.UserName),
                "email" => users.OrderBy(u => u.UserName),
                "name_desc" => users.OrderByDescending(u => u.Name),
                "name" => users.OrderBy(u => u.Name),
                "surname_desc" => users.OrderByDescending(u => u.SurName),
                "surname" => users.OrderBy(u => u.SurName),
                "id_desc" => users.OrderByDescending(u => u.Id),
                _ => users.OrderBy(u => u.Id)
            };
            return Results.Ok(await users
                .Select(u => new UserDto(u.Id, u.Email ?? u.UserName ?? "", u.Name, u.SurName))
                .ToPagedAsync(page, configuration));
        });

        group.MapGet("/{id:int}", async (int id, UserManager<ApplicationUser> userManager, ApplicationGroupManager groupManager) =>
        {
            var user = await userManager.FindByIdAsync(id.ToString());
            return user == null ? Results.NotFound() : Results.Ok(await DetailsAsync(user, groupManager));
        });

        group.MapPost("/", async (RegisterRequest request, UserManager<ApplicationUser> userManager, ApplicationGroupManager groupManager) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            var user = new ApplicationUser { UserName = request.Email, Email = request.Email, Name = request.Name, SurName = request.SurName };
            var result = await userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return ApiHelpers.Errors(result);
            }
            await groupManager.SetUserGroupsAsync(user.Id, request.GroupIds);
            return Results.Created("/api/users/" + user.Id, await DetailsAsync(user, groupManager));
        });

        group.MapPut("/{id:int}", async (int id, UserUpdateRequest request, UserManager<ApplicationUser> userManager, ApplicationGroupManager groupManager) =>
        {
            var user = await userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return Results.NotFound();
            }
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            // Dati e gruppi vengono salvati insieme: se uno dei due viene rifiutato non cambia nulla
            var result = await groupManager.InTransactionAsync(async () =>
            {
                user.UserName = request.Email;
                user.Email = request.Email;
                user.Name = request.Name;
                user.SurName = request.SurName;
                var updated = await userManager.UpdateAsync(user);
                return updated.Succeeded ? await groupManager.SetUserGroupsAsync(user.Id, request.GroupIds) : updated;
            });
            return result.Succeeded ? Results.Ok(await DetailsAsync(user, groupManager)) : ApiHelpers.Errors(result);
        });

        group.MapDelete("/{id:int}", async (int id, ClaimsPrincipal principal, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return Results.NotFound();
            }
            // Un amministratore che cancella il proprio utente resterebbe fuori per sempre
            if (user.Id.ToString() == userManager.GetUserId(principal))
            {
                return ApiHelpers.Errors("You cannot delete your own account.");
            }
            // Gruppi e privilegi dell'utente spariscono con la cancellazione a cascata nel database
            var result = await userManager.DeleteAsync(user);
            return result.Succeeded ? Results.NoContent() : ApiHelpers.Errors(result);
        });
    }

    private static async Task<UserDetailsDto> DetailsAsync(ApplicationUser user, ApplicationGroupManager groupManager)
    {
        var groups = await groupManager.GetUserGroupsAsync(user.Id);
        return new UserDetailsDto(user.Id, user.Email ?? user.UserName ?? "", user.Name, user.SurName,
            groups.Select(g => new NamedItem(g.Id, g.Name)).ToList());
    }
}
