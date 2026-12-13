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


