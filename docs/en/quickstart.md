# Quick start

Run the local stack and open the organization dashboard with a test tenant.

## Prerequisites

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux) · Git

```sh
git clone https://github.com/GhaylStack/ghayl-assets.git
cd ghayl-assets
dotnet --version
node --version
docker info
```

Check for the generated solution `src/GhaylAssets.slnx` and the migration `InitialAssets`. If absent, use the prepared source revision from the Prepare foundation workflow before starting.

## Start one launcher

- Windows PowerShell · `.\run-local.cmd`
- Linux / macOS · `bash run-local.sh`

Open the Aspire dashboard URL printed in the terminal. Wait for DbMigrator to complete, then open the Dashboard and API links shown in Resources. Assigned ports take precedence over these defaults.

| Resource | Local example |
| --- | --- |
| Dashboard | `http://localhost:5174/assets` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/assets/records` |
| API (HTTP) | `http://localhost:5030/api/v1/assets/records` |

## Check access

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records. Use a non-root tenant without impersonation.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

Open the authenticated dashboard. A direct API browser visit can return 401 without an access token. For 403, review grants in the active tenant. If the schema is missing, check DbMigrator logs. Stop the launcher with Ctrl+C.

[User guide](product.md)
