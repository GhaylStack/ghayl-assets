# Ghayl Assets · Asset custody and maintenance / العهدة وصيانة الأصول

## [1.0.0](https://github.com/GhaylStack/ghayl-assets/releases/tag/v1.0.0) · 2026-12-14 UTC

[Walkthrough](docs/en/product.md) · [Deployment](docs/en/deployment.md) · [Limits](docs/en/known-limitations.md)

[خطوات الاستخدام](docs/ar/product.md) · [النشر](docs/ar/deployment.md) · [القيود](docs/ar/known-limitations.md)

| Source / المصدر | Use / الاستخدام |
| --- | --- |
| [v1.0.0 ZIP](https://github.com/GhaylStack/ghayl-assets/archive/refs/tags/v1.0.0.zip) · [507f992e](https://github.com/GhaylStack/ghayl-assets/commit/507f992eaf7d2cc71615ed543e6e7b2d470a23f1) | Tagged source snapshot / شفرة الإصدار المحدد |
| [2026.12](https://github.com/GhaylStack/ghayl-assets/releases/tag/source-2026.12) | Earlier packaged source with its own SHA-256 file / حزمة سابقة مع بصمة تخصها وحدها |
| [Changes since 1.0.0](https://github.com/GhaylStack/ghayl-assets/compare/v1.0.0...main) | Review fixes on main before installation / راجع إصلاحات الفرع الرئيسي قبل التثبيت |

Use [the setup guide](START-HERE.md) in an isolated environment. Back up the database, files and configuration before an upgrade. Test a restore before switching traffic. [Test records](docs/TEST-EVIDENCE.md) apply to the revisions they identify.

اتبع [دليل البدء](START-HERE.md) في بيئة معزولة. احتفظ بنسخة من قاعدة البيانات والملفات والإعدادات قبل الترقية، واختبر الاستعادة قبل تحويل المستخدمين. تخصّ [نتائج الاختبار](docs/TEST-EVIDENCE.md) النسخ المحددة فيها.

## Historical review notes / ملاحظات المراجعة السابقة

## Review build

- Detached GhaylStack 1.1.0 and integrated the Assets module in the API, migrator and dashboard. Original notices and Tajawal OFL are retained.
- Introduced unit-scoped register and verified custody, atomic transfer, service plans, inbox reminders, retirement, stocktake rounds and QR labels.
- InitialAssets creates three tables. Existing experimental clients must send unitId and holder UUIDs and fetch activity by historyId. Review [deployment](docs/en/deployment.md) before any data conversion.
- [Evidence](docs/TEST-EVIDENCE.md) and [release gates](RELEASE-CHECKLIST.md) apply to the review branch.

## نسخة المراجعة

- وُلّد المصدر المستقل من GhaylStack 1.1.0 ودُمجت الأصول في الخادم وأداة الترحيل ولوحة المؤسسة مع حفظ النسب ورخصة تجوّل.
- أضيف عزل الوحدات والتحقق من المستلم ونقل العهدة والصيانة الدورية والتذكيرات والإخراج النهائي والجرد وملصقات QR.
- ينشئ InitialAssets ثلاثة جداول. تتطلب الطلبات معرّف الوحدة ومعرّفات حسابات المستلمين، ويُجلب السجل باستخدام historyId. راجع [النشر](docs/ar/deployment.md) قبل أي تحويل للبيانات.
- هذه نسخة مراجعة تخضع [لبوابات الإصدار](RELEASE-CHECKLIST.md).
