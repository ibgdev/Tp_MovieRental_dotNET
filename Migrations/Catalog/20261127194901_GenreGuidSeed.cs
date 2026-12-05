using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ASPCoreFirstApp.Migrations.Catalog
{
    /// <inheritdoc />
    public partial class GenreGuidSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE "__GenresNew" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_Genres" PRIMARY KEY,
                    "Name" TEXT NOT NULL
                );

                INSERT INTO "__GenresNew" ("Id", "Name") VALUES
                    ('84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 'Action'),
                    ('79e6f638-d7e7-4f63-8365-f172cb925381', 'Drame'),
                    ('3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 'Science-fiction');

                CREATE TABLE "__MoviesNew" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Movies" PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "GenreId" TEXT NOT NULL,
                    "IsAvailable" INTEGER NOT NULL,
                    CONSTRAINT "FK_Movies_Genres_GenreId"
                        FOREIGN KEY ("GenreId") REFERENCES "__GenresNew" ("Id") ON DELETE CASCADE
                );

                INSERT INTO "__MoviesNew" ("Id", "Name", "GenreId", "IsAvailable")
                SELECT "Id", "Name",
                    CASE "GenreId"
                        WHEN 1 THEN '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285'
                        WHEN 2 THEN '79e6f638-d7e7-4f63-8365-f172cb925381'
                        WHEN 3 THEN '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c'
                    END,
                    "IsAvailable"
                FROM "Movies";

                DROP TABLE "Movies";
                DROP TABLE "Genres";
                ALTER TABLE "__GenresNew" RENAME TO "Genres";
                ALTER TABLE "__MoviesNew" RENAME TO "Movies";

                CREATE INDEX "IX_Movies_GenreId" ON "Movies" ("GenreId");

                INSERT INTO "Movies" ("Id", "Name", "GenreId", "IsAvailable") VALUES
                    (4, 'Inception', '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
                    (5, 'Gladiator', '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 1),
                    (6, 'Interstellar', '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE "__GenresOld" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Genres" PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL
                );

                INSERT INTO "__GenresOld" ("Id", "Name") VALUES
                    (1, 'Action'),
                    (2, 'Drame'),
                    (3, 'Comédie');

                CREATE TABLE "__MoviesOld" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Movies" PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "GenreId" INTEGER NOT NULL,
                    "IsAvailable" INTEGER NOT NULL,
                    CONSTRAINT "FK_Movies_Genres_GenreId"
                        FOREIGN KEY ("GenreId") REFERENCES "__GenresOld" ("Id") ON DELETE CASCADE
                );

                INSERT INTO "__MoviesOld" ("Id", "Name", "GenreId", "IsAvailable")
                SELECT "Id", "Name",
                    CASE "GenreId"
                        WHEN '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285' THEN 1
                        WHEN '79e6f638-d7e7-4f63-8365-f172cb925381' THEN 2
                        WHEN '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c' THEN 3
                    END,
                    "IsAvailable"
                FROM "Movies"
                WHERE "Id" NOT IN (4, 5, 6);

                DROP TABLE "Movies";
                DROP TABLE "Genres";
                ALTER TABLE "__GenresOld" RENAME TO "Genres";
                ALTER TABLE "__MoviesOld" RENAME TO "Movies";

                CREATE INDEX "IX_Movies_GenreId" ON "Movies" ("GenreId");
                """);
        }
    }
}
