using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BikeMaintenance.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceRecordTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceRecord",
                columns: table => new
                {
                    ServiceRecordId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BookingId = table.Column<int>(type: "INTEGER", nullable: true),
                    BikeId = table.Column<int>(type: "INTEGER", nullable: false),
                    MechanicId = table.Column<string>(type: "TEXT", nullable: false),
                    ServiceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NextServiceDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    OdometerKm = table.Column<int>(type: "INTEGER", nullable: true),
                    LaborCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceRecord", x => x.ServiceRecordId);
                    table.ForeignKey(
                        name: "FK_ServiceRecord_Bike_BikeId",
                        column: x => x.BikeId,
                        principalTable: "Bike",
                        principalColumn: "BikeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceRecord_ServiceBooking_BookingId",
                        column: x => x.BookingId,
                        principalTable: "ServiceBooking",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ServiceRecord_Users_MechanicId",
                        column: x => x.MechanicId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceTask",
                columns: table => new
                {
                    ServiceTaskId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ServiceRecordId = table.Column<int>(type: "INTEGER", nullable: false),
                    TaskType = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Cost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsCompleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceTask", x => x.ServiceTaskId);
                    table.ForeignKey(
                        name: "FK_ServiceTask_ServiceRecord_ServiceRecordId",
                        column: x => x.ServiceRecordId,
                        principalTable: "ServiceRecord",
                        principalColumn: "ServiceRecordId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRecord_BikeId",
                table: "ServiceRecord",
                column: "BikeId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRecord_BookingId",
                table: "ServiceRecord",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRecord_MechanicId",
                table: "ServiceRecord",
                column: "MechanicId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceTask_ServiceRecordId",
                table: "ServiceTask",
                column: "ServiceRecordId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceTask");

            migrationBuilder.DropTable(
                name: "ServiceRecord");
        }
    }
}
