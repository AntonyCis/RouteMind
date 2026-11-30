# RouteMind Architecture Overview

## Core Principles
1. **Clean Architecture (Onion)**: Separation between Domain, Application, Infrastructure, and API.
2. **Multi-Tenancy**: Data segregation by `TenantId` across all business entities via `IMultiTenantEntity`.
3. **Dual Execution Target**: Runs on local Kestrel for rapid dev, or AWS Lambda (Serverless) for $0 idle cost in cloud.
4. **Geospatial Readiness**: Native support for Coordinates and PostGIS spatial geometries for routing optimization.

## Layer Responsibilities
- `src/RouteMind.Domain`: Pure C# entities, enums, value objects, domain rules.
- `src/RouteMind.Application`: Commands, queries, DTOs, validations, domain service interfaces.
- `src/RouteMind.Infrastructure`: Entity Framework Core (PostgreSQL/PostGIS), S3 Presigned URLs, OSRM/OR-Tools route solvers.
- `src/RouteMind.Api`: ASP.NET Core Minimal APIs, multi-tenant resolution middleware, AWS Lambda entry point.
