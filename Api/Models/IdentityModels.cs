using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace IdentityRbacVue.Models;

// Utente con chiave intera e due campi in piu' rispetto a quello standard di Identity.
public class ApplicationUser : IdentityUser<int>
{
    public string? Name { get; set; }
    public string? SurName { get; set; }
}

// Un "role" di Identity e' usato come PRIVILEGIO: e' il nome che si scrive in RequireRoles("...").
public class ApplicationRole : IdentityRole<int>
{
    public string? Description { get; set; }

    public ApplicationRole() { }

    public ApplicationRole(string name) : base(name) { }
}

// Un gruppo e' il RUOLO: raccoglie dei privilegi e viene assegnato agli utenti.
public class ApplicationGroup
{
    public int Id { get; set; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(256)]
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public ICollection<ApplicationGroupRole> ApplicationRoles { get; set; } = new List<ApplicationGroupRole>();
    public ICollection<ApplicationUserGroup> ApplicationUsers { get; set; } = new List<ApplicationUserGroup>();
}

// Privilegi di un gruppo.
public class ApplicationGroupRole
{
    public int ApplicationGroupId { get; set; }
    public int ApplicationRoleId { get; set; }
}

// Gruppi di un utente.
public class ApplicationUserGroup
{
    public int ApplicationUserId { get; set; }
    public int ApplicationGroupId { get; set; }
}

// Tabella di esempio protetta dai privilegi Articolo_Create, Articolo_Read, Articolo_Edit, Articolo_Delete.
public class Articolo
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Il titolo è obbligatorio.")]
    [StringLength(50, ErrorMessage = "Il titolo può avere al massimo 50 caratteri.")]
    public string Titolo { get; set; } = "";

    [Required(ErrorMessage = "Il testo è obbligatorio.")]
    [StringLength(255, ErrorMessage = "Il testo può avere al massimo 255 caratteri.")]
    public string Testo { get; set; } = "";
}
