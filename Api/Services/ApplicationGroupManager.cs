using IdentityRbacVue.Data;
using IdentityRbacVue.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Services;

// Gestisce i gruppi e tiene allineati i privilegi effettivi degli utenti (AspNetUserRoles)
// con quelli dei gruppi a cui appartengono. I privilegi non si assegnano mai direttamente
// a un utente: si passa sempre da qui.
public class ApplicationGroupManager
{
    // Il privilegio che apre le API di amministrazione. Il suo nome e' scritto nelle regole
    // delle API, quindi non si puo' rinominare ne' cancellare, e almeno un utente deve averlo.
    public const string AdminRoleName = "Admin";

    private readonly ApplicationDbContext _db;

    public ApplicationGroupManager(ApplicationDbContext db)
    {
        _db = db;
    }

    public IQueryable<ApplicationGroup> Groups => _db.ApplicationGroups;

    public Task<ApplicationGroup?> FindByIdAsync(int id)
    {
        return _db.ApplicationGroups
            .Include(g => g.ApplicationRoles)
            .Include(g => g.ApplicationUsers)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public Task<IdentityResult> CreateGroupAsync(string? name, string? description, IEnumerable<string>? roleNames)
    {
        return InTransactionAsync(async () =>
        {
            var group = new ApplicationGroup { Description = description };
            var validation = await ValidateAsync(group, name);
            if (!validation.Succeeded)
            {
                return validation;
            }
            _db.ApplicationGroups.Add(group);
            await _db.SaveChangesAsync();
            await ReplaceGroupRolesAsync(group, roleNames);
            return IdentityResult.Success;
        });
    }

    // Cambia nome, descrizione e privilegi di un gruppo e ricalcola i privilegi dei suoi utenti.
    public Task<IdentityResult> UpdateGroupAsync(int groupId, string? name, string? description, IEnumerable<string>? roleNames)
    {
        return InTransactionAsync(async () =>
        {
            var group = await FindByIdAsync(groupId);
            if (group == null)
            {
                return Failed("Group not found.");
            }
            var validation = await ValidateAsync(group, name);
            if (!validation.Succeeded)
            {
                return validation;
            }
            group.Description = description;
            await ReplaceGroupRolesAsync(group, roleNames);
            foreach (int userId in group.ApplicationUsers.Select(u => u.ApplicationUserId).ToList())
            {
                await RefreshUserGroupRolesAsync(userId);
            }
            return IdentityResult.Success;
        });
    }

    public Task<IdentityResult> DeleteGroupAsync(int groupId)
    {
        return InTransactionAsync(async () =>
        {
            var group = await FindByIdAsync(groupId);
            if (group == null)
            {
                return Failed("Group not found.");
            }
            var members = group.ApplicationUsers.Select(u => u.ApplicationUserId).ToList();

            // I collegamenti con privilegi e utenti spariscono con la cancellazione a cascata
            _db.ApplicationGroups.Remove(group);
            await _db.SaveChangesAsync();

            foreach (int userId in members)
            {
                await RefreshUserGroupRolesAsync(userId);
            }
            return IdentityResult.Success;
        });
    }

    // Sostituisce i gruppi di un utente e ne ricalcola i privilegi.
    public Task<IdentityResult> SetUserGroupsAsync(int userId, IEnumerable<int>? groupIds)
    {
        return InTransactionAsync(async () =>
        {
            if (!await _db.Users.AnyAsync(u => u.Id == userId))
            {
                return Failed("User not found.");
            }
            var wanted = (groupIds ?? Enumerable.Empty<int>()).Distinct().ToList();

            // I gruppi indicati ma inesistenti vengono ignorati
            var valid = await _db.ApplicationGroups.Where(g => wanted.Contains(g.Id)).Select(g => g.Id).ToListAsync();
            var current = await _db.ApplicationUserGroups.Where(ug => ug.ApplicationUserId == userId).ToListAsync();

            _db.ApplicationUserGroups.RemoveRange(current.Where(ug => !valid.Contains(ug.ApplicationGroupId)));
            foreach (int groupId in valid.Except(current.Select(ug => ug.ApplicationGroupId)))
            {
                _db.ApplicationUserGroups.Add(new ApplicationUserGroup { ApplicationUserId = userId, ApplicationGroupId = groupId });
            }
            await _db.SaveChangesAsync();

            await RefreshUserGroupRolesAsync(userId);
            return IdentityResult.Success;
        });
    }

    public Task<IdentityResult> ClearUserGroupsAsync(int userId)
    {
        return SetUserGroupsAsync(userId, Array.Empty<int>());
    }

    // I privilegi effettivi di un utente sono l'unione dei privilegi di tutti i suoi gruppi.
    public async Task RefreshUserGroupRolesAsync(int userId)
    {
        var entitled = await (from ug in _db.ApplicationUserGroups
                              join gr in _db.ApplicationGroupRoles on ug.ApplicationGroupId equals gr.ApplicationGroupId
                              where ug.ApplicationUserId == userId
                              select gr.ApplicationRoleId).Distinct().ToListAsync();
        var current = await _db.UserRoles.Where(ur => ur.UserId == userId).ToListAsync();

        _db.UserRoles.RemoveRange(current.Where(ur => !entitled.Contains(ur.RoleId)));
        foreach (int roleId in entitled.Except(current.Select(ur => ur.RoleId)))
        {
            _db.UserRoles.Add(new IdentityUserRole<int> { UserId = userId, RoleId = roleId });
        }
        await _db.SaveChangesAsync();
    }

    public Task<List<ApplicationGroup>> GetUserGroupsAsync(int userId)
    {
        return _db.ApplicationGroups
            .Where(g => g.ApplicationUsers.Any(u => u.ApplicationUserId == userId))
            .OrderBy(g => g.Id)
            .ToListAsync();
    }

    public Task<List<ApplicationRole>> GetGroupRolesAsync(int groupId)
    {
        return (from gr in _db.ApplicationGroupRoles
                join r in _db.Roles on gr.ApplicationRoleId equals r.Id
                where gr.ApplicationGroupId == groupId
                orderby r.Id
                select r).ToListAsync();
    }

    public Task<List<ApplicationUser>> GetGroupUsersAsync(int groupId)
    {
        return (from ug in _db.ApplicationUserGroups
                join u in _db.Users on ug.ApplicationUserId equals u.Id
                where ug.ApplicationGroupId == groupId
                orderby u.Id
                select u).ToListAsync();
    }

    // Esegue un'operazione che non deve lasciare l'applicazione senza amministratori:
    // se alla fine nessun utente ha piu' il privilegio Admin, tutto viene annullato.
    public async Task<IdentityResult> InTransactionAsync(Func<Task<IdentityResult>> work)
    {
        if (_db.Database.CurrentTransaction != null)
        {
            return await work();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        bool hadAdmin = await AnyAdminUserAsync();
        var result = await work();
        if (result.Succeeded && hadAdmin && !await AnyAdminUserAsync())
        {
            result = Failed("At least one user must keep the " + AdminRoleName + " role.");
        }
        if (result.Succeeded)
        {
            await transaction.CommitAsync();
        }
        else
        {
            await transaction.RollbackAsync();
            // Le modifiche annullate non devono restare nel contesto
            _db.ChangeTracker.Clear();
        }
        return result;
    }

    private Task<bool> AnyAdminUserAsync()
    {
        return (from ur in _db.UserRoles
                join r in _db.Roles on ur.RoleId equals r.Id
                where r.Name == AdminRoleName
                select ur).AnyAsync();
    }

    // Il nome del gruppo e' obbligatorio e non puo' essere usato da un altro gruppo.
    private async Task<IdentityResult> ValidateAsync(ApplicationGroup group, string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return Failed("The group name is required.");
        }
        if (await _db.ApplicationGroups.AnyAsync(g => g.Name == name && g.Id != group.Id))
        {
            return Failed("Group name " + name + " is already taken.");
        }
        group.Name = name;
        return IdentityResult.Success;
    }

    private async Task ReplaceGroupRolesAsync(ApplicationGroup group, IEnumerable<string>? roleNames)
    {
        var names = (roleNames ?? Enumerable.Empty<string>()).ToList();
        var wanted = await _db.Roles.Where(r => names.Contains(r.Name!)).Select(r => r.Id).ToListAsync();

        foreach (var link in group.ApplicationRoles.Where(gr => !wanted.Contains(gr.ApplicationRoleId)).ToList())
        {
            group.ApplicationRoles.Remove(link);
        }
        foreach (int roleId in wanted.Except(group.ApplicationRoles.Select(gr => gr.ApplicationRoleId)).ToList())
        {
            group.ApplicationRoles.Add(new ApplicationGroupRole { ApplicationGroupId = group.Id, ApplicationRoleId = roleId });
        }
        await _db.SaveChangesAsync();
    }

    private static IdentityResult Failed(string description)
    {
        return IdentityResult.Failed(new IdentityError { Description = description });
    }
}
