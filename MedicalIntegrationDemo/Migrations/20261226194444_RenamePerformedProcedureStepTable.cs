using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalIntegrationDemo.Migrations
{
    /// <inheritdoc />
    public partial class RenamePerformedProcedureStepTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PerformedProcedureStep_ImagingOrders_ImagingOrderId",
                table: "PerformedProcedureStep");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PerformedProcedureStep",
                table: "PerformedProcedureStep");

            migrationBuilder.RenameTable(
                name: "PerformedProcedureStep",
                newName: "PerformedProcedureSteps");

            migrationBuilder.RenameIndex(
                name: "IX_PerformedProcedureStep_SopInstanceUid",
                table: "PerformedProcedureSteps",
                newName: "IX_PerformedProcedureSteps_SopInstanceUid");

            migrationBuilder.RenameIndex(
                name: "IX_PerformedProcedureStep_ImagingOrderId",
                table: "PerformedProcedureSteps",
                newName: "IX_PerformedProcedureSteps_ImagingOrderId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PerformedProcedureSteps",
                table: "PerformedProcedureSteps",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PerformedProcedureSteps_ImagingOrders_ImagingOrderId",
                table: "PerformedProcedureSteps",
                column: "ImagingOrderId",
                principalTable: "ImagingOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PerformedProcedureSteps_ImagingOrders_ImagingOrderId",
                table: "PerformedProcedureSteps");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PerformedProcedureSteps",
                table: "PerformedProcedureSteps");

            migrationBuilder.RenameTable(
                name: "PerformedProcedureSteps",
                newName: "PerformedProcedureStep");

            migrationBuilder.RenameIndex(
                name: "IX_PerformedProcedureSteps_SopInstanceUid",
                table: "PerformedProcedureStep",
                newName: "IX_PerformedProcedureStep_SopInstanceUid");

            migrationBuilder.RenameIndex(
                name: "IX_PerformedProcedureSteps_ImagingOrderId",
                table: "PerformedProcedureStep",
                newName: "IX_PerformedProcedureStep_ImagingOrderId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PerformedProcedureStep",
                table: "PerformedProcedureStep",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PerformedProcedureStep_ImagingOrders_ImagingOrderId",
                table: "PerformedProcedureStep",
                column: "ImagingOrderId",
                principalTable: "ImagingOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
