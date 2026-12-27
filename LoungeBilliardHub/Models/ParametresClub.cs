using System.ComponentModel.DataAnnotations;

namespace LoungeBilliardHub.Models;

public class ParametresClub
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du club est obligatoire.")]
    [StringLength(100)]
    public string NomClub { get; set; } = "Lounge & Billiard Hub";

    [StringLength(120)]
    public string SousTitre { get; set; } = "Club de Billard, Café & Loisirs";

    [StringLength(200)]
    public string Adresse { get; set; } = "Avenue Mohammed VI, Marrakech";

    [StringLength(40)]
    public string Telephone { get; set; } = "+212 5 24 00 00 00";

    [Required, StringLength(10)]
    public string Devise { get; set; } = "DH";

    [StringLength(200)]
    public string MessageRecu { get; set; } = "Merci de votre visite. À très bientôt.";
}
