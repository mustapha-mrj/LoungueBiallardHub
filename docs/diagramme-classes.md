# Lounge & Billiard Hub — Diagramme de classes

## 1. Modèle de données (Entités EF Core → Tables SQL Server `LoungeBilliardHubDb`)

```mermaid
classDiagram
    direction LR

    class Utilisateur {
        +int Id
        +string NomComplet
        +string Email «unique»
        +string MotDePasseHash
        +RoleUtilisateur Role
        +bool EstActif
        +DateTime DateCreation
        +DateTime? DerniereConnexion
    }

    class ParametresClub {
        +int Id
        +string NomClub
        +string SousTitre
        +string Adresse
        +string Telephone
        +string Devise
        +string MessageRecu
    }

    class Table {
        +int Id
        +int NumeroTable «unique»
        +string Nom
        +TypeTable Type
        +decimal TarifHoraire
        +decimal DepenseMinimale
        +int PosX
        +int PosY
        +int Etage
        +bool EstActive
        +bool EstOccupee «calculé»
    }

    class Produit {
        +int Id
        +string Nom
        +decimal Prix
        +int QuantiteStock
        +string Categorie
        +string? Description
        +bool EstActif
    }

    class Session {
        +int Id
        +int TableId «FK»
        +int? UtilisateurId «FK»
        +DateTime HeureDebut
        +DateTime? HeureFin
        +decimal? TarifHoraireApplique
        +decimal? DepenseMinimaleAppliquee
        +string? NomClient
        +string? Note
        +bool EstTerminee «calculé»
        +decimal MontantConsommations «calculé»
    }

    class LigneCommande {
        +int Id
        +int SessionId «FK»
        +int? ProduitId «FK»
        +string NomProduit
        +int Quantite
        +decimal PrixUnitaire
        +DateTime DateAjout
        +decimal Total «calculé»
    }

    class Facture {
        +int Id
        +int SessionId «FK, unique»
        +int? EncaisseeParId «FK»
        +string NumeroFacture «unique»
        +int NumeroTable
        +string TableNom
        +string TypeTableLibelle
        +string? NomClient
        +DateTime DateEmission
        +DateTime HeureDebut
        +DateTime HeureFin
        +int DureeMinutes
        +decimal TarifHoraire
        +decimal DepenseMinimale
        +decimal MontantTemps
        +decimal MontantConsommations
        +decimal Ajustement
        +decimal Total
        +string ModePaiement
    }

    class RoleUtilisateur {
        <<enumeration>>
        Caissier = 0
        Admin = 1
    }

    class TypeTable {
        <<enumeration>>
        Billard = 0
        Cafe = 1
        Arcade = 2
        Societe = 3
    }

    Table "1" -- "0..*" Session : accueille
    Session "1" *-- "0..*" LigneCommande : contient
    Produit "0..1" -- "0..*" LigneCommande : référence
    Session "1" -- "0..1" Facture : génère
    Utilisateur "0..1" -- "0..*" Session : ouvre
    Utilisateur "0..1" -- "0..*" Facture : encaisse
    Utilisateur ..> RoleUtilisateur
    Table ..> TypeTable
```

| Relation | Cardinalité | Comportement à la suppression |
|---|---|---|
| Table → Session | 1 — 0..* | `Restrict` (protège l'historique des sessions) |
| Session → LigneCommande | 1 — 0..* | `Cascade` (composition) |
| Produit → LigneCommande | 0..1 — 0..* | `SetNull` (conserve le snapshot `NomProduit`/`PrixUnitaire`) |
| Session → Facture | 1 — 0..1 | `Restrict` (RG6 : facture immuable) |
| Utilisateur → Session / Facture | 0..1 — 0..* | `SetNull` (préserve la comptabilité) |

## 2. Architecture MVC (ASP.NET Core + EF Core + LINQ)

```mermaid
classDiagram
    direction TB

    class LoungeDbContext {
        +DbSet~Utilisateur~ Utilisateurs
        +DbSet~ParametresClub~ ParametresClub
        +DbSet~Table~ Tables
        +DbSet~Produit~ Produits
        +DbSet~Session~ Sessions
        +DbSet~LigneCommande~ LignesCommande
        +DbSet~Facture~ Factures
        #OnModelCreating(ModelBuilder)
    }

    class ServiceTarification {
        +CalculerMontantTemps(debut, fin, tarif) decimal
        +CalculerTotauxSession(session, finPrevue)
        +GenererFacture(session, heureFin, numero, mode, userId) Facture
    }

    class AuthController {
        +Login(email, motDePasse, mode)
        +Logout()
        +AccesRefuse()
    }

    class DashboardController {
        +Index(etage, type)
        +PlanReel(etage)
    }

    class SessionController {
        +Details(id)
        +Demarrer(tableId, nomClient, note)
        +AjouterConsommation(sessionId, produitId, quantite)
        +RetirerConsommation(sessionId, ligneId)
        +Cloturer(id, modePaiement)
        +GetLiveStatus(id)
    }

    class ProduitController {
        +Index(categorie, recherche)
        +Create() Edit()
        +Reapprovisionner(id, ajout)
        +Delete(id)
    }

    class FactureController {
        +Index(du, au, modePaiement, recherche)
        +Details(id)
        +ExporterCsv(du, au, modePaiement)
    }

    class TableController {
        <<Authorize Roles=Admin>>
        +Index(etage, type)
        +Create() Edit() Delete()
        +BasculerMaintenance(id)
        +AppliquerTarifCategorie(type, tarif, min)
    }

    class AdminController {
        <<Authorize Roles=Admin>>
        +Index()
        +CreerUtilisateur()
        +ChangerRole() BasculerStatut() SupprimerUtilisateur()
        +EnregistrerParametres(ParametresClub)
    }

    AuthController --> LoungeDbContext
    DashboardController --> LoungeDbContext
    DashboardController --> ServiceTarification
    SessionController --> LoungeDbContext
    SessionController --> ServiceTarification
    ProduitController --> LoungeDbContext
    FactureController --> LoungeDbContext
    TableController --> LoungeDbContext
    AdminController --> LoungeDbContext
```
