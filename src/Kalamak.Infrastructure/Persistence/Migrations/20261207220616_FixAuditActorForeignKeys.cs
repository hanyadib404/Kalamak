using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kalamak.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixAuditActorForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_AspNetUsers_ActorId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_SensitiveDataAccessLogs_AspNetUsers_ActorId",
                table: "SensitiveDataAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_SensitiveDataAccessLogs_ActorId",
                table: "SensitiveDataAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_ActorId",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "ActorId",
                table: "SensitiveDataAccessLogs");

            migrationBuilder.DropColumn(
                name: "ActorId",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveDataAccessLogs_ActorUserId",
                table: "SensitiveDataAccessLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorUserId",
                table: "AuditLogs",
                column: "ActorUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_AspNetUsers_ActorUserId",
                table: "AuditLogs",
                column: "ActorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SensitiveDataAccessLogs_AspNetUsers_ActorUserId",
                table: "SensitiveDataAccessLogs",
                column: "ActorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_AspNetUsers_ActorUserId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_SensitiveDataAccessLogs_AspNetUsers_ActorUserId",
                table: "SensitiveDataAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_SensitiveDataAccessLogs_ActorUserId",
                table: "SensitiveDataAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_ActorUserId",
                table: "AuditLogs");

            migrationBuilder.AddColumn<Guid>(
                name: "ActorId",
                table: "SensitiveDataAccessLogs",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ActorId",
                table: "AuditLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveDataAccessLogs_ActorId",
                table: "SensitiveDataAccessLogs",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorId",
                table: "AuditLogs",
                column: "ActorId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_AspNetUsers_ActorId",
                table: "AuditLogs",
                column: "ActorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SensitiveDataAccessLogs_AspNetUsers_ActorId",
                table: "SensitiveDataAccessLogs",
                column: "ActorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
