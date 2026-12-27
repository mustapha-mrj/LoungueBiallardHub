using LoungeBilliardHub.Models;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Data;

public class LoungeDbContext : DbContext
{
    public LoungeDbContext(DbContextOptions<LoungeDbContext> options) : base(options) { }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<ParametresClub> ParametresClub => Set<ParametresClub>();
    public DbSet<Table> Tables => Set<Table>();
    public DbSet<Produit> Produits => Set<Produit>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<LigneCommande> LignesCommande => Set<LigneCommande>();
    public DbSet<Facture> Factures => Set<Facture>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Utilisateur>(e =>
        {
            e.Property(u => u.NomComplet).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.MotDePasseHash).IsRequired();
            e.Property(u => u.Role).HasConversion<int>().HasDefaultValue(RoleUtilisateur.Caissier);
            e.Property(u => u.EstActif).HasDefaultValue(true);
        });

        modelBuilder.Entity<ParametresClub>(e =>
        {
            e.Property(p => p.NomClub).HasMaxLength(100).IsRequired();
            e.Property(p => p.SousTitre).HasMaxLength(120);
            e.Property(p => p.Adresse).HasMaxLength(200);
            e.Property(p => p.Telephone).HasMaxLength(40);
            e.Property(p => p.Devise).HasMaxLength(10).HasDefaultValue("DH");
            e.Property(p => p.MessageRecu).HasMaxLength(200);
        });

        modelBuilder.Entity<Table>(e =>
        {
            e.Property(t => t.Nom).HasMaxLength(80).IsRequired();
            e.HasIndex(t => t.NumeroTable).IsUnique();
            e.Property(t => t.Type).HasConversion<int>();
            e.Property(t => t.TarifHoraire).HasPrecision(10, 2);
            e.Property(t => t.DepenseMinimale).HasPrecision(10, 2);
            e.Property(t => t.EstActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Produit>(e =>
        {
            e.Property(p => p.Nom).HasMaxLength(100).IsRequired();
            e.Property(p => p.Categorie).HasMaxLength(60).IsRequired();
            e.Property(p => p.Description).HasMaxLength(300);
            e.Property(p => p.Prix).HasPrecision(10, 2);
            e.Property(p => p.EstActif).HasDefaultValue(true);
        });

        modelBuilder.Entity<Session>(e =>
        {
            e.Property(s => s.NomClient).HasMaxLength(120);
            e.Property(s => s.Note).HasMaxLength(500);
            e.Property(s => s.TarifHoraireApplique).HasPrecision(10, 2);
            e.Property(s => s.DepenseMinimaleAppliquee).HasPrecision(10, 2);

            e.HasOne(s => s.Table)
                .WithMany(t => t.Sessions)
                .HasForeignKey(s => s.TableId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(s => s.Utilisateur)
                .WithMany(u => u.SessionsOuvertes)
                .HasForeignKey(s => s.UtilisateurId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<LigneCommande>(e =>
        {
            e.Property(l => l.NomProduit).HasMaxLength(120).IsRequired();
            e.Property(l => l.PrixUnitaire).HasPrecision(10, 2);

            e.HasOne(l => l.Session)
                .WithMany(s => s.LignesCommande)
                .HasForeignKey(l => l.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(l => l.Produit)
                .WithMany(p => p.LignesCommande)
                .HasForeignKey(l => l.ProduitId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Facture>(e =>
        {
            e.Property(f => f.NumeroFacture).HasMaxLength(40).IsRequired();
            e.HasIndex(f => f.NumeroFacture).IsUnique();
            e.HasIndex(f => f.SessionId).IsUnique();
            e.Property(f => f.TableNom).HasMaxLength(80).IsRequired();
            e.Property(f => f.TypeTableLibelle).HasMaxLength(60).IsRequired();
            e.Property(f => f.NomClient).HasMaxLength(120);
            e.Property(f => f.ModePaiement).HasMaxLength(30).IsRequired();
            e.Property(f => f.TarifHoraire).HasPrecision(10, 2);
            e.Property(f => f.DepenseMinimale).HasPrecision(10, 2);
            e.Property(f => f.MontantTemps).HasPrecision(10, 2);
            e.Property(f => f.MontantConsommations).HasPrecision(10, 2);
            e.Property(f => f.Ajustement).HasPrecision(10, 2);
            e.Property(f => f.Total).HasPrecision(10, 2);

            e.HasOne(f => f.Session)
                .WithOne(s => s.Facture)
                .HasForeignKey<Facture>(f => f.SessionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(f => f.EncaisseePar)
                .WithMany(u => u.FacturesEncaissees)
                .HasForeignKey(f => f.EncaisseeParId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
