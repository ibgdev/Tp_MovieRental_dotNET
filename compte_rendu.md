# Partie 1 — Architecture en couches et LINQ

# Q1

Une `InvalidOperationException` peut apparaître lorsque l’application demande un repository générique à ASP.NET Core. Dans notre application, il existe deux `DbContext` : `ApplicationDbContext` pour le catalogue et `RentalDbContext` pour les locations.

Si `GenericRepository<T>` utilise un simple `DbContext` dans son constructeur, ASP.NET Core ne sait pas lequel choisir. Il peut trouver plusieurs contextes compatibles, ou aucun contexte correspondant à `DbContext`. Il ne peut pas décider automatiquement quel contexte correspond à l’entité `T`.

Notre solution est d’utiliser un repository lié explicitement à `ApplicationDbContext`, dans ce cas le repository utilise bien le contexte du catalogue.

Une autre solution consiste à ajouter un paramètre de type `TContext`, par exemple `IGenericRepository<T, TContext>`. Ainsi, chaque repository précise son contexte. C’est une solution flexible, mais elle modifie la forme du repository générique demandé dans le TP.

On peut aussi créer des repositories spécifiques pour chaque contexte, comme `IMovieRepository` pour le catalogue et les repositories nécessaires pour les locations. Cette solution sépare clairement les responsabilités, mais elle demande plus de code.

# Q2

`SaveChangesAsync()` devrait être appelé dans une classe dédiée, appelée Unit of Work. Les repositories préparent les changements, puis l’unité de travail les enregistre ensemble à la fin de l’opération.

Cela évite qu’un repository sauvegarde ses changements trop tôt et laisse le service moins dépendant d’EF Core. Avec deux `DbContext`, il faut une Unit of Work pour chaque contexte.

# Q3

Le repository MongoDB ne reprend pas le repository générique EF Core, car MongoDB n’utilise pas `DbContext` ni `DbSet`. Il travaille avec des collections et le pilote MongoDB. Il a donc son propre repository adapté à ces opérations.

# Requête n°4 : SQL et pagination

Le SQL suivant a été affiché par `ToQueryString()` pour le genre `3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c`, avec une page de 5 films et un tri par genre :

```sql
.param set @genreId_Value '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c'
.param set @p2 5
.param set @p 0

SELECT "m"."Id", "m"."GenreId", "m"."IsAvailable", "m"."Name", "g"."Id", "g"."Name"
FROM "Movies" AS "m"
INNER JOIN "Genres" AS "g" ON "m"."GenreId" = "g"."Id"
WHERE "m"."IsAvailable" AND "m"."GenreId" = @genreId_Value
ORDER BY "g"."Name", "m"."Name"
LIMIT @p2 OFFSET @p
```

`Skip` et `Take` apparaissent dans le SQL sous la forme `OFFSET` et `LIMIT`. Ici, la première page commence à l’offset `0` et contient au maximum 5 films.

## Comparaison avec `ToList()` placé trop tôt

```csharp
IQueryable<Movie> query = movieRepository.Query()
    .Include(movie => movie.Genre)
    .Where(movie => movie.IsAvailable && movie.GenreId == genreId);

List<Movie> movies = await query.ToListAsync();

List<Movie> page = movies
    .OrderBy(movie => movie.Genre!.Name)
    .ThenBy(movie => movie.Name)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToList();
```

Dans cette version, `ToListAsync()` exécute immédiatement la requête. Le SQL contient les filtres de disponibilité et de genre, mais pas le tri ni la pagination. Ces opérations sont ensuite effectuées en mémoire.

Dans la version correcte, on applique le tri, `Skip` et `Take` avant `ToListAsync()`. EF Core les traduit en SQL, ce qui évite de charger tous les films. Une fois la requête matérialisée avec `ToListAsync()`, `ToQueryString()` ne peut plus être appelé sur la liste.

# Q4

`Rental` et `Movie` sont dans deux `DbContext` différents, donc EF Core ne peut pas traduire leur jointure en une seule requête SQL.

Le service fait deux requêtes : il récupère d’abord toutes les locations du client, puis récupère en une seule requête les films correspondant à leurs identifiants. Il associe ensuite les titres aux dates en mémoire. Cela évite le problème N+1, qui consisterait à envoyer une requête séparée pour chaque location.

# Q5

J’ai temporairement enregistré `MovieService` en singleton. Au démarrage, ASP.NET Core a levé une `InvalidOperationException` : le singleton `IMovieService` ne peut pas utiliser le service scoped `IMovieRepository`. Ce repository dépend lui-même d’un `DbContext` scoped.

Un service singleton vit pendant toute la durée de l’application, alors qu’un `DbContext` scoped vit pour une requête. Garder une dépendance scoped dans un singleton est une « captive dependency » : elle pourrait être conservée trop longtemps et partagée entre plusieurs requêtes. `MovieService` doit donc être enregistré en scoped, comme ses dépendances.

# Partie 2 — Identity : utilisateurs, rôles et autorisation

# 1- Q6

Identity sera placé dans un contexte dédié, `AppIdentityDbContext`. `ApplicationDbContext` gère le catalogue et `RentalDbContext` gère les locations; le contexte dédié garde les utilisateurs et les rôles séparés de ces données.

## 2- ApplicationUser

`ApplicationUser` hérite de `IdentityUser` et ajoute la ville ainsi que l’identifiant du client. `CustomerId` est nullable, car un administrateur n’a pas forcément de client associé.

Il n’y a pas de clé étrangère vers `Customer`, car les utilisateurs Identity et les clients sont stockés dans des bases et des contextes différents. L’application conserve l’identifiant et vérifie elle-même le lien entre les deux.

# Q7

Avec l’ordre recommandé (`UseAuthentication` avant `UseAuthorization`), une requête authentifiée vers une route protégée est acceptée (HTTP 200). En inversant les appels, l’authentification n’est pas effectuée avant l’autorisation : la requête est traitée comme anonyme et redirigée vers la connexion (HTTP 302). L’ordre recommandé est donc nécessaire pour que l’autorisation reçoive l’identité authentifiée.

# 7- Migration et tables Identity

La capture montre les tables Identity créées ainsi que les colonnes `City` et `CustomerId` dans `AspNetUsers`.

![Capture 7 — Tables AspNet et colonnes City et CustomerId](./identity-schema.png)

# Q8 — Inscription liée au client

On stocke `Customer` dans `RentalDbContext`, car cette base gère les clients et les locations.

Lors de l'inscription, on crée d'abord un client avec le nom et l'e-mail saisis et un abonnement Standard. Ensuite, on enregistre son ID dans `ApplicationUser.CustomerId`.

Comme les deux bases sont séparées, si la création du compte échoue, on supprime le client créé. Si sa suppression échoue aussi, l'erreur est enregistrée et un client sans compte peut rester dans la base.

Une autre solution serait de créer le client lors de sa première location, mais elle ne respecte pas la consigne. On choisit donc la première solution.

## II.3 — Rôles et données initiales

Au démarrage, `IdentitySeeder` applique les migrations Identity, crée les rôles `Admin` et `Customer` s'ils n'existent pas, puis crée le compte administrateur s'il est absent et lui attribue le rôle `Admin`.

Le mot de passe est lu avec `configuration["AdminSeed:Password"]`. Il n'est pas enregistré dans le code ni dans `appsettings.json`. En développement, les variables d'environnement `AdminSeed__Email` et `AdminSeed__Password` fournissent ces valeurs (`__` correspond au séparateur `:` de la configuration ASP.NET Core).

Exemple dans un terminal Linux, sans afficher le mot de passe ni l'inscrire directement dans l'historique :

```bash
export AdminSeed__Email="admin@example.com"
read -s -p "Mot de passe administrateur : " AdminSeed__Password
echo
export AdminSeed__Password
dotnet run
unset AdminSeed__Password
```

### Q9

Un utilisateur anonyme qui ouvre la liste des utilisateurs reçoit HTTP 302 vers `/Identity/Account/Login`. Un client connecté sans le rôle `Admin` reçoit HTTP 302 vers `/Identity/Account/AccessDenied`. L'administrateur reçoit HTTP 200. Le client est bien connecté, mais il n'a pas le rôle demandé.

### Q10 — Concurrence

Sans contrôle de concurrence, deux clients peuvent lire `IsAvailable = true` avant qu'aucun ne sauvegarde. Chacun crée alors une location et marque le film indisponible : deux locations sont enregistrées pour le même film.

`Movie.IsAvailable` est marqué `[ConcurrencyCheck]`. Si deux sauvegardes partent de la valeur `true`, la seconde lève `DbUpdateConcurrencyException`. Le service la traite comme un échec, n'ajoute pas de location et indique que le film vient d'être loué par un autre client.

### Q11 — Accès au détail d'une location

Sans contrôle de propriété, un client pourrait remplacer l'identifiant dans `/Rental/Details/12` par celui d'une autre location et lire ses détails. Cette faille s'appelle **IDOR** (accès direct non sécurisé à un objet).

Le service vérifie à la fois l'identifiant de la location et le `CustomerId` du client connecté. Si la location appartient à un autre client, le détail n'est pas retourné et la page répond HTTP 404.

# Partie 3 — Scénario à dérouler

Le scénario complet a été déroulé sur l'application lancée en local (`http://localhost:5116`). Le tableau ci-dessous résume les 8 étapes vérifiées, suivies de leurs captures d'écran.

| N° | Scénario | Résultat attendu | Statut |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue (`/Movie`) | Liste affichée, pas de lien « Mes locations » | Validé |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection vers la connexion | Validé |
| 3 | Inscription avec ville (`Tunis`) | Utilisateur + client créés | Validé |
| 4 | Client loue un film disponible (`Inception`) | Location créée, film indisponible | Validé |
| 5 | Même client loue le même film | Refus avec message métier | Validé |
| 6 | Client tente `/Genre/Create` | Accès refusé | Validé |
| 7 | Admin crée un genre (`Documentaire`) | Succès | Validé |
| 8 | Admin ouvre la liste des utilisateurs (`/UserManagement`) | E-mails et villes affichés | Validé |

### 1. Anonyme ouvre le catalogue

En navigation anonyme (`Register` / `Login` affichés), `/Movie` affiche la liste des films disponibles (`Gladiator`, `Inception`, `Interstellar`) et le lien « Mes locations » n'apparaît pas dans la barre de navigation.

![Étape 1 — Catalogue en mode anonyme](./screenshots/scenario-01-catalogue-anonyme.png)

### 2. Anonyme tente `/Rental/MesLocations`

L'accès direct à `/Rental/MesLocations` sans authentification déclenche une redirection vers `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations`.

![Étape 2 — Redirection vers la page de connexion](./screenshots/scenario-02-redirection-login.png)

### 3. Inscription avec ville

Inscription sur `/Identity/Account/Register` avec l'e-mail `client.scenario@example.com` et la ville `Tunis`. L'utilisateur est connecté automatiquement et le lien « Mes locations » apparaît dans la barre de navigation.

Vérification en base de données (utilisateur Identity lié au client dans `RentalDb`) :
- `IdentityDb.db` (`AspNetUsers`) : `Email = client.scenario@example.com`, `City = Tunis`, `CustomerId = 13`
- `RentalDb.db` (`Customers`) : `Id = 13`, `Name = client.scenario@example.com`, `Email = client.scenario@example.com`

![Étape 3 — Inscription réussie avec ville](./screenshots/scenario-03-inscription-ville.png)

### 4. Client loue un film disponible

Le client ouvre la fiche du film `Inception` (`/Movie/Details/4`) et clique sur « Louer ». La location est créée dans « Mes locations » avec le message de confirmation, puis la fiche du film indique qu'il n'est plus disponible.

![Étape 4a — Location créée dans Mes locations](./screenshots/scenario-04a-location-creee.png)

![Étape 4b — Film désormais indisponible sur sa fiche](./screenshots/scenario-04b-film-indisponible.png)

### 5. Même client loue le même film

Une seconde tentative de location du même film `Inception` (via un second onglet resté ouvert sur la fiche avant la première location) est refusée par `RentalService` avec le message métier en rouge : « Ce film n'est pas disponible. ». Aucune deuxième location n'est créée.

![Étape 5 — Refus avec message métier](./screenshots/scenario-05-refus-double-location.png)

### 6. Client tente `Genre/Create`

Connecté avec le rôle `Customer`, l'accès à `/Genre/Create` est bloqué par `[Authorize(Roles = "Admin")]` et redirige vers `/Identity/Account/AccessDenied`.

![Étape 6 — Accès refusé sur Genre/Create](./screenshots/scenario-06-acces-refuse-genre-create.png)

### 7. Admin crée un genre

Après déconnexion puis connexion avec le compte administrateur (`admin@example.com`), la création du genre `Documentaire` sur `/Genre/Create` réussit et le genre apparaît dans la liste `/Genre`.

![Étape 7 — Création du genre par l'administrateur](./screenshots/scenario-07-admin-creation-genre.png)

### 8. Admin ouvre la liste des utilisateurs

La page `/UserManagement` (accessible uniquement au rôle `Admin`) affiche la liste des utilisateurs avec leur adresse e-mail et leur ville, dont `client.scenario@example.com` (`Tunis`).

![Étape 8 — Liste des utilisateurs avec e-mails et villes](./screenshots/scenario-08-admin-liste-utilisateurs.png)

## Ce qui n'a pas marché et comment je l'ai résolu

- **Choix du `DbContext` dans le repository générique** : le repository générique ne savait pas quel `DbContext` utiliser entre `ApplicationDbContext` et `RentalDbContext`. J'ai lié les repositories explicitement au contexte concerné.
- **Captive dependency sur `MovieService`** : enregistré temporairement en singleton, `MovieService` dépendait d'un repository scoped et provoquait une `InvalidOperationException` au démarrage. Je l'ai enregistré en scoped.
- **Concurrence lors d'une location** : deux clients pouvaient tenter de louer le même film en même temps. J'ai ajouté `[ConcurrencyCheck]` sur `Movie.IsAvailable` et géré `DbUpdateConcurrencyException` dans `RentalService`; une seule location est maintenant enregistrée.
- **Faille IDOR sur le détail d'une location** : un client pouvait essayer de consulter la location d'un autre en changeant l'identifiant dans l'URL (`/Rental/Details/{id}`). Le service vérifie maintenant à la fois l'identifiant de la location et le `CustomerId` du client connecté (HTTP 404 sinon).
- **Lien « Mes locations » visible pour les anonymes** : dans `Views/Shared/_Layout.cshtml`, le lien « Mes locations » s'affichait même sans être connecté, contrairement au scénario 1. Je l'ai conditionné avec `@if (User.Identity?.IsAuthenticated == true)`.
- **Route `/Rental/MesLocations`** : l'action de liste des locations s'appelait uniquement `Index`, ce qui provoquait un 404 après connexion si l'utilisateur venait de `/Rental/MesLocations`. J'ai ajouté l'action `MesLocations()` qui délègue à `Index()` en spécifiant explicitement la vue `"Index"`.


