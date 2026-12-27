using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftLog.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Boilers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tag = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Boilers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OperatingLimits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BoilerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Parameter = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Low = table.Column<double>(type: "REAL", nullable: true),
                    High = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatingLimits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperatingLimits_Boilers_BoilerId",
                        column: x => x.BoilerId,
                        principalTable: "Boilers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Shifts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BoilerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Shift = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    OperatorName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    LowWaterCutoffTested = table.Column<bool>(type: "INTEGER", nullable: false),
                    BottomBlowdownDone = table.Column<bool>(type: "INTEGER", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    ClosedAt = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shifts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Shifts_Boilers_BoilerId",
                        column: x => x.BoilerId,
                        principalTable: "Boilers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Readings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ShiftLogEntryId = table.Column<int>(type: "INTEGER", nullable: false),
                    TakenAt = table.Column<long>(type: "INTEGER", nullable: false),
                    SteamPressureKPa = table.Column<double>(type: "REAL", nullable: false),
                    DrumLevelPercent = table.Column<double>(type: "REAL", nullable: false),
                    FeedwaterTempC = table.Column<double>(type: "REAL", nullable: false),
                    StackTempC = table.Column<double>(type: "REAL", nullable: false),
                    FlueO2Percent = table.Column<double>(type: "REAL", nullable: false),
                    ConductivityUsCm = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Readings_Shifts_ShiftLogEntryId",
                        column: x => x.ShiftLogEntryId,
                        principalTable: "Shifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Boilers_Tag",
                table: "Boilers",
                column: "Tag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperatingLimits_BoilerId_Parameter",
                table: "OperatingLimits",
                columns: new[] { "BoilerId", "Parameter" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Readings_ShiftLogEntryId_TakenAt",
                table: "Readings",
                columns: new[] { "ShiftLogEntryId", "TakenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Shifts_BoilerId_Date_Shift",
                table: "Shifts",
                columns: new[] { "BoilerId", "Date", "Shift" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OperatingLimits");

            migrationBuilder.DropTable(
                name: "Readings");

            migrationBuilder.DropTable(
                name: "Shifts");

            migrationBuilder.DropTable(
                name: "Boilers");
        }
    }
}
