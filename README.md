# Ghayl Assets

[العربية](README.ar.md) · [GitHub](https://github.com/GhaylStack/ghayl-assets) · [Actions](https://github.com/GhaylStack/ghayl-assets/actions)

A custodian can check who holds a device, arrange service and see when it returns to circulation.

**Private development build** · Asset custody and maintenance · `/assets`

## Run locally

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/assets` · Check the assigned port in Aspire.

Choose an active organization unit in a non-root tenant. Grant View and Manage at both role and unit level to operators. View alone allows reading. Impersonated writes are denied.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

## First check

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

One open request per asset. Custody requires the UUID of an active unit member. QR input uses a keyboard reader or pasted ID. Stocktakes compare against current locations. Physical scanners and Windows startup still need acceptance.

## Handbook

[Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [User guide](docs/en/product.md) · [Architecture](docs/en/architecture.md) · [Development](docs/en/development.md) · [Testing](docs/en/testing.md) · [Deployment](docs/en/deployment.md) · [Known limitations](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
