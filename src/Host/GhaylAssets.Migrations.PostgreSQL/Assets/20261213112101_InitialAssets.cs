using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylAssets.Migrations.PostgreSQL.Assets;

/// <inheritdoc />
public partial class _20261213112101_InitialAssets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "assets");

        migrationBuilder.CreateTable(
            name: "Observations",
            schema: "assets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                RoundId = table.Column<Guid>(type: "uuid", nullable: false),
                Actor = table.Column<Guid>(type: "uuid", nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Location = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Observations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Records",
            schema: "assets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                Reminder = table.Column<DateOnly>(type: "date", nullable: true),
                Location = table.Column<string>(type: "text", nullable: false),
                Category = table.Column<string>(type: "text", nullable: true),
                PlanDue = table.Column<DateOnly>(type: "date", nullable: true),
                Planner = table.Column<Guid>(type: "uuid", nullable: true),
                Retired = table.Column<bool>(type: "boolean", nullable: false),
                HasException = table.Column<bool>(type: "boolean", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Version = table.Column<int>(type: "integer", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Records", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Movements",
            schema: "assets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Movements", x => x.Id);
                table.ForeignKey(
                    name: "FK_Movements_Records_AssetId",
                    column: x => x.AssetId,
                    principalSchema: "assets",
                    principalTable: "Records",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Movements_AssetId",
            schema: "assets",
            table: "Movements",
            column: "AssetId");

        migrationBuilder.CreateIndex(
            name: "IX_Movements_TenantId_UnitId_AssetId_Sequence",
            schema: "assets",
            table: "Movements",
            columns: new[] { "TenantId", "UnitId", "AssetId", "Sequence" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Movements_TenantId_UnitId_OperationId",
            schema: "assets",
            table: "Movements",
            columns: new[] { "TenantId", "UnitId", "OperationId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Observations_TenantId_UnitId_RoundId_AssetId",
            schema: "assets",
            table: "Observations",
            columns: new[] { "TenantId", "UnitId", "RoundId", "AssetId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_Code",
            schema: "assets",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_Location_Category",
            schema: "assets",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "Location", "Category" });

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_Reminder",
            schema: "assets",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "Reminder" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Movements",
            schema: "assets");

        migrationBuilder.DropTable(
            name: "Observations",
            schema: "assets");

        migrationBuilder.DropTable(
            name: "Records",
            schema: "assets");
    }
}
