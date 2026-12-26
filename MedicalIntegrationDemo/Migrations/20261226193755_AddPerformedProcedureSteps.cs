using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalIntegrationDemo.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformedProcedureSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PerformedProcedureStep",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SopInstanceUid = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    ModalityAeTitle = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ImagingOrderId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerformedProcedureStep", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PerformedProcedureStep_ImagingOrders_ImagingOrderId",
                        column: x => x.ImagingOrderId,
                        principalTable: "ImagingOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PerformedProcedureStep_ImagingOrderId",
                table: "PerformedProcedureStep",
                column: "ImagingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PerformedProcedureStep_SopInstanceUid",
                table: "PerformedProcedureStep",
                column: "SopInstanceUid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PerformedProcedureStep");
        }
    }
}
