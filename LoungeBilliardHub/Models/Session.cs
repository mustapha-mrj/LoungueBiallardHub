using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoungeBilliardHub.Models;

public class Session
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public int? UtilisateurId { get; set; }
    public DateTime HeureDebut { get; set; } = DateTime.Now;
    public DateTime? HeureFin { get; set; }
    public decimal? TarifHoraireApplique { get; set; }
    public decimal? DepenseMinimaleAppliquee { get; set; }

    [StringLength(120)]
    public string? NomClient { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public Table? Table { get; set; }
    public Utilisateur? Utilisateur { get; set; }
    public List<LigneCommande> LignesCommande { get; set; } = new();
    public Facture? Facture { get; set; }

    [NotMapped]
    public bool EstTerminee => HeureFin != null;

    [NotMapped]
    public TimeSpan DureeActuelle => (HeureFin ?? DateTime.Now) - HeureDebut;

    [NotMapped]
    public decimal MontantConsommations => LignesCommande.Sum(l => l.Total);
}
