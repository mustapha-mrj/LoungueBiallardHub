using LoungeBilliardHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LoungeBilliardHub.Data;

/// <summary>Applique les migrations SQL Server et initialise les données de démonstration si la base est vide.</summary>
public static class DbSeeder
{
    public const string EmailAdmin = "admin@lounge.ma";
    public const string MotDePasseAdmin = "admin123";
    public const string EmailCaissier = "caissier@lounge.ma";
    public const string MotDePasseCaissier = "caissier123";

    public static async Task InitialiserAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LoungeDbContext>();
        await db.Database.MigrateAsync();

        // 1. Paramètres du club
        if (!await db.ParametresClub.AnyAsync())
        {
            db.ParametresClub.Add(new ParametresClub());
            await db.SaveChangesAsync();
        }

        // 2. Utilisateurs (Admin & Caissier par défaut)
        var hasher = new PasswordHasher<Utilisateur>();
        Utilisateur? admin = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Role == RoleUtilisateur.Admin);
        if (admin == null)
        {
            admin = new Utilisateur
            {
                NomComplet = "Administrateur",
                Email = EmailAdmin,
                Role = RoleUtilisateur.Admin,
                EstActif = true,
                DateCreation = DateTime.Now
            };
            admin.MotDePasseHash = hasher.HashPassword(admin, MotDePasseAdmin);
            db.Utilisateurs.Add(admin);
            await db.SaveChangesAsync();
        }

        if (!await db.Utilisateurs.AnyAsync(u => u.Email == EmailCaissier))
        {
            var caissier = new Utilisateur
            {
                NomComplet = "Karim Benali",
                Email = EmailCaissier,
                Role = RoleUtilisateur.Caissier,
                EstActif = true,
                DateCreation = DateTime.Now
            };
            caissier.MotDePasseHash = hasher.HashPassword(caissier, MotDePasseCaissier);
            db.Utilisateurs.Add(caissier);
            await db.SaveChangesAsync();
        }

        // 3. Produits du bar
        if (!await db.Produits.AnyAsync())
        {
            db.Produits.AddRange(new List<Produit>
            {
                new() { Nom = "Café Expresso", Prix = 12.00m, QuantiteStock = 85, Categorie = "Boissons Chaudes", Description = "Expresso 100% Arabica torréfié" },
                new() { Nom = "Thé à la Menthe Fraîche", Prix = 12.00m, QuantiteStock = 60, Categorie = "Boissons Chaudes", Description = "Thé vert traditionnel marocain" },
                new() { Nom = "Cappuccino Doux", Prix = 18.00m, QuantiteStock = 45, Categorie = "Boissons Chaudes", Description = "Café au lait mousseux velouté" },
                new() { Nom = "Soda Canette 33cl", Prix = 12.00m, QuantiteStock = 120, Categorie = "Boissons Fraîches", Description = "Coca-Cola, Fanta, Sprite ou Schweppes" },
                new() { Nom = "Eau Minérale 50cl", Prix = 8.00m, QuantiteStock = 140, Categorie = "Boissons Fraîches", Description = "Bouteille d'eau de source fraîche" },
                new() { Nom = "Jus d'Orange Pressé", Prix = 20.00m, QuantiteStock = 35, Categorie = "Boissons Fraîches", Description = "Oranges fraîches pressées minute" },
                new() { Nom = "Red Bull Energy 250ml", Prix = 30.00m, QuantiteStock = 40, Categorie = "Boissons Fraîches", Description = "Boisson énergisante fraîche" },
                new() { Nom = "Smoothie Fruits Rouges", Prix = 25.00m, QuantiteStock = 25, Categorie = "Boissons Fraîches", Description = "Fraises, framboises et banane" },
                new() { Nom = "Panini Poulet Fromage", Prix = 28.00m, QuantiteStock = 20, Categorie = "Snacks Salés", Description = "Pain artisanal chaud, dinde fumée et gouda" },
                new() { Nom = "Nachos & Sauce Cheddar", Prix = 25.00m, QuantiteStock = 30, Categorie = "Snacks Salés", Description = "Tortillas croustillantes et cheddar chaud" },
                new() { Nom = "Chips Pringles", Prix = 15.00m, QuantiteStock = 50, Categorie = "Snacks Salés", Description = "Original ou Sour Cream" },
                new() { Nom = "Crêpe Chocolat Amandes", Prix = 22.00m, QuantiteStock = 18, Categorie = "Desserts", Description = "Chocolat noisette et amandes effilées" },
                new() { Nom = "Gaufre Sucre & Caramel", Prix = 20.00m, QuantiteStock = 15, Categorie = "Desserts", Description = "Gaufre croustillante chaude" }
            });
            await db.SaveChangesAsync();
        }

        // 4. Tables (Étage 1 : 12 Billards + 20 Cafés | Étage 2 : 8 Arcades + 8 Jeux de Société)
        if (!await db.Tables.AnyAsync())
        {
            var tables = new List<Table>();

            for (int i = 1; i <= 12; i++)
            {
                tables.Add(new Table
                {
                    NumeroTable = i,
                    Nom = $"Billard {i:D2}",
                    Type = TypeTable.Billard,
                    TarifHoraire = 40.00m,
                    DepenseMinimale = 20.00m,
                    Etage = 1,
                    PosX = ((i - 1) % 4) + 2,
                    PosY = ((i - 1) / 4) + 2
                });
            }

            for (int i = 1; i <= 20; i++)
            {
                int posX = (i <= 6) ? 1 : (i <= 10 ? 6 : (i <= 15 ? (i - 10) : (i - 14)));
                int posY = (i <= 6) ? i : (i <= 10 ? (i - 5) : (i <= 15 ? 1 : 5));
                tables.Add(new Table
                {
                    NumeroTable = 100 + i,
                    Nom = $"Café {i:D2}",
                    Type = TypeTable.Cafe,
                    TarifHoraire = 0.00m,
                    DepenseMinimale = 0.00m,
                    Etage = 1,
                    PosX = posX,
                    PosY = posY
                });
            }

            var arcades = new[]
            {
                "Street Fighter II", "Pac-Man Retro", "Tekken 7", "Mortal Kombat",
                "Flippers Pinball", "Sega Rally Racer", "Space Invaders", "Air Hockey Arcade"
            };
            for (int i = 0; i < arcades.Length; i++)
            {
                tables.Add(new Table
                {
                    NumeroTable = 201 + i,
                    Nom = arcades[i],
                    Type = TypeTable.Arcade,
                    TarifHoraire = 30.00m,
                    DepenseMinimale = 10.00m,
                    Etage = 2,
                    PosX = (i % 4) + 1,
                    PosY = (i / 4) + 1
                });
            }

            var jeuxSociete = new[]
            {
                "Table Échecs & Dames", "Salon Catan & Stratégie", "Table Monopoly Lounge", "Table Scrabble & Mots",
                "Table Loups-Garous", "Table Poker & Cartes", "Table 7 Wonders", "Table Carcassonne"
            };
            for (int i = 0; i < jeuxSociete.Length; i++)
            {
                tables.Add(new Table
                {
                    NumeroTable = 301 + i,
                    Nom = jeuxSociete[i],
                    Type = TypeTable.Societe,
                    TarifHoraire = 25.00m,
                    DepenseMinimale = 15.00m,
                    Etage = 2,
                    PosX = (i % 4) + 1,
                    PosY = (i / 4) + 3
                });
            }

            db.Tables.AddRange(tables);
            await db.SaveChangesAsync();
        }

        // 5. Sessions de démonstration et factures initiales
        if (!await db.Sessions.AnyAsync())
        {
            var billard1 = await db.Tables.FirstAsync(t => t.NumeroTable == 1);
            var billard2 = await db.Tables.FirstAsync(t => t.NumeroTable == 2);
            var billard4 = await db.Tables.FirstAsync(t => t.NumeroTable == 4);
            var cafe2 = await db.Tables.FirstAsync(t => t.NumeroTable == 102);
            var arcade1 = await db.Tables.FirstAsync(t => t.NumeroTable == 201);

            var soda = await db.Produits.FirstAsync(p => p.Nom.Contains("Soda"));
            var the = await db.Produits.FirstAsync(p => p.Nom.Contains("Thé"));
            var jus = await db.Produits.FirstAsync(p => p.Nom.Contains("Jus"));
            var cafe = await db.Produits.FirstAsync(p => p.Nom.Contains("Expresso"));
            var crepe = await db.Produits.FirstAsync(p => p.Nom.Contains("Crêpe"));
            var redbull = await db.Produits.FirstAsync(p => p.Nom.Contains("Red Bull"));

            var now = DateTime.Now;

            var s1 = new Session
            {
                TableId = billard1.Id,
                UtilisateurId = admin.Id,
                HeureDebut = now.AddMinutes(-48),
                TarifHoraireApplique = billard1.TarifHoraire,
                DepenseMinimaleAppliquee = billard1.DepenseMinimale,
                NomClient = "Yassine Mansouri",
                Note = "Match amical 8-pool",
                LignesCommande = new List<LigneCommande>
                {
                    new() { ProduitId = soda.Id, NomProduit = soda.Nom, Quantite = 1, PrixUnitaire = soda.Prix, DateAjout = now.AddMinutes(-30) }
                }
            };

            var s2 = new Session
            {
                TableId = billard4.Id,
                UtilisateurId = admin.Id,
                HeureDebut = now.AddMinutes(-75),
                TarifHoraireApplique = billard4.TarifHoraire,
                DepenseMinimaleAppliquee = billard4.DepenseMinimale,
                NomClient = "Club Billard Marrakech",
                Note = "Entraînement officiel",
                LignesCommande = new List<LigneCommande>
                {
                    new() { ProduitId = the.Id, NomProduit = the.Nom, Quantite = 2, PrixUnitaire = the.Prix, DateAjout = now.AddMinutes(-55) },
                    new() { ProduitId = jus.Id, NomProduit = jus.Nom, Quantite = 1, PrixUnitaire = jus.Prix, DateAjout = now.AddMinutes(-40) }
                }
            };

            var s3 = new Session
            {
                TableId = cafe2.Id,
                UtilisateurId = admin.Id,
                HeureDebut = now.AddMinutes(-35),
                TarifHoraireApplique = 0m,
                DepenseMinimaleAppliquee = 0m,
                NomClient = "Fatima Zahra",
                Note = "Pause café détente",
                LignesCommande = new List<LigneCommande>
                {
                    new() { ProduitId = cafe.Id, NomProduit = cafe.Nom, Quantite = 2, PrixUnitaire = cafe.Prix, DateAjout = now.AddMinutes(-25) },
                    new() { ProduitId = crepe.Id, NomProduit = crepe.Nom, Quantite = 1, PrixUnitaire = crepe.Prix, DateAjout = now.AddMinutes(-20) }
                }
            };

            var s4 = new Session
            {
                TableId = arcade1.Id,
                UtilisateurId = admin.Id,
                HeureDebut = now.AddMinutes(-22),
                TarifHoraireApplique = arcade1.TarifHoraire,
                DepenseMinimaleAppliquee = arcade1.DepenseMinimale,
                NomClient = "Amine & Omar",
                Note = "Tournoi Versus",
                LignesCommande = new List<LigneCommande>
                {
                    new() { ProduitId = redbull.Id, NomProduit = redbull.Nom, Quantite = 2, PrixUnitaire = redbull.Prix, DateAjout = now.AddMinutes(-15) }
                }
            };

            // Session clôturée du jour (pour la caisse initiale)
            var debutCloturee = now.AddHours(-3).AddMinutes(-30);
            var finCloturee = now.AddHours(-2);
            var sCloturee = new Session
            {
                TableId = billard2.Id,
                UtilisateurId = admin.Id,
                HeureDebut = debutCloturee,
                HeureFin = finCloturee,
                TarifHoraireApplique = 40.00m,
                DepenseMinimaleAppliquee = 20.00m,
                NomClient = "Mehdi Tazi",
                Note = "Session matinale",
                LignesCommande = new List<LigneCommande>
                {
                    new() { ProduitId = soda.Id, NomProduit = soda.Nom, Quantite = 1, PrixUnitaire = soda.Prix, DateAjout = debutCloturee.AddMinutes(25) }
                }
            };

            db.Sessions.AddRange(s1, s2, s3, s4, sCloturee);
            await db.SaveChangesAsync();

            db.Factures.Add(new Facture
            {
                SessionId = sCloturee.Id,
                EncaisseeParId = admin.Id,
                NumeroFacture = $"FAC-{now:yyyyMMdd}-0001",
                NumeroTable = billard2.NumeroTable,
                TableNom = billard2.Nom,
                TypeTableLibelle = billard2.LibelleType,
                NomClient = sCloturee.NomClient,
                DateEmission = finCloturee,
                HeureDebut = debutCloturee,
                HeureFin = finCloturee,
                DureeMinutes = 90,
                TarifHoraire = 40.00m,
                DepenseMinimale = 20.00m,
                MontantTemps = 60.00m,
                MontantConsommations = 12.00m,
                Ajustement = 8.00m,
                Total = 80.00m,
                ModePaiement = "Espèces"
            });

            await db.SaveChangesAsync();
        }
    }
}
