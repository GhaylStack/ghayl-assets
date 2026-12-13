# Ghayl Assets · Unreleased / غير منشور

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
