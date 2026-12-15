using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationDashboard.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFaceTemplateThumbnail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Thumbnail",
                table: "FaceTemplates",
                type: "BLOB",
                maxLength: 32000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Thumbnail",
                table: "FaceTemplates");
        }
    }
}
