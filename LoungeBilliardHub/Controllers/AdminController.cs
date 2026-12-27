using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using LoungeBilliardHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly LoungeDbContext _db;
    private readonly PasswordHasher<Utilisateur> _hasher = new();

    public AdminController(LoungeDbContext db)
    {
        _db = db;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        var club = await _db.ParametresClub.FirstOrDefaultAsync() ?? new ParametresClub();

        var utilisateurs = await (from u in _db.Utilisateurs
                                  orderby u.Role descending, u.DateCreation descending
                                  select new AdminUtilisateurRow
                                  {
                                      Id = u.Id,
                                      NomComplet = u.NomComplet,
                                      Email = u.Email,
                                      Role = u.Role,
                                      EstActif = u.EstActif,
                                      DateCreation = u.DateCreation,
                                      DerniereConnexion = u.DerniereConnexion,
                                      SessionsOuvertes = u.SessionsOuvertes.Count(),
                                      FacturesEncaissees = u.FacturesEncaissees.Count(),
                                      TotalEncaisse = u.FacturesEncaissees.Sum(f => (decimal?)f.Total) ?? 0m
                                  }).ToListAsync();

        var model = new AdminDashboardViewModel
        {
            Club = club,
            Utilisateurs = utilisateurs,
            TotalTables = await _db.Tables.CountAsync(),
            TablesActives = await _db.Tables.CountAsync(t => t.EstActive),
            TotalProduits = await _db.Produits.CountAsync(p => p.EstActif),
            TotalFactures = await _db.Factures.CountAsync(),
            ChiffreAffairesTotal = await _db.Factures.SumAsync(f => (decimal?)f.Total) ?? 0m,
            SessionsEnCours = await _db.Sessions.CountAsync(s => s.HeureFin == null)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerUtilisateur(string nomComplet, string email, string motDePasse, RoleUtilisateur role)
    {
        if (string.IsNullOrWhiteSpace(nomComplet) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 6)
        {
            TempData["Error"] = "Veuillez remplir tous les champs (mot de passe : 6 caractères minimum).";
            return RedirectToAction(nameof(Index));
        }

        var emailNormalise = email.Trim().ToLowerInvariant();
        if (await _db.Utilisateurs.AnyAsync(u => u.Email == emailNormalise))
        {
            TempData["Error"] = "Cet email est déjà attribué à un compte.";
            return RedirectToAction(nameof(Index));
        }

        var utilisateur = new Utilisateur
        {
            NomComplet = nomComplet.Trim(),
            Email = emailNormalise,
            Role = role,
            EstActif = true,
            DateCreation = DateTime.Now
        };
        utilisateur.MotDePasseHash = _hasher.HashPassword(utilisateur, motDePasse);

        _db.Utilisateurs.Add(utilisateur);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Compte '{utilisateur.NomComplet}' ({utilisateur.Role}) créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerRole(int id, RoleUtilisateur role)
    {
        if (id == User.UtilisateurId() && role != RoleUtilisateur.Admin)
        {
            TempData["Error"] = "Vous ne pouvez pas retirer votre propre rôle administrateur.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return RedirectToAction(nameof(Index));

        user.Role = role;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Rôle de '{user.NomComplet}' mis à jour : {role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasculerStatut(int id)
    {
        if (id == User.UtilisateurId())
        {
            TempData["Error"] = "Vous ne pouvez pas suspendre votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return RedirectToAction(nameof(Index));

        user.EstActif = !user.EstActif;
        await _db.SaveChangesAsync();

        TempData["Info"] = user.EstActif
            ? $"Le compte '{user.NomComplet}' a été réactivé."
            : $"Le compte '{user.NomComplet}' a été suspendu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerUtilisateur(int id)
    {
        if (id == User.UtilisateurId())
        {
            TempData["Error"] = "Vous ne pouvez pas supprimer votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return RedirectToAction(nameof(Index));

        _db.Utilisateurs.Remove(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Le compte '{user.NomComplet}' a été supprimé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnregistrerParametres(ParametresClub model)
    {
        if (string.IsNullOrWhiteSpace(model.NomClub))
        {
            TempData["Error"] = "Le nom du club est obligatoire.";
            return RedirectToAction(nameof(Index));
        }

        var club = await _db.ParametresClub.FirstOrDefaultAsync();
        if (club == null)
        {
            club = new ParametresClub();
            _db.ParametresClub.Add(club);
        }

        club.NomClub = model.NomClub.Trim();
        club.SousTitre = model.SousTitre?.Trim() ?? string.Empty;
        club.Adresse = model.Adresse?.Trim() ?? string.Empty;
        club.Telephone = model.Telephone?.Trim() ?? string.Empty;
        club.Devise = string.IsNullOrWhiteSpace(model.Devise) ? "DH" : model.Devise.Trim();
        club.MessageRecu = model.MessageRecu?.Trim() ?? string.Empty;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Paramètres du club enregistrés dans la base SQL.";
        return RedirectToAction(nameof(Index));
    }
}

public class AdminUtilisateurRow
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public RoleUtilisateur Role { get; set; }
    public bool EstActif { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DerniereConnexion { get; set; }
    public int SessionsOuvertes { get; set; }
    public int FacturesEncaissees { get; set; }
    public decimal TotalEncaisse { get; set; }
}

public class AdminDashboardViewModel
{
    public ParametresClub Club { get; set; } = new();
    public List<AdminUtilisateurRow> Utilisateurs { get; set; } = new();
    public int TotalTables { get; set; }
    public int TablesActives { get; set; }
    public int TotalProduits { get; set; }
    public int TotalFactures { get; set; }
    public decimal ChiffreAffairesTotal { get; set; }
    public int SessionsEnCours { get; set; }
}
