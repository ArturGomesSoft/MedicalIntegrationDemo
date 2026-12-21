using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalIntegrationDemo.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Patients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PatientIdentifier = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    AssigningAuthority = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Sex = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Patients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProcessedHl7Messages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SendingApplication = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SendingFacility = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    MessageControlId = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AcknowledgmentCode = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    AcknowledgmentMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessedHl7Messages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImagingOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlacerOrderNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FillerOrderNumber = table.Column<string>(type: "TEXT", nullable: true),
                    OrderControl = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    ProcedureCode = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ProcedureDescription = table.Column<string>(type: "TEXT", nullable: false),
                    AccessionNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PatientId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImagingOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImagingOrders_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImagingOrders_PatientId",
                table: "ImagingOrders",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_AssigningAuthority_PatientIdentifier",
                table: "Patients",
                columns: new[] { "AssigningAuthority", "PatientIdentifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedHl7Messages_SendingApplication_SendingFacility_MessageControlId",
                table: "ProcessedHl7Messages",
                columns: new[] { "SendingApplication", "SendingFacility", "MessageControlId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImagingOrders");

            migrationBuilder.DropTable(
                name: "ProcessedHl7Messages");

            migrationBuilder.DropTable(
                name: "Patients");
        }
    }
}
