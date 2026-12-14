# Start Ghayl Assets

## Try the sample

[Open the interactive tour](https://ghaylstack.github.io/ghayl-assets/index.en.html#tour) without an account or install. For offline use, [download the source ZIP](https://github.com/GhaylStack/ghayl-assets/archive/refs/heads/codex/ghayl-experience.zip), extract it to a short path and open `site/index.en.html`. The demo runs in your browser with sample data.

## Start the application

This is a development source snapshot. To run the API, Admin and Dashboard, use an isolated environment with synthetic data. First startup downloads packages, creates persistent volumes and runs database migrations. Back up existing data and keys before upgrades.

## Prerequisites

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux)

For Git, run the first two commands to clone the preview. For ZIP, open the extracted folder and start with `dotnet --version`.

```sh
git clone -b codex/assets-release https://github.com/GhaylStack/ghayl-assets.git
cd ghayl-assets
dotnet --version
node --version
docker info
```

Check for the generated solution `src/GhaylAssets.slnx` and the migration `InitialAssets`. If either is missing, verify the selected release branch and the archive digest before continuing.

## Start one launcher

- Windows · `.\run-local.cmd -CheckOnly` → `.\run-local.cmd`
- Linux / macOS · `bash run-local.sh`

Open the Aspire dashboard URL printed in the terminal. Wait for DbMigrator to complete, then open the Dashboard and API links shown in Resources. Assigned ports take precedence over these defaults.

| Resource | Local example |
| --- | --- |
| Dashboard | `http://localhost:5174/assets` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/assets/records?unitId={uuid}` |
| API (HTTP) | `http://localhost:5030/api/v1/assets/records?unitId={uuid}` |

## Check access

Choose an active organization unit in a non-root tenant. Grant View and Manage at both role and unit level to operators. View alone allows reading. Impersonated writes are denied.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

Open the authenticated dashboard. A direct API browser visit can return 401 without an access token. For 403, review grants in the active tenant. If the schema is missing, check DbMigrator logs. Stop the launcher with Ctrl+C.

[User guide](product.md)

## Try service report

Open the service report on an asset. Reconcile parts, labor and workshop time with the original technician’s service history. This example uses a single unit price in OMR. The service report separates currency totals. Custody duration does not measure operating hours.

Open the tour on the product home page to compare views and try the local exercise without sending data. Saving in the application requires a signed-in account with the appropriate access.

For a Linux source launch, check `docker info` and `docker buildx version`. Service images require BuildKit. For the optional Compose path only, if Compose 2.40.3 asks for `FSH_API_URL` despite a configured `GHAYL_API_URL`, duplicate the four `GHAYL_` URL values under the matching `FSH_` names for `API_URL`, `ADMIN_URL`, `DASHBOARD_URL` and `S3_PUBLIC_URL` in the local environment file. Keep passwords and keys outside source control.
