using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Endpoints;

// Gestione dei gruppi (i ruoli) e dei privilegi che concedono.
public static class GroupsEndpoints
{
    public static void MapGroups(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/groups").RequireRoles(ApplicationGroupManager.AdminRoleName);

        group.MapGet("/", async (string? sort, string? search, int? page, ApplicationGroupManager groupManager, IConfiguration configuration) =>
        {
            IQueryable<ApplicationGroup> groups = groupManager.Groups.AsNoTracking();
            if (!string.IsNullOrEmpty(search))
            {
                groups = groups.Where(g => g.Name.Contains(search) || g.Description!.Contains(search));
            }
            groups = sort switch
            {
                "name_desc" => groups.OrderByDescending(g => g.Name),
                "name" => groups.OrderBy(g => g.Name),
                "description_desc" => groups.OrderByDescending(g => g.Description),
                "description" => groups.OrderBy(g => g.Description),
                "id_desc" => groups.OrderByDescending(g => g.Id),
                _ => groups.OrderBy(g => g.Id)
            };
            return Results.Ok(await groups.Select(g => new GroupDto(g.Id, g.Name, g.Description)).ToPagedAsync(page, configuration));
        });

        // Tutti i gruppi, per le caselle da spuntare nella pagina di un utente
        group.MapGet("/all", async (ApplicationGroupManager groupManager) =>
            Results.Ok(await groupManager.Groups.OrderBy(g => g.Id).Select(g => new NamedItem(g.Id, g.Name)).ToListAsync()));

        group.MapGet("/{id:int}", async (int id, ApplicationGroupManager groupManager) =>
        {
            var found = await DetailsAsync(groupManager, id);
            return found == null ? Results.NotFound() : Results.Ok(found);
        });

        group.MapPost("/", async (GroupRequest request, ApplicationGroupManager groupManager) =>
        {
            var result = await groupManager.CreateGroupAsync(request.Name, request.Description, request.Roles);
            if (!result.Succeeded)
            {
                return ApiHelpers.Errors(result);
            }
            string name = request.Name!.Trim();
            int id = await groupManager.Groups.Where(g => g.Name == name).Select(g => g.Id).FirstAsync();
            return Results.Created("/api/groups/" + id, await DetailsAsync(groupManager, id));
        });

        group.MapPut("/{id:int}", async (int id, GroupRequest request, ApplicationGroupManager groupManager) =>
        {
            if (!await groupManager.Groups.AnyAsync(g => g.Id == id))
            {
                return Results.NotFound();
            }
            var result = await groupManager.UpdateGroupAsync(id, request.Name, request.Description, request.Roles);
            return result.Succeeded ? Results.Ok(await DetailsAsync(groupManager, id)) : ApiHelpers.Errors(result);
        });

        group.MapDelete("/{id:int}", async (int id, ApplicationGroupManager groupManager) =>
        {
            if (!await groupManager.Groups.AnyAsync(g => g.Id == id))
            {
                return Results.NotFound();
            }
            var result = await groupManager.DeleteGroupAsync(id);
            return result.Succeeded ? Results.NoContent() : ApiHelpers.Errors(result);
        });
    }

    private static async Task<GroupDetailsDto?> DetailsAsync(ApplicationGroupManager groupManager, int id)
    {
        var group = await groupManager.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);
        if (group == null)
        {
            return null;
        }
        var roles = await groupManager.GetGroupRolesAsync(id);
        var users = await groupManager.GetGroupUsersAsync(id);
        return new GroupDetailsDto(group.Id, group.Name, group.Description,
            roles.Select(r => r.Name!).ToList(), users.Select(u => u.ToDto()).ToList());
    }
}
