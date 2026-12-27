using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoungeBilliardHub.Models;

public class Facture
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public int? EncaisseeParId { get; set; }

    [Required, StringLength(40)]
    public string NumeroFacture { get; set; } = string.Empty;

    public int NumeroTable { get; set; }

    [Required, StringLength(80)]
    public string TableNom { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string TypeTableLibelle { get; set; } = string.Empty;

    [StringLength(120)]
    public string? NomClient { get; set; }

    public DateTime DateEmission { get; set; } = DateTime.Now;
    public DateTime HeureDebut { get; set; }
    public DateTime HeureFin { get; set; }
    public int DureeMinutes { get; set; }

    public decimal TarifHoraire { get; set; }
    public decimal DepenseMinimale { get; set; }
    public decimal MontantTemps { get; set; }
    public decimal MontantConsommations { get; set; }
    public decimal Ajustement { get; set; }
    public decimal Total { get; set; }

    [Required, StringLength(30)]
    public string ModePaiement { get; set; } = "Espèces";

    public Session? Session { get; set; }
    public Utilisateur? EncaisseePar { get; set; }

    [NotMapped]
    public TimeSpan DureeFacturee => TimeSpan.FromMinutes(DureeMinutes);

    [NotMapped]
    public decimal ConsoRetenue => Math.Max(MontantConsommations, DepenseMinimale);

    [NotMapped]
    public List<LigneCommande> LignesConsommations => Session?.LignesCommande ?? new List<LigneCommande>();
}
