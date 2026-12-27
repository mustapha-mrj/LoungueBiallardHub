using System.Security.Claims;
using LoungeBilliardHub.Data;
using LoungeBilliardHub.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Controllers;

public class AuthController : Controller
{
    private readonly LoungeDbContext _db;
    private readonly PasswordHasher<Utilisateur> _hasher = new();

    public AuthController(LoungeDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null, string? mode = "admin")
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("PlanReel", "Dashboard");

        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Mode = string.Equals(mode, "staff", StringComparison.OrdinalIgnoreCase) ? "staff" : "admin";
        ViewBag.Club = await _db.ParametresClub.FirstOrDefaultAsync() ?? new ParametresClub();
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string motDePasse, string mode = "admin", string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Mode = mode;
        ViewBag.Club = await _db.ParametresClub.FirstOrDefaultAsync() ?? new ParametresClub();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
        {
            ViewBag.Erreur = "Veuillez saisir votre email et votre mot de passe.";
            return View();
        }

        var emailNormalise = email.Trim().ToLowerInvariant();

        // Requête LINQ : recherche de l'utilisateur par email
        var utilisateur = await (from u in _db.Utilisateurs
                                 where u.Email == emailNormalise
                                 select u).FirstOrDefaultAsync();

        if (utilisateur == null ||
            _hasher.VerifyHashedPassword(utilisateur, utilisateur.MotDePasseHash, motDePasse) == PasswordVerificationResult.Failed)
        {
            ViewBag.Erreur = "Email ou mot de passe incorrect.";
            return View();
        }

        if (!utilisateur.EstActif)
        {
            ViewBag.Erreur = "Ce compte a été suspendu par un administrateur.";
            return View();
        }

        if (mode == "admin" && utilisateur.Role != RoleUtilisateur.Admin)
        {
            ViewBag.Erreur = "Accès réservé aux administrateurs. Utilisez l'onglet Personnel.";
            return View();
        }

        utilisateur.DerniereConnexion = DateTime.Now;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, utilisateur.Id.ToString()),
            new(ClaimTypes.Name, utilisateur.NomComplet),
            new(ClaimTypes.Email, utilisateur.Email),
            new(ClaimTypes.Role, utilisateur.Role.ToString())
        };

        var identite = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identite),
            new AuthenticationProperties { IsPersistent = true });

        TempData["Success"] = $"Bienvenue, {utilisateur.NomComplet} ({utilisateur.Role}).";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("PlanReel", "Dashboard");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Info"] = "Vous avez été déconnecté.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccesRefuse()
    {
        return View();
    }
}
