# Testing

Run these checks against a single commit with Docker available for the integration fixture.

## Focused checks

```sh
dotnet build src/GhaylAssets.slnx -c Release -warnaserror
dotnet test src/Tests/Assets.Tests/Assets.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/assets/records.spec.ts
```

The final two commands run inside the dashboard directory. The Playwright suite intercepts HTTP calls. To test real persistence, run the integration suite and repeat the workflow in [the local application](quickstart.md).

## Manual acceptance

1. Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.
2. Sign in as another tenant. Confirm the first record cannot be read. Repeat the write without the required grant and check for denial.
3. Reload after server restart. Check Arabic RTL and English, light and dark themes, narrow screens and keyboard focus.

For evidence record the commit, run URL, test output and any skipped checks. This guide specifies commands and expected behavior. Verify outcomes in [GitHub Actions](https://github.com/GhaylStack/ghayl-assets/actions).

## Connected Chromium

Use a disposable Development database after apply --seed and seed-demo. Start the API on `http://127.0.0.1:5030` and Vite on `http://localhost:5174` with VITE_API_BASE_URL pointing to the API. Allow that frontend origin in the development profile. Supply Seed__DemoPassword privately and set ASSET_TEST_MEMBERS to two comma-separated active synthetic acme user UUIDs. Run `node clients/dashboard/tests/assets/live.mjs` from the repository root. It creates a fresh unit, memberships and assets. It authenticates through the API and uses real session storage. Never run it against customer data.
