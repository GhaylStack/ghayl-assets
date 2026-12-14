# Ghayl Assets · 2026-12-13

## Windows follow-up · 076849f

Resumed after [cycle two](docs/QA-CYCLE-2.md) at 3770cc0. New completion records keep the due date, service type and intake technician even when someone else closes the ticket. The bilingual history view labels the technician and both sides of a transfer. Older journal rows remain unchanged. Windows source and handbook checks passed with the default Python locale. Verify the expanded unit, HTTP and browser assertions before acceptance.

يحفظ سجل الإتمام الجديد الموعد ونوع الصيانة والفني عند الاستلام حتى لو أغلق الطلب موظف آخر. لم تتغير الحركات القديمة. تبقى اختبارات التطبيق مطلوبة على النسخة الجديدة.

[Draft PR 2](https://github.com/GhaylStack/ghayl-assets/pull/2) · codex/assets-release → build/initial-foundation at 6ca7bf9. The [research branch](https://github.com/GhaylStack/ghayl-assets/pull/1) remains separate. No merge, release or deployment.

[Application checkpoint 6edbc68](https://github.com/GhaylStack/ghayl-assets/commit/6edbc685c81806c8d38d305acd76660dca55c9d3) includes the generated application, InitialAssets, scoped custody, maintenance, reminders, journal, stocktake, bilingual UI and connected tests. [Evidence and commands](docs/TEST-EVIDENCE.md) cover 165 selected .NET passes across two revisions, 6 mocked browser passes and two connected browser journeys. Read [limitations](KNOWN-LIMITATIONS.md) before acceptance. The model requested in product.json is gpt-6.3-astra with medium reasoning. The active session setting could not be independently confirmed.

[Independent Windows evidence](https://github.com/GhaylStack/ghayl-assets/blob/0feeec5/WINDOWS-VERIFICATION.md) covers earlier checkpoints including a later run with five unit and six HTTP passes. Repeat on the candidate revision.

## QA follow-up · 6edbc68

A disabled account can retain its membership and both permissions. ServicePlanScanner checks the current profile before creating a ticket and ServiceDueHandler checks it again before delivery. Scans now lock and read the tenant/unit/code row inside the write transaction. Regression tests queued retirement or transfer ahead of a stale scan, waited for both row-lock waiters and verified 409 and zero observations. Release build passed with no warnings or errors. 5 unit, 64 architecture and 6 ProductBoundaryTests passed with zero skips. Both connected browser journeys and stocktake/transfer checks passed again. Earlier 72 Files and 18 Sessions tests remain separately attributed in the evidence.

نجح إصلاح التحقق من الحساب المعطّل حتى مع بقاء الصلاحيات. أثبت اختبارا التزامن أن مسحًا بإصدار قديم بعد النقل أو التقاعد يعيد 409 ولا يكتب مشاهدة. نجحت اختبارات المنتج الستة على PostgreSQL.

## Resume

Use a new empty directory on a Linux machine with trusted Docker build access to Alpine and Go module repositories.

```sh
git clone -b codex/assets-release https://github.com/GhaylStack/ghayl-assets.git
cd ghayl-assets
git rev-parse HEAD
python3 scripts/validate-repository.py
python3 .github/scripts/check-product.py
LocalResources__Lifetime=Session bash run-local.sh
```

Compare the exact SHA with the PR. Inspect each Aspire resource and check both health endpoints. Repeat from a clean Windows checkout with Docker Desktop Linux containers and `.\run-local.cmd`. For a fresh foundation, scripts/prepare-migrations.py now restores the solution before EF metadata. For the prepared checkout keep InitialAssets and restore normally. Send Windows results and exact-commit CI evidence to the coordinator. The validation marker does not trigger a run on this branch.

## نقطة الاستئناف

استخدم الفرع أعلاه من مجلد نظيف وشبكة تسمح لبناء Docker بالتحقق من شهادات Alpine والوصول إلى Go. تعطل بناء صور Valkey وRustFS وPostgreSQL محليًا. نجحت الاختبارات على خادم مستقل وقواعد فعلية. يلزم تشغيل Windows مستقل والتحقق من CI بعد معالجة عائق الفوترة لدى المنسق. لم يُؤكد إعداد النموذج الفعلي. لا تدمج أو تنشر من هذا المسار.


## Windows checkpoint · 91379bc

Release build, 5/5 unit, 64/64 architecture, 6/6 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 6 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Candidate 3a12752 · Windows acceptance

[Acceptance](docs/ACCEPTANCE.md) and [results](docs/TEST-EVIDENCE.md#candidate-checks--3a12752) record 8 proved product checks and 1 external device dependency. All 5 unit, 64 architecture and 33 selected integration cases passed. Two distinct accounts completed both connected journeys. A fresh database container retained 1067 movements, 27 records and 1 observation. The return at 1001 and post-restore issue and return at 1002 and 1003 passed. The 40 small-unit lookup samples had p95 662.3 ms during concurrent local work. Retest capacity under controlled target conditions.

Next, print the UUID label, scan it with a physical keyboard reader in the correct unit and confirm duplicate, wrong-site and unauthorized behavior. Keep off-host paired recovery, clean installations, assistive technology, CI and deployment approval open. The coordinator updated the CI triggers. Billing remains a separate hosted runner dependency. No deployment or merge.

ثبتت ثمانية شروط محليًا. بقي اختبار قارئ فعلي بعد اجتياز فحص الملصق والإدخال بلوحة المفاتيح. يلزم تكرار قياس السعة في بيئة مستقلة.

## Paired recovery at ab67080

On ab67080, an independent ZXing-C++ 3.2.2 software decoder read 32 deterministic UUID labels using the exact dashboard QR expression at width 320. Repeated with half-size and 90-degree rotation. All 96 payloads matched the UUID alone. This supplements the downloaded browser PNG pixel test above. Physical print and scan remain open.

74 tables and 1 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Primary button accessibility · 4561b10

Rebuilt both clients after the contrast correction. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)

## Service accounting extension · 4fc87fb

Read [charge and telemetry evidence](docs/TEST-EVIDENCE.md#maintenance-charges-and-time-reporting--2026-12-14) and [operator guidance](docs/en/product.md). The feature adds an immutable charge movement and a streamed report without a database migration. Eight initial unit and ten mocked browser cases passed. Confirm final host builds and the new MaintenanceLinesAreUnitScopedDeduplicatedAndRedactedForViewers HTTP case before operational use. External supplier reconciliation and real runtime instrumentation are separate.

### Local extension verification · 2026-12-14

Source [4fc87fb294](https://github.com/GhaylStack/ghayl-assets/commit/4fc87fb2941d462934f25eff50ba96b4a0860b41). Architecture.Tests 64/64, Assets.Tests 8/8, Integration.Tests 8/8. Windows Release, isolated PostgreSQL and RustFS, no skipped cases. [Case names, finish times and SHA-256 of the local TRX logs](docs/extension-tests.json). Local evidence does not certify CI, an off-host recovery or a clean machine.
