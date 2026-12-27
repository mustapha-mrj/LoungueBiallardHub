using System.ComponentModel.DataAnnotations;

namespace LoungeBilliardHub.Models;

public class Produit
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du produit est obligatoire.")]
    [Display(Name = "Nom du produit")]
    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0.01, 10000.0, ErrorMessage = "Le prix doit être strictement supérieur à 0.")]
    [Display(Name = "Prix unitaire (DH)")]
    public decimal Prix { get; set; }

    [Required(ErrorMessage = "Le stock est obligatoire.")]
    [Range(0, 50000, ErrorMessage = "Le stock ne peut pas être négatif.")]
    [Display(Name = "Quantité en stock")]
    public int QuantiteStock { get; set; }

    [Required(ErrorMessage = "La catégorie est obligatoire.")]
    [StringLength(60)]
    [Display(Name = "Catégorie")]
    public string Categorie { get; set; } = "Boissons Fraîches";

    [StringLength(300)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    public bool EstActif { get; set; } = true;

    public List<LigneCommande> LignesCommande { get; set; } = new();
}
