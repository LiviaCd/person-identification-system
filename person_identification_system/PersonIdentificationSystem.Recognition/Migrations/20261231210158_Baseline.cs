using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationSystem.Recognition.Migrations
{
    /// <inheritdoc />
    public partial class Baseline : Migration
    {
        /// <summary>
        /// Databases made before migrations, by EnsureCreated, already have the table: they keep it and
        /// its rows, and only get what an older version of it lacks. An empty database gets all of it.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS "FaceTemplates" (
                    "Id" uuid NOT NULL,
                    "PersonId" uuid NOT NULL,
                    "Embedding" text NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "Thumbnail" bytea,
                    CONSTRAINT "PK_FaceTemplates" PRIMARY KEY ("Id")
                );
                ALTER TABLE "FaceTemplates" ADD COLUMN IF NOT EXISTS "Thumbnail" bytea;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FaceTemplates");
        }
    }
}
