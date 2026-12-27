using System.ComponentModel.DataAnnotations;

namespace LoungeBilliardHub.Models;

public enum RoleUtilisateur
{
    Caissier = 0,
    Admin = 1
}

public class Utilisateur
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(100)]
    public string NomComplet { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse email invalide.")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string MotDePasseHash { get; set; } = string.Empty;

    public RoleUtilisateur Role { get; set; } = RoleUtilisateur.Caissier;
    public bool EstActif { get; set; } = true;
    public DateTime DateCreation { get; set; } = DateTime.Now;
    public DateTime? DerniereConnexion { get; set; }

    public List<Session> SessionsOuvertes { get; set; } = new();
    public List<Facture> FacturesEncaissees { get; set; } = new();
}
