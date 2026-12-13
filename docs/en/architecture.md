# Architecture

The tenant dashboard calls versioned ASP.NET Core endpoints in one modular application.

## Request path

1. `/assets` → `clients/dashboard/src/pages/assets.tsx`
2. `GET /api/v1/assets/records` · `POST /api/v1/assets/records`
3. `src/Modules/Assets/Modules.Assets` → `AssetsDbContext` → PostgreSQL 18.7

List pages contain up to 20 records.

## Permissions and storage

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records. Use a non-root tenant without impersonation.

PostgreSQL enforces uniqueness of the normalized code within a tenant. New records use version 0. After HTTP 409 fetch the latest version and review the intended operation before retrying.

The API and DbMigrator share module registration. Apply migrations through DbMigrator. Use Contracts for cross-module references.

[GitHub](https://github.com/GhaylStack/ghayl-assets/tree/main/src/Modules/Assets) · [Development](development.md)
