using IdentityRbacVue.Models;
using IdentityRbacVue.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Data;

// All'avvio applica le migrazioni (creando il database se manca) e, solo su un database senza
// utenti, inserisce i dati iniziali: l'amministratore, i privilegi e i gruppi di esempio.
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await db.Database.MigrateAsync();

        if (await db.Users.AnyAsync())
        {
            return;
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = provider.GetRequiredService<RoleManager<ApplicationRole>>();
        var groupManager = provider.GetRequiredService<ApplicationGroupManager>();

        string[] articoloRoles = { "Articolo_Create", "Articolo_Read", "Articolo_Edit", "Articolo_Delete" };
        foreach (string roleName in articoloRoles.Prepend(ApplicationGroupManager.AdminRoleName))
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName));
            }
        }

        if (!await db.ApplicationGroups.AnyAsync())
        {
            await groupManager.CreateGroupAsync("SuperAdmins", "Full Access to All", new[] { ApplicationGroupManager.AdminRoleName });
            await groupManager.CreateGroupAsync("Users", "Users", articoloRoles);
        }

        // L'amministratore iniziale viene creato solo se email e password sono nella configurazione
        // (sezione "Seed"): nel sorgente non ci sono password.
        string? email = configuration["Seed:AdminEmail"];
        string? password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminEmail o Seed:AdminPassword mancanti: nessun amministratore creato.");
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Name = "admin",
            SurName = "admin",
            LockoutEnabled = false
        };
        var created = await userManager.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            logger.LogError("Amministratore iniziale non creato: {Errors}", string.Join(" ", created.Errors.Select(e => e.Description)));
            return;
        }
        // CreateAsync attiva il blocco per i nuovi utenti: l'amministratore iniziale ne resta fuori
        await userManager.SetLockoutEnabledAsync(admin, false);

        int superAdmins = await db.ApplicationGroups.Where(g => g.Name == "SuperAdmins").Select(g => g.Id).FirstAsync();
        await groupManager.SetUserGroupsAsync(admin.Id, new[] { superAdmins });
    }
}
