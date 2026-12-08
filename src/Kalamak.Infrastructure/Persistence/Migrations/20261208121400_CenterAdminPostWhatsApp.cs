using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalamak.Infrastructure.Persistence.Migrations;

[DbContext(typeof(KalamakDbContext))]
[Migration("20261208121400_CenterAdminPostWhatsApp")]
public partial class CenterAdminPostWhatsApp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "WhatsAppNumber",
            table: "Posts",
            type: "nvarchar(15)",
            maxLength: 15,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "WhatsAppNumber",
            table: "Posts");
    }
}
