using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalamak.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChildPrivacyAndGuardians : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Children_Consent",
                table: "Children");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Children_Consent",
                table: "Children",
                sql: "[ConsentCaptured] = 1");
        }
    }
}
