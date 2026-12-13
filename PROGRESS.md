# Ghayl Assets · 2026-12-13

[Draft PR 2](https://github.com/GhaylStack/ghayl-assets/pull/2) · codex/assets-release → build/initial-foundation at 6ca7bf9. The [research branch](https://github.com/GhaylStack/ghayl-assets/pull/1) remains separate. No merge, release or deployment.

[Application checkpoint f8a2efd](https://github.com/GhaylStack/ghayl-assets/commit/f8a2efd2d13257bfc4cca593a4b684713f64b65a) includes the generated application, InitialAssets, scoped custody, maintenance, reminders, journal, stocktake, bilingual UI and connected tests. [Evidence and commands](docs/TEST-EVIDENCE.md) cover 162 selected .NET passes, 6 mocked browser passes and two connected browser journeys. Read [limitations](KNOWN-LIMITATIONS.md) before acceptance. The model requested in product.json is gpt-6.3-astra with medium reasoning. The active session setting could not be independently confirmed.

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

Compare the exact SHA with the PR. Inspect each Aspire resource and check both health endpoints. Repeat from a clean Windows checkout with Docker Desktop Linux containers and `.\\run-local.cmd`. For a fresh foundation, scripts/prepare-migrations.py now restores the solution before EF metadata. For the prepared checkout keep InitialAssets and restore normally. Send Windows results and exact-commit CI evidence to the coordinator. The validation marker does not trigger a run on this branch.

## نقطة الاستئناف

استخدم الفرع أعلاه من مجلد نظيف وشبكة تسمح لبناء Docker بالتحقق من شهادات Alpine والوصول إلى Go. تعطل بناء صور Valkey وRustFS وPostgreSQL محليًا. نجحت الاختبارات على خادم مستقل وقواعد فعلية. يلزم تشغيل Windows مستقل والتحقق من CI بعد معالجة عائق الفوترة لدى المنسق. لم يُؤكد إعداد النموذج الفعلي. لا تدمج أو تنشر من هذا المسار.
