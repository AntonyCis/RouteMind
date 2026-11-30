DO $EFHistory$
BEGIN
    IF pg_catalog.to_regclass('"__EFMigrationsHistory"') IS NULL THEN
        BEGIN
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);
        EXCEPTION WHEN duplicate_schema OR duplicate_table OR duplicate_object OR unique_violation THEN
            NULL;
        END;
        PERFORM 1 FROM pg_catalog.pg_class LIMIT 1;
    END IF;
END $EFHistory$;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE EXTENSION IF NOT EXISTS postgis CASCADE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "Drivers" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "FirstName" character varying(100) NOT NULL,
        "LastName" character varying(100) NOT NULL,
        "Phone" character varying(30) NOT NULL,
        "LicenseNumber" character varying(50) NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Drivers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "Orders" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "OrderCode" character varying(50) NOT NULL,
        "CustomerName" character varying(150) NOT NULL,
        "CustomerPhone" character varying(30) NOT NULL,
        "DeliveryAddress" character varying(300) NOT NULL,
        "Location" geometry(Point, 4326) NOT NULL,
        "WeightKg" double precision NOT NULL,
        "VolumeM3" double precision NOT NULL,
        "PreferredDeliveryTimeStartUtc" timestamp with time zone,
        "PreferredDeliveryTimeEndUtc" timestamp with time zone,
        "Status" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Orders" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "RoutePlans" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" character varying(150) NOT NULL,
        "VehicleId" uuid,
        "DriverId" uuid,
        "ScheduledDateUtc" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "TotalEstimatedDistanceKm" double precision NOT NULL,
        "TotalEstimatedDurationMinutes" double precision NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_RoutePlans" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "Tenants" (
        "Id" uuid NOT NULL,
        "Name" character varying(150) NOT NULL,
        "Slug" character varying(60) NOT NULL,
        "ContactEmail" text,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Tenants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "Vehicles" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PlateNumber" character varying(20) NOT NULL,
        "Model" character varying(100) NOT NULL,
        "MaxWeightKg" double precision NOT NULL,
        "MaxVolumeM3" double precision NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Vehicles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE TABLE "RouteStops" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "RoutePlanId" uuid NOT NULL,
        "DeliveryOrderId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Location" geometry(Point, 4326) NOT NULL,
        "Status" integer NOT NULL,
        "Proof_SignatureUrl" character varying(500),
        "Proof_PhotoUrl" character varying(500),
        "Proof_Notes" character varying(1000),
        "Proof_TimestampUtc" timestamp with time zone,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_RouteStops" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RouteStops_RoutePlans_RoutePlanId" FOREIGN KEY ("RoutePlanId") REFERENCES "RoutePlans" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE INDEX "IX_Drivers_TenantId" ON "Drivers" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE INDEX "IX_Orders_TenantId" ON "Orders" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Orders_TenantId_OrderCode" ON "Orders" ("TenantId", "OrderCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE INDEX "IX_RoutePlans_TenantId" ON "RoutePlans" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE INDEX "IX_RouteStops_RoutePlanId" ON "RouteStops" ("RoutePlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE INDEX "IX_RouteStops_TenantId" ON "RouteStops" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Tenants_Slug" ON "Tenants" ("Slug");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Vehicles_TenantId_PlateNumber" ON "Vehicles" ("TenantId", "PlateNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125221719_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261125221719_InitialCreate', '11.0.0');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    ALTER TABLE "Tenants" ALTER COLUMN "ContactEmail" TYPE character varying(200);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    ALTER TABLE "Tenants" ADD "TaxId" character varying(30) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Email" character varying(200) NOT NULL,
        "PasswordHash" character varying(500) NOT NULL,
        "FullName" character varying(150) NOT NULL,
        "Role" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAtUtc" timestamp with time zone NOT NULL,
        "UpdatedAtUtc" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    CREATE UNIQUE INDEX "IX_Tenants_TaxId" ON "Tenants" ("TaxId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    CREATE INDEX "IX_Users_TenantId" ON "Users" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130224530_AddTenantUsersAndTaxId') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261130224530_AddTenantUsersAndTaxId', '11.0.0');
    END IF;
END $EF$;
COMMIT;

