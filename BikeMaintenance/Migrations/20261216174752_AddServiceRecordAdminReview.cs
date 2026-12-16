using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BikeMaintenance.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceRecordAdminReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdminReviewNotes",
                table: "ServiceRecord",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReviewedByAdmin",
                table: "ServiceRecord",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "ServiceRecord",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedByAdminId",
                table: "ServiceRecord",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRecord_ReviewedByAdminId",
                table: "ServiceRecord",
                column: "ReviewedByAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRecord_Users_ReviewedByAdminId",
                table: "ServiceRecord",
                column: "ReviewedByAdminId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRecord_Users_ReviewedByAdminId",
                table: "ServiceRecord");

            migrationBuilder.DropIndex(
                name: "IX_ServiceRecord_ReviewedByAdminId",
                table: "ServiceRecord");

            migrationBuilder.DropColumn(
                name: "AdminReviewNotes",
                table: "ServiceRecord");

            migrationBuilder.DropColumn(
                name: "IsReviewedByAdmin",
                table: "ServiceRecord");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "ServiceRecord");

            migrationBuilder.DropColumn(
                name: "ReviewedByAdminId",
                table: "ServiceRecord");
        }
    }
}
