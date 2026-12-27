using System.Security.Claims;

namespace LoungeBilliardHub.Services;

public static class ClaimsExtensions
{
    public static int? UtilisateurId(this ClaimsPrincipal user)
    {
        var val = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(val, out var id) ? id : null;
    }

    public static string NomComplet(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Name) ?? "Utilisateur";

    public static bool EstAdmin(this ClaimsPrincipal user) =>
        user.IsInRole("Admin");
}
