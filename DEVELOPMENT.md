# Ghayl Assets development

[English handbook](docs/en/development.md) · [دليل التطوير](docs/ar/development.md) · [Checks](docs/en/testing.md)

Use the prepared solution `src/GhaylAssets.slnx` and work on a feature branch. Check the source baseline in [product.json](product.json) and follow [AGENTS.md](AGENTS.md). The product module is `Assets`. The tenant page starts at `clients/dashboard/src/pages/assets.tsx`.

```sh
dotnet restore src/GhaylAssets.slnx
dotnet build src/GhaylAssets.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## Local documentation

```sh
npm install --ignore-scripts
npm run docs:build
```

Open `site/index.html`. Keep both guides and the rendered tree in sync. Confirm source links and RTL layout after any page change. Retain the foundation and font licenses.

## Review branch

Read [the endpoint guide](docs/en/product.md) and [دليل الوحدة](docs/ar/product.md). Keep locale changes in scripts/en-US.json and scripts/ar-OM.json and rerun `python3 scripts/integrate-product.py`. The module has no Mediator commands. Only the assembly discovery list needs the Assets runtime in both hosts. EF 11 emits a timestamp-prefixed CLR name. The preparation script normalizes the new class name before first application and preserves the migration ID. Never regenerate a migration already applied to a database.

Use [the verification record](docs/TEST-EVIDENCE.md) to repeat the connected browser, HTTP, recovery and performance checks. Include synthetic data only.
