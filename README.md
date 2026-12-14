<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Assets — Asset custody and maintenance"></a>
</p>

<p align="center"><strong>Know who has each asset and where it is.</strong><br>
Follow a tagged asset through handovers, location changes and service. Find the latest custodian without reconciling branch spreadsheets during stocktake.</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#case"><strong>Try the scenario →</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip"><strong>Download source ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#start"><strong>Run locally →</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#modules">Features</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#records">Sample records</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#architecture">Architecture</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/docs/en/">Developer handbook</a> ·
  <a href="START-HERE.md">Offline setup</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-assets/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-assets/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-assets/actions/workflows/compose-acceptance.yml"><img alt="Compose acceptance" src="https://github.com/GhaylStack/ghayl-assets/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-assets/actions/workflows/pages/pages-build-deployment"><img alt="Pages deployment" src="https://github.com/GhaylStack/ghayl-assets/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Release checklist</a></p>

## Explore Ghayl Assets

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-assets/index.en.html#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-en-dark.png">
      <img src="site/showcase/desktop-en-light.png" width="100%" alt="Ghayl Assets · Asset custody and maintenance">
    </picture>
  </a>
</p>

<p align="center">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open `/assets` after signing in.

### Try it in your browser

**[Branch stocktake](https://ghaylstack.github.io/ghayl-assets/index.en.html#case)** · A laptop moved from Al Khuwair to Seeb. Inspect the handover, choose a scan location and compare it with the custody record before making a transfer.

[Additional exercise](https://ghaylstack.github.io/ghayl-assets/index.en.html#example). Scan A-03 at its assigned site. Compare the remaining stocktake exceptions before and after the scan. Reset to start again. The sample uses fictional data and needs no account.

### First task after local setup

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

## What you can do

| Capability | What to try |
| --- | --- |
| Register | Identify each device by its code within a unit |
| Custody | Transfer an asset between active members |
| Maintenance | Schedule preventive work and record repair notes |
| Stocktakes | Compare observations with current locations |
| History | Check who performed a service action and when |

[User guide](docs/en/product.md) · [Current limits](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

### From custody to the workshop

One open request per asset. Custody requires the UUID of an active unit member. QR input uses a keyboard reader or pasted ID. Stocktakes compare against current locations. Physical scanners and Windows startup still need acceptance.

![From custody to the workshop · Register · Custody · Service · Return · Workshop](branding/showcase/request.svg)

## Architecture

![Admin, Dashboard and optional Mobile connect to the ASP.NET Core API](branding/showcase/system.svg)

Both web applications use an ASP.NET Core 11 API with tenant isolation and permission checks. PostgreSQL stores application data, Valkey provides caching, and RustFS stores files. Aspire coordinates local development.

[Explore the architecture](docs/en/architecture.md)

## Get started · Ghayl Assets

### 1. Prepare your workspace

Download the [2026.12 source](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip) and its [checksum](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip.sha256). [Verify the ZIP](START-HERE.md) before extraction.

Extract the ZIP into a short path. Open `site/index.en.html` for the offline demo. To start the full application, use an isolated development environment. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers. The bundled guide reflects the release. The [newer scenario](https://ghaylstack.github.io/ghayl-assets/index.en.html#case) is available online.

Start Docker first. Before upgrading, back up persistent data and keys and review the [database ownership instructions](deploy/docker/README.md).

### 2. Check and run the source checkout

From the repository root in PowerShell, run the preflight, then start Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/assets` · Check the assigned port in Aspire.

### 3. Set up access

Choose an active organization unit in a non-root tenant. Grant View and Manage at both role and unit level to operators. View alone allows reading. Impersonated writes are denied.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

## Release quality

The [2026.12 source release](https://github.com/GhaylStack/ghayl-assets/releases/tag/source-2026.12) passed seven isolated checks, including database permissions and a write after restore. Site integrations, physical devices and live infrastructure were outside their scope.

[Application tests](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320134) · [Deployment and recovery](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320220)

[GitHub Actions](https://github.com/GhaylStack/ghayl-assets/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](https://ghaylstack.github.io/ghayl-assets/docs/en/quickstart/) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Online handbook](https://ghaylstack.github.io/ghayl-assets/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-assets/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm ci --ignore-scripts` then `npm run docs:build`. Open `site/index.en.html`.

[Competitor research](docs/research/competitors.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
