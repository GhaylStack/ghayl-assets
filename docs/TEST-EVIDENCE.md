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

## Candidate checks · 3a12752

2026-12-13 on the existing Windows laptop. [Source](https://github.com/GhaylStack/ghayl-assets/commit/3a1275209039b86286a67b0d5e898355efb0ce7a) includes the shared permission and theme fixes. The first build at eb1ff75 rejected two CA2025 findings in the new grant-revocation test. Awaiting the grant and keeping queued HTTP calls within their clients’ lifetimes resolved both without suppressions. Source validation and the test selection check passed at both revisions. No migration or schema change.

~~~powershell
$env:DOTNET_PROCESSOR_COUNT = "2"
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet build src/GhaylAssets.slnx -c Release -warnaserror -m:2 --no-restore
dotnet test src/Tests/Assets.Tests/Assets.Tests.csproj -c Release --no-build
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release --no-build
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~ProductBoundaryTests|FullyQualifiedName~TenantThemeCacheTests|FullyQualifiedName~TenantThemeTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests'
~~~

Release build passed with zero warnings and zero errors. The three local TRX reports recorded 5/5 unit, 64/64 architecture and 33/33 integration cases, zero skipped. HTTP breakdown from the last TRX report follows.

| Suite | Passed | Checks |
| --- | ---: | --- |
| [ProductBoundaryTests](../src/Tests/Integration.Tests/Tests/Assets/ProductBoundaryTests.cs) | 7 | Tenant and sibling-unit tag reuse, normalized duplicates, foreign history denial, impersonation, disabled member, competing issues and replayed operation ID, held retirement, invalid transfers, intake, notes, completion replay, observation conflicts and job retry |
| PermissionCacheInvalidationTests | 5 | Permission changes |
| TenantHeaderOverrideTests | 8 | Tenant selection |
| TenantThemeCacheTests | 1 | Cache isolation |
| TenantThemeTests | 12 | Tenant branding |

For the queued stocktake cases the fixture observed two PostgreSQL waiters before releasing the blocking transaction. Transfer and retirement first yielded 409 for a stale scan. Revoking View ahead of a waiting scan yielded 403 for the scan, history and label lookup. All three left zero observations for their round. A separate test checked that replaying the scanner and delivering the event twice produced one preventive ticket and one notification, leaving a due plan’s open corrective repair untouched. Invalid move and category filters containing a null character were rejected.

The unchanged dashboard at eb1ff75 passed all 6 mocked Chromium cases with one worker using tests/assets/records.spec.ts on an isolated Vite port. The test server was stopped after the sixth result when automatic teardown stalled. The runner reported 6 passed. Mocked realtime negotiation warnings do not demonstrate realtime connectivity.

نجح البناء واختبار الوحدة والمعمارية و٣٣ حالة تكامل، منها سبع للأصول. لم تُسجّل أي مشاهدة عند سبق التقاعد أو نقل العهدة أو سحب صلاحية القراءة لعملية الجرد المنتظرة.

## Connected acceptance and recovery

[3a12752](https://github.com/GhaylStack/ghayl-assets/commit/3a1275209039b86286a67b0d5e898355efb0ce7a) · Windows laptop · 13 December 2026. A private local wrapper started fresh PostgreSQL 18.7 Alpine, Valkey, RustFS and Mailpit containers with synthetic data, applied DbMigrator apply --seed and seed-demo, and ran the Release API at https://localhost:16716 with Vite on localhost:16717. Readiness returned 200. The wrapper used local certificate trust and issued sessions via the API. Test services were stopped after verification.

**Browser and HTTP.** Use [the connected fixture](ACCEPTANCE.md#connected-fixture) and run `node --use-system-ca clients/dashboard/tests/assets/live.mjs`. The test used the seeded Acme admin and a separate seeded member with a fresh role granting Assets View and Manage plus unit grants. The two holder IDs were these same synthetic users. No route mocks.

- Chromium completed eight movements each in English LTR light 1280×900 and Arabic RTL dark 390×900, using keyboard actions and a mixed-script device name. No horizontal overflow. The first account registered, issued, transferred, scheduled corrective service due 2026-06-09, recorded the return and admitted the device. A fresh browser context with the second account finished service and retired it. Both histories showed the first account as technician, the second as closer, the original date, type, notes and retirement reason. Direct issue and scheduling attempts after retirement returned 422.
- Downloaded PNG filenames matched the asset UUID. The center pixels of every QR module matched a locally generated matrix for that UUID alone. Anonymous lookup returned 401. Keyboard input of the label and Enter returned only the corresponding record. This checks the generated bitmap and input path. A physical reader and independent optical decoding remain untested.
- Site and category filtering matched after moving and reclassifying. Transfer against check-in at one version returned one success and one conflict. One unobserved record and one wrong-site observation appeared separately. Duplicate scan returned 409. Across two due-list pages, 20 records due yesterday appeared before one due today and the future record stayed outside. The fixed Muscat midnight boundary is covered by RulesTests.ScopeAndDate.

**Data recovery.** Register a dedicated HISTORY asset at Site A by HTTP. In the disposable database only, use generate_series(2,999) to copy its registration movement with fresh movement and operation IDs, alternating move locations Site B and Site A. Synchronize Records.Version and the single latest movement in its payload to sequence 999 in the same transaction. The 998 intermediate rows are synthetic. Live issue and check-in produced 1000 and 1001. Verify the newest pair, their matching holder, cleared custody and a single registration on page 51.

Stop the source API, take a custom-format pg_dump, pipe to pg_restore --exit-on-error on an empty second PostgreSQL container, then point DbMigrator and the API at that copy. Compare counts and MD5 of concatenated row_to_json text ordered by row ID before restore, after restore and after migration reapplication and authenticated restart reads. All three snapshots agreed.

| Table | Rows | Fixture comparison digest |
| --- | ---: | --- |
| Movements | 1067 | f04d3486821edc7e392b1f238f2c8696 |
| Records | 27 | 4b447839602aeed09fc60065f1b33f51 |
| Observations | 1 | 0ff613b37f4520b4180b20bc186a5503 |

Zero assets had a movement count or maximum sequence different from their version or a minimum sequence other than 1. Coupled with the unique sequence index this checks continuity. Authenticated reads reconfirmed both service histories, issue 1000, return 1001 and page 51. New writes on the restored system produced issue 1002, duplicate rejection 409 and check-in 1003 with no remaining holder.

On the restored unit, 40 sequential authenticated loopback exact-code GETs including JSON parsing measured p50 303.4 ms and p95 662.3 ms (nearest ranks). Other laptop work was running concurrently. Treat this as a small local measurement. It does not establish production latency, concurrent capacity, a clean-host installation, or off-host database and object recovery.

نجحت رحلتا الصيانة بحسابين في اللغتين. طابقت الاستعادة على المضيف نفسه ١٠٦٧ حركة و٢٧ أصلًا ومشاهدة واحدة. نجح التسليم والإرجاع بعد الاستعادة. لا يزال القارئ المادي والاسترداد خارج المضيف بحاجة إلى تحقق مستقل.

## Populated recovery rehearsal Â· ab67080

On ab67080, an independent ZXing-C++ 3.2.2 software decoder read 32 deterministic UUID labels using the exact dashboard QR expression at width 320. Repeated with half-size and 90-degree rotation. All 96 payloads matched the UUID alone. This supplements the downloaded browser PNG pixel test above. Physical print and scan remain open.

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration from 20261213112101_InitialAssets to 0 changed or removed assets.Movements, assets.Observations, assets.Records.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 74 application and infrastructure tables, 961 rows including 214 audit entries. Manifest SHA-256 was 681f3a556474a36b016c7bcf193467c1f744473bd8eea2bbf6418631b1097a33. All 1 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Button contrast and focus at 4561b10

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Exported QR files · 2026-12-14

Source 011ff5da61be8fd42b20397584ffb72fe483ceac. [Instructions and physical reader gate](QR-ACCEPTANCE.md). Windows, Node 26.13.1, Chromium, one Playwright worker, existing locked dependencies. A Vite development process lock blocked the first server start. Built fresh production assets to an isolated directory with `node node_modules/vite/bin/vite.js build --outDir test-results/asset-labels/web`. Preview teardown stalled after eight successful cases. Stopped that test session and repeated using Vite preview with explicit close on port 19242. The repeat exited 0 with 8/8 passed in 11.1 seconds. Dashboard test typechecking and ESLint of labels.spec.ts exited 0.

Arabic dark at 360 px and English light at 1280 px each downloaded two PNGs through real dashboard links using synthetic mocked HTTP data. The separate ZXing-C++ decoder read raw UUID bytes in 12/12 cases covering the four downloads at original size, half size and a quarter turn. Passing the other expected value in a negative control returned a nonzero exit. Keyboard entry of the decoded values verified focus return, distinct match and wrong-site indications, and no duplicate observation form. Rerunning the two new cases without a decoder passed 2/2. No runtime dependency was added. This focused client test does not exercise the API, paper or a physical scanner.

نجح فك محتوى أربعة ملفات نزّلها المتصفح في ١٢ اختبارًا، ورُفض المعرّف الخاطئ. يبقى اختبار الورق والقارئ الفعلي مفتوحًا.

## Maintenance charges and time reporting · 2026-12-14

Application source 4fc87fb2941d462934f25eff50ba96b4a0860b41. The [English guide](en/product.md#record-parts-and-labor) and [الدليل العربي](ar/product.md) document the new command and report query. [ServiceReport](../src/Modules/Assets/Modules.Assets/Features/v1/ServiceReport.cs) streams a version-bounded journal in sequence order. Charge details stay in the append-only movement payload. The latest record omits price data, and a reader without unit Manage gets time metrics without charge details or monetary totals. No schema change.

The test fixture treats INV-1 as two OMR 12.345 parts and INV-2 as 1.50 labor hours at USD 8.01. It reconciles OMR 24.690 and USD 12.02 independently. Four hours held over ten registered hours with two workshop hours yield 40% custody utilization. Coverage includes an open interval, a transfer, retirement, missing events, an invalid timestamp order and invalid amounts or units. These are synthetic source lines. Production invoice reconciliation, supplier approval and equipment runtime telemetry require external source data. An invoice line does not post to a general ledger or adjust inventory.

On Windows with two .NET processors the focused unit suite initially passed 8/8. The final source also handles malformed JSON when reconstructing intervals. Dashboard TypeScript and Vite production build passed. Targeted ESLint passed for the API client and page. A fresh production preview on port 19360 ran Playwright Chromium with one worker. The combined [records](../clients/dashboard/tests/assets/records.spec.ts) and [keyboard stocktake](../clients/dashboard/tests/assets/labels.spec.ts) suites passed 10/10 with mocked responses, including the exact charge body, report rendering, journal reference and document width at Arabic dark 360 px and English light 1280 px. The optional optical decoder was disabled for this run.

تستخدم التقارير سجل الحركات الفعلي. جمع الاختبار مبالغ الريال والدولار كلًا على حدة واحتسب نسبة الحيازة حتى التقاعد. بيانات الفواتير في الاختبار اصطناعية. يلزم مطابقة الفواتير الحقيقية مع الجهة الموردة للبيانات قبل الاستخدام التشغيلي.

### Local extension verification · 2026-12-14

Source [4fc87fb294](https://github.com/GhaylStack/ghayl-assets/commit/4fc87fb2941d462934f25eff50ba96b4a0860b41). Architecture.Tests 64/64, Assets.Tests 8/8, Integration.Tests 8/8. Windows Release, isolated PostgreSQL and RustFS, no skipped cases. [Case names, finish times and SHA-256 of the local TRX logs](extension-tests.json). Local evidence does not certify CI, an off-host recovery or a clean machine.
