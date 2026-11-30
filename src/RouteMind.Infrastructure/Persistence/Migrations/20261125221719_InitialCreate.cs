using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace RouteMind.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261125221719_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:postgis", ",,");

        migrationBuilder.CreateTable(
            name: "Drivers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                LicenseNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Drivers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                OrderCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                CustomerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                CustomerPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                DeliveryAddress = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: false),
                WeightKg = table.Column<double>(type: "double precision", nullable: false),
                VolumeM3 = table.Column<double>(type: "double precision", nullable: false),
                PreferredDeliveryTimeStartUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                PreferredDeliveryTimeEndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Orders", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RoutePlans",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                VehicleId = table.Column<Guid>(type: "uuid", nullable: true),
                DriverId = table.Column<Guid>(type: "uuid", nullable: true),
                ScheduledDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                TotalEstimatedDistanceKm = table.Column<double>(type: "double precision", nullable: false),
                TotalEstimatedDurationMinutes = table.Column<double>(type: "double precision", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoutePlans", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tenants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Slug = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                ContactEmail = table.Column<string>(type: "text", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tenants", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Vehicles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                PlateNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                MaxWeightKg = table.Column<double>(type: "double precision", nullable: false),
                MaxVolumeM3 = table.Column<double>(type: "double precision", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vehicles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RouteStops",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                RoutePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                DeliveryOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Proof_SignatureUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Proof_PhotoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Proof_Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Proof_TimestampUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RouteStops", x => x.Id);
                table.ForeignKey(
                    name: "FK_RouteStops_RoutePlans_RoutePlanId",
                    column: x => x.RoutePlanId,
                    principalTable: "RoutePlans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Drivers_TenantId",
            table: "Drivers",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_TenantId",
            table: "Orders",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_TenantId_OrderCode",
            table: "Orders",
            columns: new[] { "TenantId", "OrderCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RoutePlans_TenantId",
            table: "RoutePlans",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_RoutePlanId",
            table: "RouteStops",
            column: "RoutePlanId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_TenantId",
            table: "RouteStops",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Tenants_Slug",
            table: "Tenants",
            column: "Slug",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_TenantId_PlateNumber",
            table: "Vehicles",
            columns: new[] { "TenantId", "PlateNumber" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Drivers");

        migrationBuilder.DropTable(
            name: "Orders");

        migrationBuilder.DropTable(
            name: "RouteStops");

        migrationBuilder.DropTable(
            name: "Tenants");

        migrationBuilder.DropTable(
            name: "Vehicles");

        migrationBuilder.DropTable(
            name: "RoutePlans");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:postgis", ",,");
    }
}
