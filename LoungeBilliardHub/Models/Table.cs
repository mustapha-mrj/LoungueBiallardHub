using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoungeBilliardHub.Models;

public class Table
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le numéro de table est obligatoire.")]
    [Range(1, 9999, ErrorMessage = "Le numéro doit être compris entre 1 et 9999.")]
    public int NumeroTable { get; set; }

    [Required(ErrorMessage = "Le nom de la table est obligatoire.")]
    [StringLength(80)]
    public string Nom { get; set; } = string.Empty;

    public TypeTable Type { get; set; }

    [Range(0, 5000, ErrorMessage = "Le tarif horaire ne peut pas être négatif.")]
    public decimal TarifHoraire { get; set; }

    [Range(0, 5000, ErrorMessage = "La dépense minimale ne peut pas être négative.")]
    public decimal DepenseMinimale { get; set; }

    public int PosX { get; set; }
    public int PosY { get; set; }

    [Range(1, 2, ErrorMessage = "L'étage doit être 1 ou 2.")]
    public int Etage { get; set; } = 1;

    public bool EstActive { get; set; } = true;

    public List<Session> Sessions { get; set; } = new();

    [NotMapped]
    public bool EstOccupee => Sessions.Any(s => s.HeureFin == null);

    [NotMapped]
    public string LibelleType => Type switch
    {
        TypeTable.Billard => "Table de Billard",
        TypeTable.Cafe => "Salon Café",
        TypeTable.Arcade => "Borne Arcade",
        TypeTable.Societe => "Jeux de Société",
        _ => Type.ToString()
    };
}
