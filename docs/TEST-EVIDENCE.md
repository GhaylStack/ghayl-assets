# Ghayl Assets verification / أدلة التحقق

2026-12-13 UTC · Linux x64 · Docker Linux · .NET SDK 11.0.101 · EF CLI 11.0.0 / runtime 11.0.1 · Node 26.14.0 · npm 11.21.3.

[Tested application tree](https://github.com/GhaylStack/ghayl-assets/commit/6edbc685c81806c8d38d305acd76660dca55c9d3) on [draft PR 2](https://github.com/GhaylStack/ghayl-assets/pull/2). The QA follow-up reran Release build, 5 unit, 64 architecture, 6 product HTTP tests and both connected browser journeys at the source state in 6edbc68. The separate 90 session/file cases and dependency audit predate that follow-up. Local results below were collected during development. No GitHub pass or production approval is claimed.

نجح التحقق المحلي على لينكس. بقي تشغيل الحزمة الكاملة من نسخة نظيفة وWindows وبوابات المنسق. الفحوص المحلية لا تثبت نجاح Actions. راجع [تعليمات الاختبار](ar/testing.md) و[التراجع](ar/deployment.md).

## Preparation

```sh
git clone --no-checkout https://github.com/GhaylStack/ghaylstack.git ../starter
git -C ../starter checkout --detach 8de49efb83121816f5842628946ce6a6096fc94b
python3 scripts/bootstrap-foundation.py ../starter
python3 scripts/integrate-product.py
python3 scripts/validate-repository.py
python3 scripts/prepare-migrations.py
python3 .github/scripts/check-product.py
```

Template 1.1.0 copied 2,995 files without overwriting overlays. Idempotent rerun preserved source. Restore precedes EF metadata on fresh generation. InitialAssets came from EF, with its new CLR type normalized for CA1707/S101. Its ID and SQL are unchanged. Removed invalid source-generator entries for assemblies with no Mediator messages (MSG0007). Retained module discovery in both hosts. The first HTTP test build flagged CA2025 and the first architecture run failed on HttpContext. Awaiting the requests together through a test helper and injecting ClaimsPrincipal resolved both.

## Executed checks

```sh
dotnet build src/GhaylAssets.slnx -c Release -warnaserror
for p in Assets.Tests Architecture.Tests Integration.Tests; do
  args=()
  if [[ "$p" == Integration.Tests ]]; then args=(--filter FullyQualifiedName~ProductBoundaryTests); fi
  dotnet test "src/Tests/$p" -c Release --no-build "${args[@]}" --results-directory "$PWD/TestResults" --logger "trx;LogFileName=$p.trx"
done
python3 .github/scripts/check-product.py --results
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~Tests.Sessions.|FullyQualifiedName~Tests.Files.' --results-directory "$PWD/TestResults" --logger 'trx;LogFileName=SessionsFiles.trx'
dotnet package list --project src/GhaylAssets.slnx --vulnerable --include-transitive --no-restore
```

| Suite | Observed result |
| --- | --- |
| Release solution | 0 warnings, 0 errors |
| Assets.Tests | 5 passed, including movement 1,001 |
| Architecture.Tests | 64 passed |
| ProductBoundaryTests | 6 passed on PostgreSQL 18.7 Alpine and RustFS 1.0.7 in Testcontainers |
| Sessions and Files | 18 and 72 passed, respectively |
| .NET total | 165 passed across the recorded revisions, 0 failed, 0 skipped in the selections above |
| Vulnerable packages | 65 projects reported none against configured sources |

The HTTP tests use the ASP.NET test host. They cover anonymous, root, basic, impersonation and cross-tenant denial, sibling units, invalid members, competing issues, repair and replay, duplicate observation, and repeat scans of a due plan with duplicate event delivery and one inbox row. No full-solution test count is implied.

```sh
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
npm audit --json
for c in admin dashboard; do
  npm ci --prefix clients/$c
  npm run build --prefix clients/$c
  npm run lint --prefix clients/$c
  npm audit --prefix clients/$c --json
done
(cd clients/dashboard && npx --no-install playwright install chromium && npm run test:e2e -- --project=chromium --workers=2 tests/assets/records.spec.ts)
node clients/dashboard/tests/assets/live.mjs
```

- Both builds passed. Lint had 0 errors, 8 admin and 12 dashboard Fast Refresh warnings. npm audit reported zero known vulnerabilities in the handbook, admin and dashboard. Recheck advisories before release.
- Handbook rendered 18 articles, 22 HTML files and both search indexes. Local HTML parsing resolved all 574 relative href/src references.
- Chromium mocked suite passed 6/6. A stale Vite lock after a stopped process affected one launch. Rechecked with a running server. Mocked realtime console requests are outside those assertions.
- [Connected setup](en/testing.md) ran against Kestrel with a real API-issued session, local storage provider, isolated PostgreSQL and seeded users. English light 1280×900 and Arabic dark 390×900 each saved eight transitions through retirement, then read history. Transfer vs check-in returned one success and one 409. Move, category filter, one unobserved item, one wrong site and duplicate scan denial passed.
- Inspected both layouts. The asset section had zero unlabeled input/select elements, no document overflow and the expected direction. Arabic computed font stack starts with Tajawal. Keyboard Enter opened actions and history. No physical reader, assistive technology certification or full WCAG audit.
- نجحت ١٦٥ حالة ‎.NET محددة و٦ حالات متصفح بمحاكاة الطلبات. اختُبرت رحلتان إضافيتان بخادم حقيقي في الاتجاهين، وحُفظت ٨ حركات لكل رحلة. لم يُختبر قارئ مادي.

## Database and performance

Use only disposable configurations. Provide connection strings and development credentials through protected environment variables. Keep dumps, TRX files and authentication artifacts outside source control.

```sh
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release --no-build --no-launch-profile -- apply --seed
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release --no-build --no-launch-profile -- seed-demo
dotnet ef migrations has-pending-model-changes --context AssetsDbContext --project src/Host/GhaylAssets.Migrations.PostgreSQL --startup-project src/Host/GhaylAssets.Api --configuration Release --no-build
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release --no-build --no-launch-profile -- list-pending
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release --no-build --no-launch-profile -- apply
```

- Ran apply --seed twice, then seed-demo. Both /health/live and /health/ready reported Healthy on the standalone API. EF reported no model changes. A custom-format pg_dump and pg_restore --exit-on-error into an empty database retained both retired records and the checksum of 16 movements. list-pending reported zero pending catalog migrations. Reapplied across root, acme and globex and restarted the API on the restored copy.
- On that copy registered a test asset via HTTP and filled sequences 2–999 with synthetic SQL fixtures. Real HTTP issue and check-in yielded versions 1,000 and 1,001. History page 51 contained one event. After additional live checks the next dump/restore matched 1,039 movement rows and ordered checksums, zero version/count mismatches, and preserved issue then check-in at 1,000/1,001.
- Separate empty database with the migrated assets schema only. Ran `psql -v ON_ERROR_STOP=1 -f scripts/benchmark-assets.sql` via docker exec stdin. Restored 10,000 records and 11,000 synthetic movements with equal movement checksums. One warm indexed SQL lookup took 0.100 ms execution, 0.860 ms planning. A different small three-record unit on loopback returned p50 31.8 ms, p95 62.1 ms over 40 sequential authenticated exact-code GETs. Neither measurement establishes concurrent production capacity.
- نجحت إعادة الترحيل والاستعادة ومطابقة الحركات. قياس الاستعلام المفهرس منفصل عن قياس HTTP على وحدة صغيرة. يلزم اختبار حمل في بيئة الإصدار.

## QA regression · 6edbc68

`dotnet build src/GhaylAssets.slnx -c Release -warnaserror --no-restore` succeeded after restore with 0 warnings and 0 errors. Ran the three test selections above and `python3 .github/scripts/check-product.py --results` again. All 75 tests passed. The new disabled planner test confirms both organization grants still evaluate true while the scanner produces zero tickets/outbox messages and a delayed event creates no inbox notification. The retire and transfer cases hold a database lock and wait for each competing HTTP request via pg_stat_activity. Both stale scans returned 409 with zero observations. A connected Chromium rerun passed both languages and the extra race and stocktake assertions. No schema change.

## Independent Windows check

The [coordinator report](https://github.com/GhaylStack/ghayl-assets/blob/ba3cb82481f7c7faa3e02f157938083ff5c5448b/WINDOWS-VERIFICATION.md) records four unit passes at 292416d and CA2025 before HTTP execution. The later Linux run includes the fix. Keep PYTHONUTF8=1 for the full repository toolchain. The bootstrap, migration and validation scripts now use explicit UTF-8. Their existing-source paths passed under LC_ALL=C PYTHONUTF8=0 PYTHONCOERCECLOCALE=0 on Linux. This is not a Windows run.

## Open gates

Clean Linux clone at ae2d059, `LocalResources__Lifetime=Session LocalResources__Prefix=assets-clean bash run-local.sh`. npm installed 295 admin and 292 dashboard packages. Aspire started and Mailpit became healthy. Developer certificate trust was partial. Aspire resource logs showed Alpine repository TLS errors during Valkey and RustFS builds and a Go proxy connection failure building gosu for PostgreSQL. A direct Docker retry confirmed untrusted TLS. A temporary build using the host trust bundle and proxy failed DNS resolution. No trust checks, pinned images or gates were relaxed. Restore trusted build networking and repeat. Windows is unavailable in this Linux environment.

Base [Prepare foundation](https://github.com/GhaylStack/ghayl-assets/actions/runs/49101472941) and [Product CI](https://github.com/GhaylStack/ghayl-assets/actions/runs/49101472996) failed before verification according to the coordinator's billing review. PRs targeting build/initial-foundation do not match the current Product CI trigger. No runner was purchased or dispatched.

## Windows source review · 076849f · 2026-12-13

Python 3.13.16, Windows cp1252, UTF-8 mode off. Both source checks passed without an environment override. The handbook checker is absent on the implementation branch. Piping the read-only script from scope revision 0feeec5 verified 22 existing HTML pages and 574 local references, including both search indexes and document directions.

~~~powershell
python scripts/validate-repository.py
python .github/scripts/check-product.py
git show 0feeec5:scripts/check-handbook.py | python -
git diff --check
~~~

The new completion fields are optional in stored JSON. No historical movements were rewritten. Run RulesTests, ProductBoundaryTests and tests/assets/records.spec.ts on this revision. This entry records source checks only. No application, browser or deployment result is inferred.

نجح التحقق من المصدر وصفحات الدليل والروابط المحلية بإعدادات Windows الافتراضية. تبقى اختبارات التطبيق مستقلة عن هذا الفحص.


## Windows laptop verification · 91379bc

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Tested source **91379bc**. Launcher preflight passed.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Assets.Tests 5/5, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~ProductBoundaryTests 6/6. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 65 projects.
- Chromium, one worker, tests/assets/records.spec.ts with mocked routes, 6 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (62 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /assets without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213112101_InitialAssets to 0 reapplied 667 columns. No operational data was downgraded. A signed-in browser created a synthetic record through the dashboard API client, reloaded and confirmed it persisted.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylAssets.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.
