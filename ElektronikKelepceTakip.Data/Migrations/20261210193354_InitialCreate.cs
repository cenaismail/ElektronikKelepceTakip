using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElektronikKelepceTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrimeTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrimeTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Officers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BadgeNumber = table.Column<string>(type: "TEXT", nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    Rank = table.Column<string>(type: "TEXT", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    FailedLoginCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LockoutEnd = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Officers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestrictedZones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    ZoneType = table.Column<string>(type: "TEXT", maxLength: 21, nullable: false),
                    CenterX = table.Column<float>(type: "REAL", nullable: true),
                    CenterY = table.Column<float>(type: "REAL", nullable: true),
                    Radius = table.Column<float>(type: "REAL", nullable: true),
                    Left = table.Column<float>(type: "REAL", nullable: true),
                    Top = table.Column<float>(type: "REAL", nullable: true),
                    Width = table.Column<float>(type: "REAL", nullable: true),
                    Height = table.Column<float>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestrictedZones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Victims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    X = table.Column<float>(type: "REAL", nullable: false),
                    Y = table.Column<float>(type: "REAL", nullable: false),
                    LastSignalTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Victims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonitoredPersons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    TcNo = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    PhotoPath = table.Column<string>(type: "TEXT", nullable: false),
                    BatteryLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    X = table.Column<float>(type: "REAL", nullable: false),
                    Y = table.Column<float>(type: "REAL", nullable: false),
                    LastSignalTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsTampered = table.Column<bool>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    LegalBasis = table.Column<int>(type: "INTEGER", nullable: false),
                    CrimeTypeId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonitoredPersons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonitoredPersons_CrimeTypes_CrimeTypeId",
                        column: x => x.CrimeTypeId,
                        principalTable: "CrimeTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ZoneCrimeRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CrimeTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    RestrictedZoneId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneCrimeRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZoneCrimeRules_CrimeTypes_CrimeTypeId",
                        column: x => x.CrimeTypeId,
                        principalTable: "CrimeTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ZoneCrimeRules_RestrictedZones_RestrictedZoneId",
                        column: x => x.RestrictedZoneId,
                        principalTable: "RestrictedZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Alarms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Severity = table.Column<int>(type: "INTEGER", nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    StartTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MonitoredPersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    VictimId = table.Column<int>(type: "INTEGER", nullable: true),
                    RestrictedZoneId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alarms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alarms_MonitoredPersons_MonitoredPersonId",
                        column: x => x.MonitoredPersonId,
                        principalTable: "MonitoredPersons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Alarms_RestrictedZones_RestrictedZoneId",
                        column: x => x.RestrictedZoneId,
                        principalTable: "RestrictedZones",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Alarms_Victims_VictimId",
                        column: x => x.VictimId,
                        principalTable: "Victims",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProtectionOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MonitoredPersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    VictimId = table.Column<int>(type: "INTEGER", nullable: false),
                    MinDistanceMeters = table.Column<int>(type: "INTEGER", nullable: false),
                    StartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProtectionOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProtectionOrders_MonitoredPersons_MonitoredPersonId",
                        column: x => x.MonitoredPersonId,
                        principalTable: "MonitoredPersons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProtectionOrders_Victims_VictimId",
                        column: x => x.VictimId,
                        principalTable: "Victims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LogEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false),
                    OfficerId = table.Column<int>(type: "INTEGER", nullable: true),
                    MonitoredPersonId = table.Column<int>(type: "INTEGER", nullable: true),
                    AlarmId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LogEntries_Alarms_AlarmId",
                        column: x => x.AlarmId,
                        principalTable: "Alarms",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LogEntries_MonitoredPersons_MonitoredPersonId",
                        column: x => x.MonitoredPersonId,
                        principalTable: "MonitoredPersons",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LogEntries_Officers_OfficerId",
                        column: x => x.OfficerId,
                        principalTable: "Officers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alarms_MonitoredPersonId",
                table: "Alarms",
                column: "MonitoredPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Alarms_RestrictedZoneId",
                table: "Alarms",
                column: "RestrictedZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Alarms_VictimId",
                table: "Alarms",
                column: "VictimId");

            migrationBuilder.CreateIndex(
                name: "IX_LogEntries_AlarmId",
                table: "LogEntries",
                column: "AlarmId");

            migrationBuilder.CreateIndex(
                name: "IX_LogEntries_MonitoredPersonId",
                table: "LogEntries",
                column: "MonitoredPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_LogEntries_OfficerId",
                table: "LogEntries",
                column: "OfficerId");

            migrationBuilder.CreateIndex(
                name: "IX_MonitoredPersons_CrimeTypeId",
                table: "MonitoredPersons",
                column: "CrimeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_MonitoredPersons_TcNo",
                table: "MonitoredPersons",
                column: "TcNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Officers_BadgeNumber",
                table: "Officers",
                column: "BadgeNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProtectionOrders_MonitoredPersonId",
                table: "ProtectionOrders",
                column: "MonitoredPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_ProtectionOrders_VictimId",
                table: "ProtectionOrders",
                column: "VictimId");

            migrationBuilder.CreateIndex(
                name: "IX_ZoneCrimeRules_CrimeTypeId",
                table: "ZoneCrimeRules",
                column: "CrimeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ZoneCrimeRules_RestrictedZoneId",
                table: "ZoneCrimeRules",
                column: "RestrictedZoneId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LogEntries");

            migrationBuilder.DropTable(
                name: "ProtectionOrders");

            migrationBuilder.DropTable(
                name: "ZoneCrimeRules");

            migrationBuilder.DropTable(
                name: "Alarms");

            migrationBuilder.DropTable(
                name: "Officers");

            migrationBuilder.DropTable(
                name: "MonitoredPersons");

            migrationBuilder.DropTable(
                name: "RestrictedZones");

            migrationBuilder.DropTable(
                name: "Victims");

            migrationBuilder.DropTable(
                name: "CrimeTypes");
        }
    }
}
