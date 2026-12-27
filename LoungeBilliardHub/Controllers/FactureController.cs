using System.Text;
using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize]
public class FactureController : Controller
{
    private readonly LoungeDbContext _db;

    public FactureController(LoungeDbContext db)
    {
        _db = db;
    }

    // GET: /Facture (Historique des factures + analytique LINQ)
    public async Task<IActionResult> Index(DateTime? du, DateTime? au, string? modePaiement, string? recherche)
    {
        IQueryable<Facture> requete = from f in _db.Factures.Include(f => f.EncaisseePar)
                                      select f;

        if (du.HasValue)
            requete = requete.Where(f => f.DateEmission >= du.Value.Date);

        if (au.HasValue)
            requete = requete.Where(f => f.DateEmission < au.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(modePaiement))
            requete = requete.Where(f => f.ModePaiement == modePaiement);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var texte = recherche.Trim();
            requete = requete.Where(f =>
                f.NumeroFacture.Contains(texte) ||
                f.TableNom.Contains(texte) ||
                (f.NomClient != null && f.NomClient.Contains(texte)));
        }

        var factures = await requete.OrderByDescending(f => f.DateEmission).Take(200).ToListAsync();

        // Regroupement LINQ : CA par type d'espace
        var parType = await (from f in requete
                             group f by f.TypeTableLibelle into g
                             orderby g.Sum(x => x.Total) descending
                             select new StatTypeEspace
                             {
                                 Libelle = g.Key,
                                 NombreFactures = g.Count(),
                                 Total = g.Sum(x => x.Total)
                             }).ToListAsync();

        // Regroupement LINQ : CA par mode de paiement
        var parPaiement = await (from f in requete
                                 group f by f.ModePaiement into g
                                 orderby g.Sum(x => x.Total) descending
                                 select new StatPaiement
                                 {
                                     Mode = g.Key,
                                     Nombre = g.Count(),
                                     Total = g.Sum(x => x.Total)
                                 }).ToListAsync();

        // Regroupement LINQ : Top 5 articles vendus au bar
        var topProduits = await (from l in _db.LignesCommande
                                 group l by l.NomProduit into g
                                 orderby g.Sum(x => x.Quantite * x.PrixUnitaire) descending
                                 select new StatProduitVendu
                                 {
                                     Nom = g.Key,
                                     Quantite = g.Sum(x => x.Quantite),
                                     ChiffreAffaires = g.Sum(x => x.Quantite * x.PrixUnitaire)
                                 }).Take(5).ToListAsync();

        var model = new FacturesViewModel
        {
            Du = du,
            Au = au,
            ModePaiement = modePaiement,
            Recherche = recherche,
            Factures = factures,
            ChiffreAffaires = factures.Sum(f => f.Total),
            TotalTemps = factures.Sum(f => f.MontantTemps),
            TotalConsommations = factures.Sum(f => f.MontantConsommations),
            TotalAjustements = factures.Sum(f => f.Ajustement),
            ParType = parType,
            ParPaiement = parPaiement,
            TopProduits = topProduits
        };

        return View(model);
    }

    // GET: /Facture/Details/5 (redirection directe vers la vue reçu imprimable de la session)
    public async Task<IActionResult> Details(int id)
    {
        var facture = await _db.Factures.FirstOrDefaultAsync(f => f.Id == id);
        if (facture == null)
        {
            TempData["Error"] = "Facture introuvable.";
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction("Details", "Session", new { id = facture.SessionId });
    }

    // GET: /Facture/ExporterCsv
    public async Task<IActionResult> ExporterCsv(DateTime? du, DateTime? au, string? modePaiement)
    {
        IQueryable<Facture> requete = from f in _db.Factures select f;
        if (du.HasValue) requete = requete.Where(f => f.DateEmission >= du.Value.Date);
        if (au.HasValue) requete = requete.Where(f => f.DateEmission < au.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(modePaiement)) requete = requete.Where(f => f.ModePaiement == modePaiement);

        var factures = await requete.OrderByDescending(f => f.DateEmission).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Numero;Date;Table;Type;Client;DureeMin;TempsDH;ConsoDH;AjustementDH;TotalDH;Paiement");
        foreach (var f in factures)
        {
            sb.AppendLine($"{f.NumeroFacture};{f.DateEmission:yyyy-MM-dd HH:mm};{f.TableNom};{f.TypeTableLibelle};{f.NomClient};{f.DureeMinutes};{f.MontantTemps:F2};{f.MontantConsommations:F2};{f.Ajustement:F2};{f.Total:F2};{f.ModePaiement}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"factures-lounge-{DateTime.Now:yyyyMMdd}.csv");
    }
}

public class StatTypeEspace
{
    public string Libelle { get; set; } = string.Empty;
    public int NombreFactures { get; set; }
    public decimal Total { get; set; }
}

public class StatPaiement
{
    public string Mode { get; set; } = string.Empty;
    public int Nombre { get; set; }
    public decimal Total { get; set; }
}

public class StatProduitVendu
{
    public string Nom { get; set; } = string.Empty;
    public int Quantite { get; set; }
    public decimal ChiffreAffaires { get; set; }
}

public class FacturesViewModel
{
    public DateTime? Du { get; set; }
    public DateTime? Au { get; set; }
    public string? ModePaiement { get; set; }
    public string? Recherche { get; set; }
    public List<Facture> Factures { get; set; } = new();
    public decimal ChiffreAffaires { get; set; }
    public decimal TotalTemps { get; set; }
    public decimal TotalConsommations { get; set; }
    public decimal TotalAjustements { get; set; }
    public List<StatTypeEspace> ParType { get; set; } = new();
    public List<StatPaiement> ParPaiement { get; set; } = new();
    public List<StatProduitVendu> TopProduits { get; set; } = new();
}
