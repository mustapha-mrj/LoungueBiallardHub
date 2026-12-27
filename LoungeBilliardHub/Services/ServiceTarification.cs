using LoungeBilliardHub.Models;

namespace LoungeBilliardHub.Services;

public class ServiceTarification
{
    /// <summary>
    /// Calcule le montant du temps au prorata temporis, arrondi à la minute supérieure.
    /// Formule : (Minutes consommées / 60) * TarifHoraire
    /// </summary>
    public decimal CalculerMontantTemps(DateTime debut, DateTime? fin, decimal tarifHoraire)
    {
        if (tarifHoraire <= 0) return 0m;

        var dateFin = fin ?? DateTime.Now;
        var duree = dateFin - debut;
        var secondes = Math.Max(0, duree.TotalSeconds);

        if (secondes <= 0) return 0m;

        var minutesConsommees = (int)Math.Ceiling(secondes / 60.0);
        var montant = ((decimal)minutesConsommees / 60m) * tarifHoraire;

        return Math.Round(montant, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calcule l'ensemble des montants d'une session conformément à la règle du Minimum Spend.
    /// </summary>
    public (decimal MontantTemps, decimal ConsoReelle, decimal ConsoRetenue, decimal Ajustement, decimal TotalNet, int MinutesConsommees)
        CalculerTotauxSession(Session session, DateTime? heureFinPrevue = null)
    {
        var tarifHoraire = session.TarifHoraireApplique ?? session.Table?.TarifHoraire ?? 0m;
        var depenseMinimale = session.DepenseMinimaleAppliquee ?? session.Table?.DepenseMinimale ?? 0m;

        var dateFin = heureFinPrevue ?? session.HeureFin ?? DateTime.Now;
        var duree = dateFin - session.HeureDebut;
        var secondes = Math.Max(0, duree.TotalSeconds);
        var minutesConsommees = secondes > 0 ? (int)Math.Ceiling(secondes / 60.0) : 0;

        var montantTemps = CalculerMontantTemps(session.HeureDebut, dateFin, tarifHoraire);
        var consoReelle = session.LignesCommande.Sum(l => l.PrixUnitaire * l.Quantite);
        var consoRetenue = Math.Max(consoReelle, depenseMinimale);
        var ajustement = consoRetenue - consoReelle;
        var totalNet = montantTemps + consoRetenue;

        return (
            Math.Round(montantTemps, 2, MidpointRounding.AwayFromZero),
            Math.Round(consoReelle, 2, MidpointRounding.AwayFromZero),
            Math.Round(consoRetenue, 2, MidpointRounding.AwayFromZero),
            Math.Round(ajustement, 2, MidpointRounding.AwayFromZero),
            Math.Round(totalNet, 2, MidpointRounding.AwayFromZero),
            minutesConsommees
        );
    }

    /// <summary>
    /// Génère la Facture définitive à la clôture de la session (RG6).
    /// </summary>
    public Facture GenererFacture(
        Session session,
        DateTime heureFinServeur,
        string numeroFacture,
        string modePaiement = "Espèces",
        int? encaisseeParId = null)
    {
        session.HeureFin = heureFinServeur;

        var (montantTemps, consoReelle, _, ajustement, totalNet, minutes) = CalculerTotauxSession(session, heureFinServeur);
        var table = session.Table;

        return new Facture
        {
            SessionId = session.Id,
            EncaisseeParId = encaisseeParId,
            NumeroFacture = numeroFacture,
            NumeroTable = table?.NumeroTable ?? session.TableId,
            TableNom = table?.Nom ?? $"Table {session.TableId}",
            TypeTableLibelle = table?.LibelleType ?? "Table",
            NomClient = string.IsNullOrWhiteSpace(session.NomClient) ? "Client Lounge" : session.NomClient,
            DateEmission = heureFinServeur,
            HeureDebut = session.HeureDebut,
            HeureFin = heureFinServeur,
            DureeMinutes = minutes,
            TarifHoraire = session.TarifHoraireApplique ?? table?.TarifHoraire ?? 0m,
            DepenseMinimale = session.DepenseMinimaleAppliquee ?? table?.DepenseMinimale ?? 0m,
            MontantTemps = montantTemps,
            MontantConsommations = consoReelle,
            Ajustement = ajustement,
            Total = totalNet,
            ModePaiement = string.IsNullOrWhiteSpace(modePaiement) ? "Espèces" : modePaiement
        };
    }
}
