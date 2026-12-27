using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoungeBilliardHub.Models;

public class LigneCommande
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public int? ProduitId { get; set; }

    [Required, StringLength(120)]
    public string NomProduit { get; set; } = string.Empty;

    [Range(1, 500)]
    public int Quantite { get; set; }

    public decimal PrixUnitaire { get; set; }
    public DateTime DateAjout { get; set; } = DateTime.Now;

    public Session? Session { get; set; }
    public Produit? Produit { get; set; }

    [NotMapped]
    public decimal Total => PrixUnitaire * Quantite;
}
