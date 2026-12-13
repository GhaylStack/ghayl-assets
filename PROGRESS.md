# Ghayl Assets · 2026-12-13

[Draft PR 2](https://github.com/GhaylStack/ghayl-assets/pull/2) · codex/assets-release → build/initial-foundation at 6ca7bf9. The [research branch](https://github.com/GhaylStack/ghayl-assets/pull/1) remains separate. No merge, release or deployment.

[Application checkpoint 6edbc68](https://github.com/GhaylStack/ghayl-assets/commit/6edbc685c81806c8d38d305acd76660dca55c9d3) includes the generated application, InitialAssets, scoped custody, maintenance, reminders, journal, stocktake, bilingual UI and connected tests. [Evidence and commands](docs/TEST-EVIDENCE.md) cover 165 selected .NET passes across two revisions, 6 mocked browser passes and two connected browser journeys. Read [limitations](KNOWN-LIMITATIONS.md) before acceptance. The model requested in product.json is gpt-6.3-astra with medium reasoning. The active session setting could not be independently confirmed.

[Independent Windows evidence](https://github.com/GhaylStack/ghayl-assets/blob/ba3cb82481f7c7faa3e02f157938083ff5c5448b/WINDOWS-VERIFICATION.md) covers earlier checkpoints. 292416d passed four unit tests and failed HTTP compilation with CA2025. The fix and additional tests landed in ae2d059. Windows still needs an exact-head rerun with PYTHONUTF8=1.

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
