using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize]
public class ProduitController : Controller
{
    private readonly LoungeDbContext _db;

    public ProduitController(LoungeDbContext db)
    {
        _db = db;
    }

    // GET: /Produit
    public async Task<IActionResult> Index(string? categorie, string? recherche)
    {
        IQueryable<Produit> query = from p in _db.Produits
                                    where p.EstActif
                                    select p;

        if (!string.IsNullOrWhiteSpace(categorie))
            query = query.Where(p => p.Categorie == categorie);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var texte = recherche.Trim();
            query = query.Where(p => p.Nom.Contains(texte) ||
                                     (p.Description != null && p.Description.Contains(texte)));
        }

        var produits = await query.OrderBy(p => p.Categorie).ThenBy(p => p.Nom).ToListAsync();

        ViewBag.Categories = await _db.Produits
            .Where(p => p.EstActif)
            .Select(p => p.Categorie)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
        ViewBag.CategorieSelectionnee = categorie;
        ViewBag.Recherche = recherche;
        ViewBag.StockCritiqueCount = produits.Count(p => p.QuantiteStock <= 5);

        return View(produits);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await ChargerCategoriesAsync();
        return View(new Produit());
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Produit produit)
    {
        if (produit.Prix <= 0)
            ModelState.AddModelError("Prix", "Le prix unitaire doit être supérieur à zéro.");

        if (produit.QuantiteStock < 0)
            ModelState.AddModelError("QuantiteStock", "La quantité en stock ne peut pas être négative (RG4).");

        if (ModelState.IsValid)
        {
            produit.Nom = produit.Nom.Trim();
            produit.Categorie = produit.Categorie.Trim();
            produit.Description = string.IsNullOrWhiteSpace(produit.Description) ? null : produit.Description.Trim();
            produit.EstActif = true;

            _db.Produits.Add(produit);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Le produit '{produit.Nom}' a été ajouté au catalogue SQL.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await ChargerCategoriesAsync();
        return View(produit);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var produit = await _db.Produits.FirstOrDefaultAsync(p => p.Id == id && p.EstActif);
        if (produit == null)
        {
            TempData["Error"] = "Produit introuvable.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await ChargerCategoriesAsync();
        return View(produit);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Produit produit)
    {
        if (id != produit.Id) return BadRequest();

        if (produit.Prix <= 0)
            ModelState.AddModelError("Prix", "Le prix unitaire doit être supérieur à zéro.");

        if (produit.QuantiteStock < 0)
            ModelState.AddModelError("QuantiteStock", "Le stock ne peut pas être négatif (RG4).");

        if (ModelState.IsValid)
        {
            var existant = await _db.Produits.FirstOrDefaultAsync(p => p.Id == id && p.EstActif);
            if (existant == null)
            {
                TempData["Error"] = "Produit introuvable.";
                return RedirectToAction(nameof(Index));
            }

            existant.Nom = produit.Nom.Trim();
            existant.Categorie = produit.Categorie.Trim();
            existant.Prix = produit.Prix;
            existant.QuantiteStock = produit.QuantiteStock;
            existant.Description = string.IsNullOrWhiteSpace(produit.Description) ? null : produit.Description.Trim();
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Le produit '{existant.Nom}' a été mis à jour.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await ChargerCategoriesAsync();
        return View(produit);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reapprovisionner(int id, int ajout = 10)
    {
        var produit = await _db.Produits.FirstOrDefaultAsync(p => p.Id == id && p.EstActif);
        if (produit == null)
        {
            TempData["Error"] = "Produit introuvable.";
            return RedirectToAction(nameof(Index));
        }

        if (ajout <= 0) ajout = 10;
        produit.QuantiteStock += ajout;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"+{ajout} unités ajoutées à '{produit.Nom}' (nouveau stock : {produit.QuantiteStock}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var produit = await _db.Produits.FirstOrDefaultAsync(p => p.Id == id);
        if (produit == null)
        {
            TempData["Error"] = "Produit introuvable.";
            return RedirectToAction(nameof(Index));
        }

        var utilise = await _db.LignesCommande.AnyAsync(l => l.ProduitId == id);
        if (utilise)
        {
            produit.EstActif = false;
            TempData["Info"] = $"'{produit.Nom}' a été archivé (présent dans l'historique des factures).";
        }
        else
        {
            _db.Produits.Remove(produit);
            TempData["Success"] = $"'{produit.Nom}' a été supprimé du catalogue.";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private Task<List<string>> ChargerCategoriesAsync() =>
        _db.Produits.Where(p => p.EstActif).Select(p => p.Categorie).Distinct().OrderBy(c => c).ToListAsync();
}
