# Lounge & Billiard Hub — Dossier UML (Use Case, Classes & Séquences)

Documentation UML complète générée directement à partir de l'architecture ASP.NET Core MVC + Entity Framework Core + SQL Server (`LoungeBilliardHubDb`).

---

## 1. Diagramme de Cas d'Utilisation (Use Case)

### Acteurs & Rôles (RBAC)
- **Caissier (Personnel)** : exploitation quotidienne de la salle (Plan 2D, ouverture/clôture des sessions, commandes bar, encaissement, consultation catalogue & factures).
- **Administrateur** : hérite de tous les cas d'utilisation du Caissier, avec en plus l'administration protégée par `[Authorize(Roles = "Admin")]` (gestion des tables et tarifs groupés, CRUD & réapprovisionnement du catalogue bar, comptes utilisateurs, paramètres du club).

```mermaid
flowchart LR
    CA(["Caissier / Personnel"])
    AD(["Administrateur"])
    AD -->|hérite de| CA

    subgraph SYS["Système Lounge & Billiard Hub (ASP.NET Core MVC + SQL Server)"]
        direction TB

        subgraph AUTH["Authentification & Sécurité"]
            UC_LOGIN(["S'authentifier - Onglet Admin ou Personnel"])
            UC_LOGOUT(["Se déconnecter"])
        end

        subgraph EXPLOIT["Exploitation Salle & Caisse"]
            UC_PLAN(["Superviser le Plan Réel 2D et la Grille par étage"])
            UC_START(["Démarrer une session sur une table libre"])
            UC_LIVE(["Suivre le chrono et le total en temps réel"])
            UC_CONSO(["Ajouter une consommation à une session"])
            UC_RETIRER(["Retirer une consommation avec restitution de stock"])
            UC_CLOTURE(["Clôturer une session et encaisser"])
            UC_FACT(["Générer une facture immuable et reçu imprimable"])
            UC_HIST(["Consulter factures, rapports LINQ et exporter CSV"])
            UC_CAT(["Consulter le catalogue et le stock du Bar"])
        end

        subgraph ADMIN["Administration - Rôle Admin uniquement"]
            UC_TABLES(["Gérer les tables et tarifs - CRUD"])
            UC_TARIF_LOT(["Appliquer un tarif groupé par catégorie"])
            UC_MAINT(["Basculer une table en maintenance"])
            UC_PROD(["Gérer le catalogue produits - CRUD et archivage"])
            UC_STOCK(["Réapprovisionner le stock d'un produit"])
            UC_USERS(["Gérer les comptes staff - créer, rôle, suspendre"])
            UC_CLUB(["Configurer les paramètres du club"])
        end
    end

    CA --> UC_LOGIN
    CA --> UC_LOGOUT
    CA --> UC_PLAN
    CA --> UC_START
    CA --> UC_LIVE
    CA --> UC_CONSO
    CA --> UC_RETIRER
    CA --> UC_CLOTURE
    CA --> UC_HIST
    CA --> UC_CAT

    AD --> UC_TABLES
    AD --> UC_TARIF_LOT
    AD --> UC_MAINT
    AD --> UC_PROD
    AD --> UC_STOCK
    AD --> UC_USERS
    AD --> UC_CLUB

    UC_CLOTURE -.->|"include"| UC_FACT
    UC_START -.->|"include"| UC_LOGIN
    UC_CONSO -.->|"extend"| UC_LIVE
    UC_RETIRER -.->|"extend"| UC_LIVE
```

### Matrice des autorisations par Contrôleur

| Cas d'utilisation | Contrôleur / Action | Caissier | Administrateur |
|---|---|:---:|:---:|
| Connexion / Déconnexion | `AuthController` (`Login`, `Logout`) | Oui (onglet Personnel) | Oui (Admin & Personnel) |
| Plan Réel 2D & Grille étages | `DashboardController` (`PlanReel`, `Index`) | Oui | Oui |
| Démarrer / Suivre / Clôturer session | `SessionController` (`Demarrer`, `Details`, `Cloturer`, `GetLiveStatus`) | Oui | Oui |
| Ajouter / Retirer consommation | `SessionController` (`AjouterConsommation`, `RetirerConsommation`) | Oui | Oui |
| Consulter catalogue Bar | `ProduitController` (`Index`) | Oui | Oui |
| Créer / Modifier / Réapprovisionner / Archiver produit | `ProduitController` (`Create`, `Edit`, `Reapprovisionner`, `Delete`) | Non | Oui |
| Historique factures, stats LINQ & Export CSV | `FactureController` (`Index`, `Details`, `ExporterCsv`) | Oui | Oui |
| Gestion Tables, Maintenance & Tarifs groupés | `TableController` (`Index`, `Create`, `Edit`, `BasculerMaintenance`, `AppliquerTarifCategorie`, `Delete`) | Non | Oui |
| Comptes Staff & Paramètres du Club | `AdminController` (`Index`, `CreerUtilisateur`, `ChangerRole`, `BasculerStatut`, `SupprimerUtilisateur`, `EnregistrerParametres`) | Non | Oui |

---

## 2. Diagramme de Classes

### 2.1 Modèle du Domaine (Entités EF Core → Tables SQL Server `LoungeBilliardHubDb`)

```mermaid
classDiagram
    direction LR

    class Utilisateur {
        +int Id PK
        +string NomComplet
        +string Email unique
        +string MotDePasseHash
        +RoleUtilisateur Role
        +bool EstActif
        +DateTime DateCreation
        +DateTime? DerniereConnexion
    }

    class ParametresClub {
        +int Id PK
        +string NomClub
        +string SousTitre
        +string Adresse
        +string Telephone
        +string Devise
        +string MessageRecu
    }

    class Table {
        +int Id PK
        +int NumeroTable unique
        +string Nom
        +TypeTable Type
        +decimal TarifHoraire
        +decimal DepenseMinimale
        +int PosX
        +int PosY
        +int Etage
        +bool EstActive
        +bool EstOccupee()
        +string LibelleType()
    }

    class Produit {
        +int Id PK
        +string Nom
        +decimal Prix
        +int QuantiteStock
        +string Categorie
        +string? Description
        +bool EstActif
    }

    class Session {
        +int Id PK
        +int TableId FK
        +int? UtilisateurId FK
        +DateTime HeureDebut
        +DateTime? HeureFin
        +decimal? TarifHoraireApplique
        +decimal? DepenseMinimaleAppliquee
        +string? NomClient
        +string? Note
        +bool EstTerminee()
        +TimeSpan DureeActuelle()
        +decimal MontantConsommations()
    }

    class LigneCommande {
        +int Id PK
        +int SessionId FK
        +int? ProduitId FK
        +string NomProduit
        +int Quantite
        +decimal PrixUnitaire
        +DateTime DateAjout
        +decimal Total()
    }

    class Facture {
        +int Id PK
        +int SessionId FK_unique
        +int? EncaisseeParId FK
        +string NumeroFacture unique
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

### 2.2 Architecture MVC (Contrôleurs, Service Métier & DbContext)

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
        +CalculerTotauxSession(session, finPrevue) Tuple
        +GenererFacture(session, heureFin, numero, mode, userId) Facture
    }

    class AuthController {
        +Login(returnUrl, mode)
        +Login(email, motDePasse, mode, returnUrl)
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
        +Create()
        +Edit(id)
        +Reapprovisionner(id, ajout)
        +Delete(id)
    }

    class FactureController {
        +Index(du, au, modePaiement, recherche)
        +Details(id)
        +ExporterCsv(du, au, modePaiement)
    }

    class TableController {
        +Index(etage, type)
        +Create()
        +Edit(id)
        +BasculerMaintenance(id)
        +AppliquerTarifCategorie(type, tarif, min)
        +Delete(id)
    }

    class AdminController {
        +Index()
        +CreerUtilisateur(nom, email, mdp, role)
        +ChangerRole(id, role)
        +BasculerStatut(id)
        +SupprimerUtilisateur(id)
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

### Règles d'intégrité relationnelle (SQL Server)

| Relation | Cardinalité | Comportement à la suppression | Règle métier |
|---|---|---|---|
| `Table` → `Session` | `1` — `0..*` | `Restrict` | Protège l'historique ; utiliser le mode Maintenance (`EstActive = false`) |
| `Session` → `LigneCommande` | `1` — `0..*` | `Cascade` | Composition forte entre la session et ses consommations |
| `Produit` → `LigneCommande` | `0..1` — `0..*` | `SetNull` | Conserve le snapshot `NomProduit` et `PrixUnitaire` en cas d'archivage |
| `Session` → `Facture` | `1` — `0..1` | `Restrict` | RG6 : une facture émise est immuable et unique par session |
| `Utilisateur` → `Session` / `Facture` | `0..1` — `0..*` | `SetNull` | Préserve la traçabilité comptable même après suppression d'un compte |

---

## 3. Diagrammes de Séquence

### 3.1 Séquence 1 — Authentification & Contrôle d'Accès (Cookie Auth + RBAC)

```mermaid
sequenceDiagram
    actor U as Utilisateur (Admin / Caissier)
    participant V as Vue Login.cshtml
    participant C as AuthController
    participant H as PasswordHasher
    participant DB as LoungeDbContext / SQL Server

    U->>V: Saisit email, motDePasse et choisit onglet (admin ou staff)
    V->>C: POST /Auth/Login (AntiForgeryToken)
    C->>DB: SELECT * FROM Utilisateurs WHERE Email = emailNormalise
    DB-->>C: Utilisateur ou null

    alt Utilisateur introuvable
        C-->>V: Erreur "Email ou mot de passe incorrect"
    else Utilisateur trouvé
        C->>H: VerifyHashedPassword(utilisateur, hash, motDePasse)
        H-->>C: Success ou Failed

        alt Mot de passe invalide
            C-->>V: Erreur "Email ou mot de passe incorrect"
        else Compte suspendu (EstActif == false)
            C-->>V: Erreur "Ce compte a été suspendu"
        else mode == "admin" et Role != Admin
            C-->>V: Erreur "Accès réservé aux administrateurs"
        else Authentification réussie
            C->>DB: UPDATE Utilisateurs SET DerniereConnexion = NOW
            DB-->>C: 1 ligne mise à jour
            C->>C: Construit Claims (Id, Nom, Email, Role) et SignInAsync (Cookie)
            C-->>U: HTTP 302 Redirect vers /plan-reel (DashboardController.PlanReel)
        end
    end
```

---

### 3.2 Séquence 2 — Ouverture d'une Session & Ajout / Retrait de Consommations

```mermaid
sequenceDiagram
    actor Staff as Caissier / Admin
    participant Plan as Plan Réel 2D / Details
    participant SC as SessionController
    participant DB as LoungeDbContext / SQL Server

    Note over Staff,DB: Phase A — Démarrer une session (RG1 + Snapshot des tarifs)
    Staff->>Plan: Clique sur une table libre et saisit nomClient, note
    Plan->>SC: POST /session/demarrer (tableId, nomClient, note)
    SC->>DB: SELECT Table WHERE Id = tableId
    DB-->>SC: Table (EstActive, TarifHoraire, DepenseMinimale)
    SC->>DB: SELECT EXISTS Sessions WHERE TableId = tableId AND HeureFin IS NULL
    DB-->>SC: false (table libre)

    alt Table en maintenance ou déjà occupée (RG1)
        SC-->>Plan: Redirect /plan-reel avec TempData Error
    else Table disponible
        SC->>DB: INSERT INTO Sessions (TableId, UtilisateurId, HeureDebut, TarifHoraireApplique, DepenseMinimaleAppliquee)
        DB-->>SC: Nouvelle Session (Id)
        SC-->>Staff: HTTP 302 Redirect vers /session/details/{id}
    end

    Note over Staff,DB: Phase B — Ajouter une consommation (RG4 stock + RG5 session ouverte)
    Staff->>Plan: Sélectionne produitId et quantite
    Plan->>SC: POST /session/ajouterconsommation (sessionId, produitId, quantite)
    SC->>DB: SELECT Session + LignesCommande & SELECT Produit (EstActif)
    DB-->>SC: Session ouverte + Produit (QuantiteStock)

    alt Stock insuffisant (QuantiteStock < quantite) ou session clôturée
        SC-->>Plan: Redirect /session/details/{id} avec TempData Error
    else Stock suffisant
        SC->>DB: UPDATE Produits SET QuantiteStock -= quantite
        SC->>DB: INSERT ou UPDATE LignesCommande (NomProduit, PrixUnitaire, Quantite)
        DB-->>SC: SaveChangesAsync OK
        SC-->>Staff: Redirect /session/details/{id} avec TempData Success
    end

    Note over Staff,DB: Phase C — Retirer une consommation (restitution automatique du stock)
    Staff->>Plan: Clique sur Retirer sur une ligne
    Plan->>SC: POST /session/retirerconsommation (sessionId, ligneId)
    SC->>DB: UPDATE Produits SET QuantiteStock += ligne.Quantite
    SC->>DB: DELETE FROM LignesCommande WHERE Id = ligneId
    DB-->>SC: SaveChangesAsync OK
    SC-->>Staff: Redirect /session/details/{id} (stock restitué)
```

---

### 3.3 Séquence 3 — Suivi Temps Réel, Clôture & Génération de Facture (Minimum Spend & RG6)

```mermaid
sequenceDiagram
    actor Staff as Caissier / Admin
    participant UI as Vue Session/Details.cshtml
    participant SC as SessionController
    participant ST as ServiceTarification
    participant DB as LoungeDbContext / SQL Server

    loop Toutes les secondes / rafraîchissement live
        UI->>SC: GET /session/getlivestatus/{id}
        SC->>DB: SELECT Session INCLUDE Table, LignesCommande
        DB-->>SC: Session active
        SC->>ST: CalculerTotauxSession(session)
        ST->>ST: MontantTemps = ceil(sec/60)/60 * TarifHoraireApplique
        ST->>ST: ConsoRetenue = max(ConsoReelle, DepenseMinimaleAppliquee)
        ST->>ST: TotalNet = MontantTemps + ConsoRetenue
        ST-->>SC: (MontantTemps, ConsoReelle, ConsoRetenue, Ajustement, TotalNet)
        SC-->>UI: JSON live (dureeFormatee, montants, totalNet)
    end

    Note over Staff,DB: Encaissement et clôture définitive (RG6 : facture immuable)
    Staff->>UI: Choisit modePaiement (Espèces / Carte / Virement) et confirme Clôturer
    UI->>SC: POST /session/cloturer/{id} (modePaiement)
    SC->>DB: SELECT Session INCLUDE Table, LignesCommande, Facture
    DB-->>SC: Session

    alt Déjà clôturée (Facture != null)
        SC-->>UI: Redirect /session/details/{id} (RG6 : non modifiable)
    else Session ouverte
        SC->>DB: SELECT COUNT(*) FROM Factures WHERE DateEmission >= Aujourd'hui
        DB-->>SC: countJour
        SC->>SC: numeroFacture = "FAC-yyyyMMdd-" + (countJour + 1)
        SC->>ST: GenererFacture(session, heureFinServeur, numeroFacture, mode, userId)
        ST->>ST: Fixe session.HeureFin et calcule tous les montants finaux
        ST-->>SC: Objet Facture (snapshot complet)
        SC->>DB: UPDATE Sessions (HeureFin) + INSERT INTO Factures
        DB-->>SC: SaveChangesAsync OK
        SC-->>Staff: Redirect /session/details/{id} (Reçu imprimable + table libérée)
    end
```

---

### 3.4 Séquence 4 — Administration : Tarification Dynamique & Rapports LINQ

```mermaid
sequenceDiagram
    actor Admin as Administrateur
    participant UI as Vues Table & Facture
    participant TC as TableController (Admin)
    participant FC as FactureController
    participant DB as LoungeDbContext / SQL Server

    Note over Admin,DB: Cas A — Modification unitaire d'une table (ex. Billard 01 -> 50 DH/h)
    Admin->>UI: Modifie TarifHoraire / DepenseMinimale puis valide
    UI->>TC: POST /Table/Edit/{id}
    TC->>DB: UPDATE Tables SET TarifHoraire = 50, DepenseMinimale = 20 WHERE Id = id
    DB-->>TC: SaveChangesAsync OK
    TC-->>Admin: Redirect /Table + message "Table mise à jour"

    Note over Admin,DB: Cas B — Tarification groupée par catégorie (SQL batch UPDATE)
    Admin->>UI: Choisit TypeTable (Billard), TarifHoraire, DepenseMinimale
    UI->>TC: POST /Table/AppliquerTarifCategorie
    TC->>DB: ExecuteUpdateAsync — UPDATE Tables SET TarifHoraire, DepenseMinimale WHERE Type = type
    DB-->>TC: Nombre de tables mises à jour
    TC-->>Admin: Redirect /Table + confirmation du lot

    Note over Admin,DB: Cas C — Rapports analytiques LINQ et Export CSV
    Admin->>UI: Filtre les factures (du, au, modePaiement, recherche)
    UI->>FC: GET /Facture?du=...&au=...
    FC->>DB: LINQ Where/OrderBy sur Factures + GroupBy(TypeTableLibelle) + GroupBy(ModePaiement) + Top 5 LignesCommande
    DB-->>FC: Listes agrégées + KPIs CA
    FC-->>UI: Affiche tableau + statistiques
    Admin->>UI: Clique sur Exporter CSV
    UI->>FC: GET /Facture/ExporterCsv
    FC->>DB: SELECT Factures filtrées ORDER BY DateEmission DESC
    DB-->>FC: Factures
    FC-->>Admin: Fichier UTF-8 "factures-lounge-yyyyMMdd.csv"
```
