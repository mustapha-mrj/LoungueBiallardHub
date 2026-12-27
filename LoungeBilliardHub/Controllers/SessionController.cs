using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using LoungeBilliardHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize]
public class SessionController : Controller
{
    private readonly LoungeDbContext _db;
    private readonly ServiceTarification _tarification;

    public SessionController(LoungeDbContext db, ServiceTarification tarification)
    {
        _db = db;
        _tarification = tarification;
    }

    // GET: /session/details/{id}
    [HttpGet]
    [Route("session/details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var session = await _db.Sessions
            .Include(s => s.Table)
            .Include(s => s.Utilisateur)
            .Include(s => s.LignesCommande.OrderBy(l => l.DateAjout))
            .Include(s => s.Facture)
                .ThenInclude(f => f!.EncaisseePar)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            TempData["Error"] = "Session introuvable.";
            return RedirectToAction("PlanReel", "Dashboard");
        }

        var calcul = _tarification.CalculerTotauxSession(session);
        var produitsDisponibles = await (from p in _db.Produits
                                         where p.EstActif && p.QuantiteStock > 0
                                         orderby p.Categorie, p.Nom
                                         select p).ToListAsync();

        var club = await _db.ParametresClub.FirstOrDefaultAsync() ?? new ParametresClub();

        var model = new SessionDetailsViewModel
        {
            Session = session,
            Club = club,
            MontantTemps = calcul.MontantTemps,
            ConsommationReelle = calcul.ConsoReelle,
            ConsommationRetenue = calcul.ConsoRetenue,
            Ajustement = calcul.Ajustement,
            TotalNet = calcul.TotalNet,
            MinutesConsommees = calcul.MinutesConsommees,
            ProduitsDisponibles = produitsDisponibles
        };

        return View(model);
    }

    // POST: /session/demarrer
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("session/demarrer")]
    public async Task<IActionResult> Demarrer(int tableId, string? nomClient, string? note)
    {
        var table = await _db.Tables.FirstOrDefaultAsync(t => t.Id == tableId);
        if (table == null)
        {
            TempData["Error"] = "La table sélectionnée n'existe pas.";
            return RedirectToAction("PlanReel", "Dashboard");
        }

        if (!table.EstActive)
        {
            TempData["Error"] = $"La table '{table.Nom}' est actuellement en maintenance.";
            return RedirectToAction("PlanReel", "Dashboard", new { etage = table.Etage });
        }

        // RG1 : Une table ne peut avoir qu'une seule session ouverte à la fois
        var occupee = await _db.Sessions.AnyAsync(s => s.TableId == tableId && s.HeureFin == null);
        if (occupee)
        {
            TempData["Error"] = $"La table '{table.Nom}' est déjà occupée par une session en cours.";
            return RedirectToAction("PlanReel", "Dashboard", new { etage = table.Etage });
        }

        var nouvelleSession = new Session
        {
            TableId = table.Id,
            UtilisateurId = User.UtilisateurId(),
            NomClient = string.IsNullOrWhiteSpace(nomClient) ? "Client Salle" : nomClient.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            HeureDebut = DateTime.Now,
            TarifHoraireApplique = table.TarifHoraire,
            DepenseMinimaleAppliquee = table.DepenseMinimale
        };

        _db.Sessions.Add(nouvelleSession);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Session démarrée sur {table.Nom} ({nouvelleSession.HeureDebut:HH:mm}).";
        return RedirectToAction("Details", new { id = nouvelleSession.Id });
    }

    // POST: /session/ajouterconsommation
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("session/ajouterconsommation")]
    public async Task<IActionResult> AjouterConsommation(int sessionId, int produitId, int quantite = 1)
    {
        var session = await _db.Sessions
            .Include(s => s.LignesCommande)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        // RG5 : Une consommation ne peut être ajoutée qu'à une session ouverte
        if (session == null || session.HeureFin != null)
        {
            TempData["Error"] = "Impossible d'ajouter une consommation : session introuvable ou clôturée.";
            return RedirectToAction("PlanReel", "Dashboard");
        }

        var produit = await _db.Produits.FirstOrDefaultAsync(p => p.Id == produitId && p.EstActif);
        if (produit == null)
        {
            TempData["Error"] = "Produit sélectionné inexistant.";
            return RedirectToAction("Details", new { id = sessionId });
        }

        if (quantite <= 0)
        {
            TempData["Error"] = "La quantité doit être supérieure à zéro.";
            return RedirectToAction("Details", new { id = sessionId });
        }

        // RG4 : Le stock ne peut jamais devenir négatif
        if (produit.QuantiteStock < quantite)
        {
            TempData["Error"] = $"Stock insuffisant pour '{produit.Nom}' (disponible : {produit.QuantiteStock}).";
            return RedirectToAction("Details", new { id = sessionId });
        }

        produit.QuantiteStock -= quantite;

        var existante = session.LignesCommande.FirstOrDefault(l => l.ProduitId == produitId);
        if (existante != null)
        {
            existante.Quantite += quantite;
        }
        else
        {
            _db.LignesCommande.Add(new LigneCommande
            {
                SessionId = session.Id,
                ProduitId = produit.Id,
                NomProduit = produit.Nom,
                Quantite = quantite,
                PrixUnitaire = produit.Prix,
                DateAjout = DateTime.Now
            });
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = $"{quantite}x '{produit.Nom}' ajouté(s) à la note.";
        return RedirectToAction("Details", new { id = sessionId });
    }

    // POST: /session/retirerconsommation
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("session/retirerconsommation")]
    public async Task<IActionResult> RetirerConsommation(int sessionId, int ligneId)
    {
        var session = await _db.Sessions
            .Include(s => s.LignesCommande)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null || session.HeureFin != null)
        {
            TempData["Error"] = "Impossible de modifier une session clôturée.";
            return RedirectToAction("Details", new { id = sessionId });
        }

        var ligne = session.LignesCommande.FirstOrDefault(l => l.Id == ligneId);
        if (ligne == null)
        {
            TempData["Error"] = "Ligne de commande introuvable.";
            return RedirectToAction("Details", new { id = sessionId });
        }

        // Restitution automatique du stock
        if (ligne.ProduitId.HasValue)
        {
            var produit = await _db.Produits.FirstOrDefaultAsync(p => p.Id == ligne.ProduitId.Value);
            if (produit != null) produit.QuantiteStock += ligne.Quantite;
        }

        _db.LignesCommande.Remove(ligne);
        await _db.SaveChangesAsync();

        TempData["Info"] = $"'{ligne.NomProduit}' retiré de la note (stock restitué).";
        return RedirectToAction("Details", new { id = sessionId });
    }

    // POST: /session/cloturer/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("session/cloturer/{id:int}")]
    public async Task<IActionResult> Cloturer(int id, string modePaiement = "Espèces")
    {
        var session = await _db.Sessions
            .Include(s => s.Table)
            .Include(s => s.LignesCommande)
            .Include(s => s.Facture)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
        {
            TempData["Error"] = "Session introuvable.";
            return RedirectToAction("PlanReel", "Dashboard");
        }

        // RG6 : Une facture émise n'est plus modifiable
        if (session.HeureFin != null && session.Facture != null)
        {
            TempData["Info"] = "Cette session a déjà été clôturée.";
            return RedirectToAction("Details", new { id = session.Id });
        }

        var heureFinServeur = DateTime.Now;
        var debutJour = heureFinServeur.Date;
        var countJour = await _db.Factures.CountAsync(f => f.DateEmission >= debutJour);
        var numeroFacture = $"FAC-{heureFinServeur:yyyyMMdd}-{countJour + 1:D4}";

        var modesValides = new[] { "Espèces", "Carte bancaire", "Virement" };
        var mode = modesValides.Contains(modePaiement) ? modePaiement : "Espèces";

        var facture = _tarification.GenererFacture(session, heureFinServeur, numeroFacture, mode, User.UtilisateurId());
        _db.Factures.Add(facture);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Session clôturée. Facture {facture.NumeroFacture} émise ({facture.Total:F2} DH · {facture.ModePaiement}).";
        return RedirectToAction("Details", new { id = session.Id });
    }

    // GET: /session/getlivestatus/{id}
    [HttpGet]
    [Route("session/getlivestatus/{id:int}")]
    public async Task<IActionResult> GetLiveStatus(int id)
    {
        var session = await _db.Sessions
            .Include(s => s.Table)
            .Include(s => s.LignesCommande)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null) return NotFound();

        var totaux = _tarification.CalculerTotauxSession(session);
        var duree = session.DureeActuelle;

        return Json(new
        {
            sessionId = session.Id,
            estTerminee = session.EstTerminee,
            secondesTotales = (long)duree.TotalSeconds,
            dureeFormatee = $"{(int)duree.TotalHours:D2}:{duree.Minutes:D2}:{duree.Seconds:D2}",
            montantTemps = totaux.MontantTemps,
            consoReelle = totaux.ConsoReelle,
            consoRetenue = totaux.ConsoRetenue,
            ajustement = totaux.Ajustement,
            totalNet = totaux.TotalNet
        });
    }
}

public class SessionDetailsViewModel
{
    public Session Session { get; set; } = default!;
    public ParametresClub Club { get; set; } = new();
    public decimal MontantTemps { get; set; }
    public decimal ConsommationReelle { get; set; }
    public decimal ConsommationRetenue { get; set; }
    public decimal Ajustement { get; set; }
    public decimal TotalNet { get; set; }
    public int MinutesConsommees { get; set; }
    public List<Produit> ProduitsDisponibles { get; set; } = new();
}
