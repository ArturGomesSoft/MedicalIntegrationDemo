using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalIntegrationDemo.Migrations
{
    /// <inheritdoc />
    public partial class AddImagingOrderSchedulingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Modality",
                table: "ImagingOrders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledDateTime",
                table: "ImagingOrders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduledProcedureStepId",
                table: "ImagingOrders",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Modality",
                table: "ImagingOrders");

            migrationBuilder.DropColumn(
                name: "ScheduledDateTime",
                table: "ImagingOrders");

            migrationBuilder.DropColumn(
                name: "ScheduledProcedureStepId",
                table: "ImagingOrders");
        }
    }
}
