using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize(Roles = "Admin")]
public class TableController : Controller
{
    private readonly LoungeDbContext _db;

    public TableController(LoungeDbContext db)
    {
        _db = db;
    }

    // GET: /Table
    public async Task<IActionResult> Index(int? etage, TypeTable? type)
    {
        IQueryable<Table> query = from t in _db.Tables.Include(t => t.Sessions)
                                  select t;

        if (etage.HasValue) query = query.Where(t => t.Etage == etage.Value);
        if (type.HasValue) query = query.Where(t => t.Type == type.Value);

        var tables = await query.OrderBy(t => t.Etage).ThenBy(t => t.NumeroTable).ToListAsync();

        ViewBag.EtageFiltre = etage;
        ViewBag.TypeFiltre = type;
        return View(tables);
    }

    public IActionResult Create()
    {
        return View(new Table { Etage = 1, Type = TypeTable.Billard, TarifHoraire = 40m, DepenseMinimale = 20m, EstActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Table table)
    {
        if (await _db.Tables.AnyAsync(t => t.NumeroTable == table.NumeroTable))
            ModelState.AddModelError("NumeroTable", "Ce numéro de table est déjà utilisé.");

        if (ModelState.IsValid)
        {
            table.Nom = table.Nom.Trim();
            _db.Tables.Add(table);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Table '{table.Nom}' ajoutée à la base SQL.";
            return RedirectToAction(nameof(Index));
        }

        return View(table);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var table = await _db.Tables.FirstOrDefaultAsync(t => t.Id == id);
        if (table == null)
        {
            TempData["Error"] = "Table introuvable.";
            return RedirectToAction(nameof(Index));
        }

        return View(table);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Table table)
    {
        if (id != table.Id) return BadRequest();

        if (await _db.Tables.AnyAsync(t => t.NumeroTable == table.NumeroTable && t.Id != id))
            ModelState.AddModelError("NumeroTable", "Ce numéro de table est déjà utilisé.");

        if (ModelState.IsValid)
        {
            var existante = await _db.Tables.FirstOrDefaultAsync(t => t.Id == id);
            if (existante == null)
            {
                TempData["Error"] = "Table introuvable.";
                return RedirectToAction(nameof(Index));
            }

            existante.NumeroTable = table.NumeroTable;
            existante.Nom = table.Nom.Trim();
            existante.Type = table.Type;
            existante.Etage = table.Etage;
            existante.TarifHoraire = table.TarifHoraire;
            existante.DepenseMinimale = table.DepenseMinimale;
            existante.EstActive = table.EstActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Table '{existante.Nom}' mise à jour.";
            return RedirectToAction(nameof(Index));
        }

        return View(table);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasculerMaintenance(int id)
    {
        var table = await _db.Tables.Include(t => t.Sessions).FirstOrDefaultAsync(t => t.Id == id);
        if (table == null)
        {
            TempData["Error"] = "Table introuvable.";
            return RedirectToAction(nameof(Index));
        }

        if (table.EstActive && table.EstOccupee)
        {
            TempData["Error"] = $"Impossible de mettre '{table.Nom}' en maintenance : une session est en cours.";
            return RedirectToAction(nameof(Index));
        }

        table.EstActive = !table.EstActive;
        await _db.SaveChangesAsync();

        TempData["Info"] = table.EstActive
            ? $"'{table.Nom}' est de nouveau en service."
            : $"'{table.Nom}' a été placée en maintenance.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Met à jour en lot les tarifs de toutes les tables d'un type donné (SQL UPDATE).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AppliquerTarifCategorie(TypeTable type, decimal tarifHoraire, decimal depenseMinimale)
    {
        if (tarifHoraire < 0 || depenseMinimale < 0)
        {
            TempData["Error"] = "Les montants ne peuvent pas être négatifs.";
            return RedirectToAction(nameof(Index));
        }

        var nb = await _db.Tables
            .Where(t => t.Type == type)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.TarifHoraire, tarifHoraire)
                .SetProperty(t => t.DepenseMinimale, depenseMinimale));

        TempData["Success"] = $"Tarifs appliqués à {nb} emplacement(s) de type {type} ({tarifHoraire:F2} DH/h · min {depenseMinimale:F2} DH).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var table = await _db.Tables.FirstOrDefaultAsync(t => t.Id == id);
        if (table == null) return RedirectToAction(nameof(Index));

        if (await _db.Sessions.AnyAsync(s => s.TableId == id))
        {
            TempData["Error"] = $"'{table.Nom}' possède un historique de sessions. Placez-la plutôt en maintenance.";
            return RedirectToAction(nameof(Index));
        }

        _db.Tables.Remove(table);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Table '{table.Nom}' supprimée.";
        return RedirectToAction(nameof(Index));
    }
}
