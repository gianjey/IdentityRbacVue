using IdentityRbacVue.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<ApplicationGroup> ApplicationGroups => Set<ApplicationGroup>();
    public DbSet<ApplicationGroupRole> ApplicationGroupRoles => Set<ApplicationGroupRole>();
    public DbSet<ApplicationUserGroup> ApplicationUserGroups => Set<ApplicationUserGroup>();
    public DbSet<Articolo> Articoli => Set<Articolo>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationGroup>(group =>
        {
            group.ToTable("ApplicationGroups");
            group.HasIndex(g => g.Name).IsUnique();
            group.HasMany(g => g.ApplicationRoles).WithOne()
                .HasForeignKey(gr => gr.ApplicationGroupId).OnDelete(DeleteBehavior.Cascade);
            group.HasMany(g => g.ApplicationUsers).WithOne()
                .HasForeignKey(ug => ug.ApplicationGroupId).OnDelete(DeleteBehavior.Cascade);
        });

        // Le due tabelle di collegamento hanno la chiave esterna anche verso privilegi e utenti:
        // cancellando un privilegio o un utente il database toglie da solo i collegamenti.
        builder.Entity<ApplicationGroupRole>(groupRole =>
        {
            groupRole.ToTable("ApplicationGroupRoles");
            groupRole.HasKey(gr => new { gr.ApplicationRoleId, gr.ApplicationGroupId });
            groupRole.HasOne<ApplicationRole>().WithMany()
                .HasForeignKey(gr => gr.ApplicationRoleId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ApplicationUserGroup>(userGroup =>
        {
            userGroup.ToTable("ApplicationUserGroups");
            userGroup.HasKey(ug => new { ug.ApplicationUserId, ug.ApplicationGroupId });
            userGroup.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(ug => ug.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Articolo>(articolo =>
        {
            articolo.ToTable("Articolo");
            articolo.Property(a => a.Id).HasColumnName("id");
        });
    }
}
