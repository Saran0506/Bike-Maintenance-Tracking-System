using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BikeMaintenance.Migrations
{
    /// <inheritdoc />
    public partial class AddMechanicAssignmentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MechanicAssignment",
                columns: table => new
                {
                    AssignmentId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BookingId = table.Column<int>(type: "INTEGER", nullable: false),
                    MechanicId = table.Column<string>(type: "TEXT", nullable: false),
                    AssignedByAdminId = table.Column<string>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MechanicAssignment", x => x.AssignmentId);
                    table.ForeignKey(
                        name: "FK_MechanicAssignment_ServiceBooking_BookingId",
                        column: x => x.BookingId,
                        principalTable: "ServiceBooking",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MechanicAssignment_Users_AssignedByAdminId",
                        column: x => x.AssignedByAdminId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MechanicAssignment_Users_MechanicId",
                        column: x => x.MechanicId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MechanicAssignment_AssignedByAdminId",
                table: "MechanicAssignment",
                column: "AssignedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_MechanicAssignment_BookingId",
                table: "MechanicAssignment",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MechanicAssignment_MechanicId",
                table: "MechanicAssignment",
                column: "MechanicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MechanicAssignment");
        }
    }
}
