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
