using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalamak.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SingleCenterNoBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_CenterBranches_BranchId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecialistAvailabilities_CenterBranches_BranchId",
                table: "SpecialistAvailabilities");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecialistSchedules_CenterBranches_BranchId",
                table: "SpecialistSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_TherapyRooms_CenterBranches_BranchId",
                table: "TherapyRooms");

            migrationBuilder.DropTable(
                name: "SpecialistBranches");

            migrationBuilder.DropTable(
                name: "CenterBranches");

            migrationBuilder.DropIndex(
                name: "IX_TherapyRooms_BranchId",
                table: "TherapyRooms");

            migrationBuilder.DropIndex(
                name: "IX_SpecialistSchedules_BranchId",
                table: "SpecialistSchedules");

            migrationBuilder.DropIndex(
                name: "IX_SpecialistSchedules_SpecialistId_BranchId_DayOfWeek",
                table: "SpecialistSchedules");

            migrationBuilder.DropIndex(
                name: "IX_SpecialistAvailabilities_BranchId",
                table: "SpecialistAvailabilities");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_BranchId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "TherapyRooms");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SpecialistTimeOffs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SpecialistSchedules");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SpecialistAvailabilities");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Appointments");

            migrationBuilder.AddColumn<bool>(
                name: "IsPrimary",
                table: "Centers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistSchedules_SpecialistId_DayOfWeek",
                table: "SpecialistSchedules",
                columns: new[] { "SpecialistId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Centers_IsPrimary",
                table: "Centers",
                column: "IsPrimary",
                unique: true,
                filter: "[IsPrimary] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SpecialistSchedules_SpecialistId_DayOfWeek",
                table: "SpecialistSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Centers_IsPrimary",
                table: "Centers");

            migrationBuilder.DropColumn(
                name: "IsPrimary",
                table: "Centers");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "TherapyRooms",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "SpecialistTimeOffs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "SpecialistSchedules",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "SpecialistAvailabilities",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "Appointments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "CenterBranches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CenterBranches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CenterBranches_Centers_CenterId",
                        column: x => x.CenterId,
                        principalTable: "Centers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SpecialistBranches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SpecialistId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecialistBranches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecialistBranches_CenterBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "CenterBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SpecialistBranches_Specialists_SpecialistId",
                        column: x => x.SpecialistId,
                        principalTable: "Specialists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TherapyRooms_BranchId",
                table: "TherapyRooms",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistSchedules_BranchId",
                table: "SpecialistSchedules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistSchedules_SpecialistId_BranchId_DayOfWeek",
                table: "SpecialistSchedules",
                columns: new[] { "SpecialistId", "BranchId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistAvailabilities_BranchId",
                table: "SpecialistAvailabilities",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_BranchId",
                table: "Appointments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_CenterBranches_CenterId_City",
                table: "CenterBranches",
                columns: new[] { "CenterId", "City" });

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistBranches_BranchId",
                table: "SpecialistBranches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecialistBranches_SpecialistId",
                table: "SpecialistBranches",
                column: "SpecialistId");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_CenterBranches_BranchId",
                table: "Appointments",
                column: "BranchId",
                principalTable: "CenterBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecialistAvailabilities_CenterBranches_BranchId",
                table: "SpecialistAvailabilities",
                column: "BranchId",
                principalTable: "CenterBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecialistSchedules_CenterBranches_BranchId",
                table: "SpecialistSchedules",
                column: "BranchId",
                principalTable: "CenterBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TherapyRooms_CenterBranches_BranchId",
                table: "TherapyRooms",
                column: "BranchId",
                principalTable: "CenterBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
