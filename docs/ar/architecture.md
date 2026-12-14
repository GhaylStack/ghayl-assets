# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/assets` → `clients/dashboard/src/pages/assets.tsx`
2. `GET /api/v1/assets/records?unitId={uuid}` · `POST /api/v1/assets/records?unitId={uuid}`
3. `src/Modules/Assets/Modules.Assets` → `AssetsDbContext` → PostgreSQL 18.7

تضم الصفحة 20 سجلًا على الأكثر.

## الصلاحيات والتخزين

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

اختر وحدة تنظيمية نشطة في مستأجر غير الجذر. امنح المشغّل صلاحيتي القراءة والإدارة في الدور ونطاق الوحدة. تكفي القراءة للاستعراض. تُمنع الكتابة عند انتحال حساب آخر.

تفرض PostgreSQL فرادة الرمز الموحّد داخل الوحدة والمستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-assets/tree/codex/ghayl-experience/src/Modules/Assets) · [التطوير](development.md)
