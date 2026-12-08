using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalamak.Infrastructure.Persistence.Migrations;

/// <summary>
/// Center posts become public so visitors who are not signed in can read the home feed.
/// Data only (PostVisibility: Public = 0, Parents = 1); the schema is unchanged.
/// </summary>
[DbContext(typeof(KalamakDbContext))]
[Migration("20261208170500_PublicCenterPosts")]
public partial class PublicCenterPosts : Migration
{
    private const string CenterAdminAuthors = """
        AuthorId IN (
            SELECT ur.UserId FROM AspNetUserRoles ur
            JOIN AspNetRoles r ON r.Id = ur.RoleId
            WHERE r.NormalizedName = 'CENTERADMIN')
        """;

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"UPDATE Posts SET Visibility = 0 WHERE Visibility = 1 AND {CenterAdminAuthors};");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"UPDATE Posts SET Visibility = 1 WHERE Visibility = 0 AND {CenterAdminAuthors};");
    }
}
