using System.ComponentModel.DataAnnotations;

namespace IdentityRbacVue.Models;

// Oggetti scambiati in JSON con il client Vue.

public record ErrorResponse(IReadOnlyList<string> Errors);

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize, int PageCount);

// Chi e' l'utente collegato e cosa puo' fare: il client lo usa per mostrare menu e pulsanti.
// I controlli veri restano sul server.
public class MeResponse
{
    public bool Authenticated { get; init; }
    public int Id { get; init; }
    public string Email { get; init; } = "";
    public string? Name { get; init; }
    public string? SurName { get; init; }
    public IReadOnlyList<string> Groups { get; init; } = [];
    public IReadOnlyList<string> Roles { get; init; } = [];
}

// In sviluppo, senza posta configurata, contiene il link che sarebbe stato inviato per email.
public record LinkResponse(string? Link);

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    [Required]
    public string Password { get; init; } = "";

    public bool RememberMe { get; init; }
}

public class RegisterRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    public string? Name { get; init; }
    public string? SurName { get; init; }

    [Required]
    public string Password { get; init; } = "";

    [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; init; } = "";

    // Usato solo dall'amministratore quando crea un utente
    public int[]? GroupIds { get; init; }
}

public class ConfirmEmailRequest
{
    public int UserId { get; init; }

    [Required]
    public string Code { get; init; } = "";
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";
}

public class ResetPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    [Required]
    public string Password { get; init; } = "";

    [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; init; } = "";

    [Required]
    public string Code { get; init; } = "";
}

public class ChangePasswordRequest
{
    [Required]
    public string OldPassword { get; init; } = "";

    [Required]
    public string NewPassword { get; init; } = "";

    [Compare(nameof(NewPassword), ErrorMessage = "The new password and confirmation password do not match.")]
    public string ConfirmPassword { get; init; } = "";
}

public record NamedItem(int Id, string Name);

public record RoleDto(int Id, string Name);

public record RoleDetailsDto(int Id, string Name, IReadOnlyList<UserDto> Users);

public class RoleRequest
{
    [Required(AllowEmptyStrings = false), StringLength(256)]
    public string Name { get; init; } = "";
}

public record GroupDto(int Id, string Name, string? Description);

public record GroupDetailsDto(int Id, string Name, string? Description, IReadOnlyList<string> Roles, IReadOnlyList<UserDto> Users);

public class GroupRequest
{
    // Obbligatorio: lo controlla ApplicationGroupManager, insieme all'unicita'
    public string? Name { get; init; }
    public string? Description { get; init; }

    // Nomi dei privilegi concessi dal gruppo
    public string[]? Roles { get; init; }
}

public record UserDto(int Id, string Email, string? Name, string? SurName);

public record UserDetailsDto(int Id, string Email, string? Name, string? SurName, IReadOnlyList<NamedItem> Groups);

public class UserUpdateRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    public string? Name { get; init; }
    public string? SurName { get; init; }
    public int[]? GroupIds { get; init; }
}

public class ArticoloRequest
{
    [Required(ErrorMessage = "Il titolo è obbligatorio.")]
    [StringLength(50, ErrorMessage = "Il titolo può avere al massimo 50 caratteri.")]
    public string Titolo { get; init; } = "";

    [Required(ErrorMessage = "Il testo è obbligatorio.")]
    [StringLength(255, ErrorMessage = "Il testo può avere al massimo 255 caratteri.")]
    public string Testo { get; init; } = "";
}
