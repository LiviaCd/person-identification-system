using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationSystem.Recognition.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "FaceTemplates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000001"));

            migrationBuilder.CreateIndex(
                name: "IX_FaceTemplates_OrganizationId",
                table: "FaceTemplates",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FaceTemplates_OrganizationId",
                table: "FaceTemplates");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "FaceTemplates");
        }
    }
}
