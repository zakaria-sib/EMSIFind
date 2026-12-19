# EMSIFind

Application web d'objets perdus et trouvés pour l'EMSI Marrakech (projet scolaire).

Un étudiant déclare un objet **perdu** ou **trouvé**. Les autres étudiants parcourent les
annonces et envoient une **réclamation** (« C'est à moi » / « Je l'ai trouvé »). L'auteur de
l'annonce accepte ou refuse les réclamations. Un administrateur gère les catégories, les lieux et
la modération.

## Fonctionnalités

- Inscription réservée aux adresses **@emsi-edu.ma**, connexion avec verrouillage après 5 échecs (15 min).
- Déclaration d'un objet perdu ou trouvé, avec photo facultative (JPG, PNG ou WebP, 5 Mo max).
  Pour un objet **trouvé**, une question de vérification et sa réponse attendue sont obligatoires ;
  la réponse n'est visible que par l'auteur de l'annonce.
- Recherche sans tenir compte des accents ni des majuscules (« cles » trouve « Clés »), filtres par
  type, catégorie, lieu et dates, pagination.
- Suggestions de correspondances sur un objet perdu : objets trouvés de la même catégorie et du même lieu.
- Réclamations : une seule réclamation en attente par étudiant et par objet, impossible de réclamer
  son propre objet. Accepter une réclamation marque l'objet « Restitué » et refuse les autres ;
  refuser la dernière remet l'objet « Ouvert ». Les coordonnées ne sont échangées qu'après acceptation.
- Clôture d'une annonce (refuse ses réclamations en attente) et clôture automatique des annonces
  ouvertes depuis plus de 30 jours.
- Administration : tableau de bord (compteurs, objets par catégorie, top 5 des lieux, derniers objets),
  gestion des catégories et des lieux, liste de tous les objets et suppression.
- Heures affichées à l'heure du Maroc (Africa/Casablanca), dates enregistrées en UTC.

## Technologies

- ASP.NET Core MVC (.NET 11, C#), vues Razor et Bootstrap 5, sans framework JavaScript
- Entity Framework Core 11 (code first, migrations) et SQL Server
- ASP.NET Core Identity, rôles **Student** et **Admin**
- Tests : xUnit et EF Core SQLite en mémoire (projet de test uniquement)

## Prérequis

- **SDK .NET 11** (version 11.0.101, fixée par `global.json`)
- **SQL Server** (Express ou Developer) sur `localhost`, avec authentification Windows
- Outil EF Core : `dotnet tool install --global dotnet-ef`
- Facultatif : Visual Studio 2026 Community (ouvrir `EmsiFind.slnx`), SSMS

## Configuration

### Chaîne de connexion

Dans `EmsiFind/appsettings.json` :

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=EmsiFind;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

Remplacez `localhost` par le nom de votre instance si besoin (par exemple `localhost\SQLEXPRESS`).

### Secrets utilisateur (mots de passe)

Aucun mot de passe n'est écrit dans `appsettings.json` ni dans Git. Ils sont lus depuis les
*user secrets*, depuis la racine du dépôt :

```powershell
dotnet user-secrets set "Seed:AdminEmail" "admin@emsi-edu.ma" --project EmsiFind
dotnet user-secrets set "Seed:AdminPassword" "<MotDePasseAdmin1>" --project EmsiFind
dotnet user-secrets set "Seed:DemoPassword" "<MotDePasseDemo1>" --project EmsiFind
```

Règles des mots de passe : au moins 8 caractères, avec une majuscule, une minuscule et un chiffre.
Si un secret manque ou ne respecte pas les règles, le compte n'est pas créé et la console affiche
une erreur (`fail:`) qui explique pourquoi.

## Lancer l'application

Depuis la racine du dépôt :

```powershell
dotnet build
dotnet run --project EmsiFind
```

Au démarrage, l'application :

1. crée la base de données et applique les migrations ;
2. crée les rôles Student et Admin, puis le compte administrateur (secrets `Seed:Admin…`) ;
3. ajoute les catégories et les lieux s'il n'y en a aucun ;
4. en environnement **Development** uniquement, crée les données de démo (voir plus bas).

Sans Visual Studio, vous pouvez aussi créer la base avec le script `database.sql` (idempotent),
dans SSMS, sur une base vide nommée `EmsiFind`.

Tests :

```powershell
dotnet test
```

## Comptes de démo

Créés une seule fois, en Development, si aucun compte de démo n'existe encore. Vos propres
données ne sont pas modifiées. Toutes les adresses se terminent par **`.demo@emsi-edu.ma`**, et le
mot de passe est celui du secret `Seed:DemoPassword`.

| Nom | Adresse | Filière |
|---|---|---|
| Yassine El Amrani | yassine.elamrani.demo@emsi-edu.ma | 4IIR |
| Salma Bennani | salma.bennani.demo@emsi-edu.ma | 3GC |
| Omar Tazi | omar.tazi.demo@emsi-edu.ma | 5IIR |
| Imane Chraibi | imane.chraibi.demo@emsi-edu.ma | 4GESI |

Elles contiennent 16 objets (dans toutes les catégories et tous les lieux) et 8 réclamations dans
chaque état. Cas de démonstration : l'objet trouvé **« Étui AirPods blanc »** à la Cafétéria, publié
par Salma, question « Quel autocollant est sur l'étui ? », réponse attendue **Barcelone**, sans
réclamation.

Le compte administrateur est celui défini par `Seed:AdminEmail` et `Seed:AdminPassword`.

## Réinitialiser les données de démo

Les dates des objets de démo sont calculées le jour de leur création. Après 30 jours, la clôture
automatique ferme les objets encore ouverts. **Faites cette réinitialisation la veille de la
présentation.**

1. Arrêtez l'application.
2. Dans SSMS, sur la base `EmsiFind`, supprimez **d'abord** les réclamations faites par les comptes de démo :

   ```sql
   DELETE FROM Claims
   WHERE ClaimantId IN (SELECT Id FROM AspNetUsers WHERE Email LIKE '%.demo@emsi-edu.ma');
   ```

3. **Ensuite**, supprimez les comptes de démo (leurs objets, les réclamations sur ces objets et
   leurs rôles sont supprimés en cascade) :

   ```sql
   DELETE FROM AspNetUsers WHERE Email LIKE '%.demo@emsi-edu.ma';
   ```

   L'ordre est important : la relation Réclamation → Réclamant est en `Restrict`. Si un compte de
   démo a réclamé un objet qui n'est pas un objet de démo, supprimer le compte directement échoue.

4. Remettez « Ouvert » les objets restés « Réclamation en cours » sans réclamation en attente
   (c'est le cas d'un de vos objets qui n'avait été réclamé que par un compte de démo) :

   ```sql
   UPDATE Items SET Status = 'Open'
   WHERE Status = 'ClaimPending'
     AND NOT EXISTS (SELECT 1 FROM Claims c WHERE c.ItemId = Items.Id AND c.Status = 'Pending');
   ```

5. Relancez l'application : le seeder recrée les comptes, les objets et les réclamations de démo
   avec des dates récentes.

Attention : si un de vos propres comptes a réclamé un objet de démo, cette réclamation est
supprimée elle aussi (avec l'objet).

## Structure du projet

```
EmsiFind.slnx                 Solution (à ouvrir dans Visual Studio)
global.json                   Version du SDK .NET
database.sql                  Script SQL idempotent de création de la base
EmsiFind/
  Program.cs                  Configuration (Identity, EF Core, culture fr-FR, routes, pages d'erreur)
  Models/                     Entités : Item, Claim, Category, Location, ApplicationUser, énumérations
  Data/                       ApplicationDbContext, DbSeeder (rôles, admin, listes), DemoDataSeeder
  Migrations/                 Migrations EF Core
  Services/                   Règles métier (ItemService, ClaimService, ImageStorageService, admin…)
  Controllers/                Contrôleurs publics : Home, Items, Claims
  ViewModels/                 Un ViewModel par formulaire ou page
  Views/                      Vues Razor (pages publiques, partiels, pages d'erreur)
  Areas/Admin/                Administration (tableau de bord, catégories, lieux, objets), rôle Admin
  Areas/Identity/             Pages de compte en français (inscription, connexion, déconnexion)
  Infrastructure/             Outils : dates au Maroc, textes affichés, comparaison des réponses…
  wwwroot/                    CSS, JavaScript, images ; uploads/ contient les photos (hors Git)
EmsiFind.Tests/               Tests xUnit (ClaimService, ItemService) sur SQLite en mémoire
```

Architecture : Contrôleur → Service (règles métier) → `ApplicationDbContext`. Les contrôleurs ne
contiennent aucune règle métier ; chaque action qui modifie un objet ou une réclamation vérifie
les droits côté serveur.

## Sécurité

- Jeton anti-falsification sur chaque formulaire POST.
- Vérification des droits côté serveur : modifier ou clôturer un objet (auteur ou admin), supprimer
  (admin), accepter ou refuser une réclamation (auteur de l'annonce **uniquement**).
- La réponse attendue n'est jamais envoyée à une autre page que celles de l'auteur.
- Photos vérifiées (extension, type, signature du fichier, taille), renommées avec un GUID,
  servies avec l'en-tête `X-Content-Type-Options: nosniff`.
- Aucune requête SQL construite à partir de texte saisi (EF Core paramètre tout).
