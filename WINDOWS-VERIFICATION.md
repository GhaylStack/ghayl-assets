# Ghayl Assets · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Assets.Tests/Assets.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~ProductBoundaryTests' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [cbf0def70eb2](https://github.com/GhaylStack/ghayl-assets/commit/cbf0def70eb2b8642a97873178f3c20ac68ed82b)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylAssets source, migration and test selection.

**unit** · 5/5 passed. Exit code 0.

- Passed · `Assets.Tests.RulesTests.ScopeAndDate`
- Passed · `Assets.Tests.RulesTests.TransferAndInventoryAreAuditedAndRetirementIsFinal`
- Passed · `Assets.Tests.RulesTests.ReturnAfterMovementOneThousandRemainsPossible`
- Passed · `Assets.Tests.RulesTests.PreventiveRecurrenceUsesLocalCompletionDate`
- Passed · `Assets.Tests.RulesTests.CustodySurvivesFaultAndServiceRequiresReturn`

**http** · 6/6 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.WaitingScanRechecksVersionAfterConcurrentChange(action: "retire")`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.ServicePlanAndInboxAreIdempotentAndImpersonationCannotWrite`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.WaitingScanRechecksVersionAfterConcurrentChange(action: "transfer")`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.AnonymousCannotReadOrWrite`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.TenantAndRoleBoundariesPersistAcrossRequests`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.DisabledPlannerWithLiveGrantsCannotScheduleOrReceiveReminders`

## [ae2d059da941](https://github.com/GhaylStack/ghayl-assets/commit/ae2d059da941a13f170f422436c0a51c417ebc60)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylAssets source, migration and test selection.

**unit** · 5/5 passed. Exit code 0.

- Passed · `Assets.Tests.RulesTests.CustodySurvivesFaultAndServiceRequiresReturn`
- Passed · `Assets.Tests.RulesTests.ReturnAfterMovementOneThousandRemainsPossible`
- Passed · `Assets.Tests.RulesTests.ScopeAndDate`
- Passed · `Assets.Tests.RulesTests.TransferAndInventoryAreAuditedAndRetirementIsFinal`
- Passed · `Assets.Tests.RulesTests.PreventiveRecurrenceUsesLocalCompletionDate`

**http** · 3/3 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.ServicePlanAndInboxAreIdempotentAndImpersonationCannotWrite`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.TenantAndRoleBoundariesPersistAcrossRequests`
- Passed · `Integration.Tests.Tests.Assets.ProductBoundaryTests.AnonymousCannotReadOrWrite`

## [292416d7805f](https://github.com/GhaylStack/ghayl-assets/commit/292416d7805f0c1157ff4d7a13bfb91ec6a38493)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylAssets source, migration and test selection.

**unit** · 4/4 passed. Exit code 0.

- Passed · `Assets.Tests.RulesTests.PreventiveRecurrenceUsesLocalCompletionDate`
- Passed · `Assets.Tests.RulesTests.ScopeAndDate`
- Passed · `Assets.Tests.RulesTests.CustodySurvivesFaultAndServiceRequiresReturn`
- Passed · `Assets.Tests.RulesTests.TransferAndInventoryAreAuditedAndRetirementIsFinal`

http · failed before a TRX report was produced. CA2025

## [65e42e51fef9](https://github.com/GhaylStack/ghayl-assets/commit/65e42e51fef965202a55f09a9c9e2de3c3b2e83b)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing InitialAssets.

**unit** · 4/4 passed. Exit code 0.

- Passed · `Assets.Tests.RulesTests.ScopeAndDate`
- Passed · `Assets.Tests.RulesTests.TransferAndInventoryAreAuditedAndRetirementIsFinal`
- Passed · `Assets.Tests.RulesTests.CustodySurvivesFaultAndServiceRequiresReturn`
- Passed · `Assets.Tests.RulesTests.PreventiveRecurrenceUsesLocalCompletionDate`

http · no completed run recorded.

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).

## Handbook and launcher preflight

[Implementation 75bd13fbbcc5](https://github.com/GhaylStack/ghayl-assets/commit/75bd13fbbcc592abc731d0fb84640e57e9cd328e) with the docs/.gitattributes LF rule from this review. Windows, Node 26.14.0, npm 11.21.3. The archive SHA-256 matched the Node distribution manifest.

CheckOnly detected the SDK, Node and Docker Linux engine. It warned about PATH length. It starts no services.

Generated 22 HTML pages. Checked 574 local references, Arabic RTL and English LTR markup, and coverage of both search indexes. No changed or untracked site files after regeneration. External links and browser interactions need separate checks.

Use a fresh checkout containing both branches so the line-ending rule applies.

```powershell
.\run-local.cmd -CheckOnly
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
python -X utf8 scripts/check-handbook.py
git diff --exit-code -- site
git ls-files --others --exclude-standard -- site
```
