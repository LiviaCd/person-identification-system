using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonIdentificationDashboard.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveFaceTemplatesToRecognition : Migration
    {
        /// <summary>
        /// Only the model changes. The table stays: the Dashboard copies its rows to the Recognition
        /// service at startup, and dropping it before that would lose every enrolled face.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
