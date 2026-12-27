using System.Diagnostics;
using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using LoungeBilliardHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly LoungeDbContext _db;
    private readonly ServiceTarification _tarification;

    public DashboardController(LoungeDbContext db, ServiceTarification tarification)
    {
        _db = db;
        _tarification = tarification;
    }

    // Plan 2D en Grille (Supervision rapide par étage)
    public async Task<IActionResult> Index(int etage = 1, string? type = null)
    {
        await ChargerCaisseDuJourAsync();
        ViewBag.EtageActif = etage;
        ViewBag.TypeFiltre = type;

        // Requête LINQ : tables actives de l'étage sélectionné
        IQueryable<Table> requete = from t in _db.Tables.Include(t => t.Sessions)
                                    where t.Etage == etage
                                    select t;

        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<TypeTable>(type, true, out var typeEnum))
        {
            requete = requete.Where(t => t.Type == typeEnum);
        }

        var tables = await requete.OrderBy(t => t.NumeroTable).ToListAsync();
        var tableIds = tables.Select(t => t.Id).ToList();

        var sessionsActives = await (from s in _db.Sessions
                                         .Include(s => s.Table)
                                         .Include(s => s.LignesCommande)
                                     where s.HeureFin == null && tableIds.Contains(s.TableId)
                                     select s).ToListAsync();

        decimal enCoursEstime = 0;
        foreach (var s in sessionsActives)
        {
            var totaux = _tarification.CalculerTotauxSession(s);
            enCoursEstime += totaux.TotalNet;
        }

        var aujourdhui = DateTime.Today;
        var model = new DashboardViewModel
        {
            Etage = etage,
            Tables = tables,
            SessionsActives = sessionsActives,
            TotalTables = tables.Count(t => t.EstActive),
            TablesOccupees = tables.Count(t => t.EstActive && t.EstOccupee),
            TablesLibres = tables.Count(t => t.EstActive && !t.EstOccupee),
            TablesMaintenance = tables.Count(t => !t.EstActive),
            MontantEnCours = enCoursEstime,
            NombreFacturesJour = await _db.Factures.CountAsync(f => f.DateEmission >= aujourdhui),
            ProduitsDisponibles = await _db.Produits.Where(p => p.EstActif && p.QuantiteStock > 0).OrderBy(p => p.Nom).ToListAsync()
        };

        return View(model);
    }

    // Plan Réel 2D Architectural (SVG interactif - page d'accueil)
    [Route("")]
    [Route("plan-reel")]
    [Route("dashboard/planreel")]
    public async Task<IActionResult> PlanReel(int etage = 1)
    {
        await ChargerCaisseDuJourAsync();
        ViewBag.EtageActif = etage;

        var tablesEtage1 = await (from t in _db.Tables.Include(t => t.Sessions)
                                  where t.Etage == 1
                                  orderby t.NumeroTable
                                  select t).ToListAsync();

        var tablesEtage2 = await (from t in _db.Tables.Include(t => t.Sessions)
                                  where t.Etage == 2
                                  orderby t.NumeroTable
                                  select t).ToListAsync();

        var sessionsActives = await (from s in _db.Sessions
                                         .Include(s => s.Table)
                                         .Include(s => s.LignesCommande)
                                     where s.HeureFin == null
                                     select s).ToListAsync();

        var model = new PlanReelViewModel
        {
            EtageActif = etage,
            TablesEtage1 = tablesEtage1,
            TablesEtage2 = tablesEtage2,
            SessionsActives = sessionsActives,
            ProduitsDisponibles = await _db.Produits.Where(p => p.EstActif && p.QuantiteStock > 0).OrderBy(p => p.Nom).ToListAsync()
        };

        return View(model);
    }

    private async Task ChargerCaisseDuJourAsync()
    {
        var debutJour = DateTime.Today;
        ViewBag.CaisseDuJour = await _db.Factures
            .Where(f => f.DateEmission >= debutJour)
            .SumAsync(f => (decimal?)f.Total) ?? 0m;
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

public class DashboardViewModel
{
    public int Etage { get; set; } = 1;
    public List<Table> Tables { get; set; } = new();
    public List<Session> SessionsActives { get; set; } = new();
    public int TotalTables { get; set; }
    public int TablesOccupees { get; set; }
    public int TablesLibres { get; set; }
    public int TablesMaintenance { get; set; }
    public decimal MontantEnCours { get; set; }
    public int NombreFacturesJour { get; set; }
    public List<Produit> ProduitsDisponibles { get; set; } = new();
}

public class PlanReelViewModel
{
    public int EtageActif { get; set; } = 1;
    public List<Table> TablesEtage1 { get; set; } = new();
    public List<Table> TablesEtage2 { get; set; } = new();
    public List<Session> SessionsActives { get; set; } = new();
    public List<Produit> ProduitsDisponibles { get; set; } = new();

    public int TotalTablesEtage1 => TablesEtage1.Count(t => t.EstActive);
    public int OccupeesEtage1 => TablesEtage1.Count(t => t.EstActive && t.EstOccupee);

    public int TotalTablesEtage2 => TablesEtage2.Count(t => t.EstActive);
    public int OccupeesEtage2 => TablesEtage2.Count(t => t.EstActive && t.EstOccupee);
}
