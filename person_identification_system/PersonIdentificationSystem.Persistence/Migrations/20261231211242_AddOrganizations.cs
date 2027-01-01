using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationSystem.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IdentificationAttempts_AttemptedAtUtc",
                table: "IdentificationAttempts");

            migrationBuilder.DropIndex(
                name: "IX_Cameras_Name",
                table: "Cameras");

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Users",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Persons",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "IdentificationAttempts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "CaseFiles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Cameras",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                });

            // Everything recorded so far belongs to one organization; it worked with cases and alerts.
            // The columns above were filled with the same id.
            migrationBuilder.Sql(
                """
                INSERT INTO "Organizations" ("Id", "Name", "Mode", "IsActive", "CreatedAtUtc")
                VALUES ('00000000-0000-0000-0000-000000000001', 'Default', 'PublicSafety', TRUE, now());
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Persons_OrganizationId_FullName",
                table: "Persons",
                columns: new[] { "OrganizationId", "FullName" });

            migrationBuilder.CreateIndex(
                name: "IX_IdentificationAttempts_OrganizationId_AttemptedAtUtc",
                table: "IdentificationAttempts",
                columns: new[] { "OrganizationId", "AttemptedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Cameras_OrganizationId_Name",
                table: "Cameras",
                columns: new[] { "OrganizationId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_Name",
                table: "Organizations",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_Persons_OrganizationId_FullName",
                table: "Persons");

            migrationBuilder.DropIndex(
                name: "IX_IdentificationAttempts_OrganizationId_AttemptedAtUtc",
                table: "IdentificationAttempts");

            migrationBuilder.DropIndex(
                name: "IX_Cameras_OrganizationId_Name",
                table: "Cameras");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Persons");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "IdentificationAttempts");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "CaseFiles");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Cameras");

            migrationBuilder.CreateIndex(
                name: "IX_IdentificationAttempts_AttemptedAtUtc",
                table: "IdentificationAttempts",
                column: "AttemptedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Cameras_Name",
                table: "Cameras",
                column: "Name",
                unique: true);
        }
    }
}
