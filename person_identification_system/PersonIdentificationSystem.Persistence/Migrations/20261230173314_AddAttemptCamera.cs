using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationSystem.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttemptCamera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Camera",
                table: "IdentificationAttempts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_IdentificationAttempts_MatchedPersonId_AttemptedAtUtc",
                table: "IdentificationAttempts",
                columns: new[] { "MatchedPersonId", "AttemptedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IdentificationAttempts_MatchedPersonId_AttemptedAtUtc",
                table: "IdentificationAttempts");

            migrationBuilder.DropColumn(
                name: "Camera",
                table: "IdentificationAttempts");
        }
    }
}
