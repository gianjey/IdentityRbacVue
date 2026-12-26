using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Endpoints;

// Gestione dei privilegi (i "role" di Identity).
public static class RolesEndpoints
{
    private const string Admin = ApplicationGroupManager.AdminRoleName;

    public static void MapRoles(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/roles").RequireRoles(Admin);

        group.MapGet("/", async (string? sort, string? search, int? page, RoleManager<ApplicationRole> roleManager, IConfiguration configuration) =>
        {
            IQueryable<ApplicationRole> roles = roleManager.Roles.AsNoTracking();
            if (!string.IsNullOrEmpty(search))
            {
                roles = roles.Where(r => r.Name!.Contains(search));
            }
            roles = sort switch
            {
                "name_desc" => roles.OrderByDescending(r => r.Name),
                "name" => roles.OrderBy(r => r.Name),
                "id_desc" => roles.OrderByDescending(r => r.Id),
                _ => roles.OrderBy(r => r.Id)
            };
            return Results.Ok(await roles.Select(r => new RoleDto(r.Id, r.Name!)).ToPagedAsync(page, configuration));
        });

        // Tutti i privilegi, per le caselle da spuntare nella pagina di un gruppo
        group.MapGet("/all", async (RoleManager<ApplicationRole> roleManager) =>
            Results.Ok(await roleManager.Roles.OrderBy(r => r.Id).Select(r => new RoleDto(r.Id, r.Name!)).ToListAsync()));

        group.MapGet("/{id:int}", async (int id, RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager) =>
        {
            var role = await roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return Results.NotFound();
            }
            var users = await userManager.GetUsersInRoleAsync(role.Name!);
            return Results.Ok(new RoleDetailsDto(role.Id, role.Name!, users.OrderBy(u => u.Id).Select(u => u.ToDto()).ToList()));
        });

        group.MapPost("/", async (RoleRequest request, RoleManager<ApplicationRole> roleManager) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            var role = new ApplicationRole(request.Name.Trim());
            var result = await roleManager.CreateAsync(role);
            return result.Succeeded
                ? Results.Created("/api/roles/" + role.Id, new RoleDto(role.Id, role.Name!))
                : ApiHelpers.Errors(result);
        });

        group.MapPut("/{id:int}", async (int id, RoleRequest request, RoleManager<ApplicationRole> roleManager) =>
        {
            var role = await roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return Results.NotFound();
            }
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            string newName = request.Name.Trim();
            if (role.Name == Admin && newName != Admin)
            {
                return ApiHelpers.Errors("The " + Admin + " role cannot be renamed.");
            }
            role.Name = newName;
            var result = await roleManager.UpdateAsync(role);
            return result.Succeeded ? Results.Ok(new RoleDto(role.Id, role.Name!)) : ApiHelpers.Errors(result);
        });

        group.MapDelete("/{id:int}", async (int id, RoleManager<ApplicationRole> roleManager) =>
        {
            var role = await roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return Results.NotFound();
            }
            if (role.Name == Admin)
            {
                return ApiHelpers.Errors("The " + Admin + " role cannot be deleted.");
            }
            // Gruppi e utenti perdono il privilegio con la cancellazione a cascata nel database
            var result = await roleManager.DeleteAsync(role);
            return result.Succeeded ? Results.NoContent() : ApiHelpers.Errors(result);
        });
    }
}
