# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/assets` → `clients/dashboard/src/pages/assets.tsx`
2. `GET /api/v1/assets/records` · `POST /api/v1/assets/records`
3. `src/Modules/Assets/Modules.Assets` → `AssetsDbContext` → PostgreSQL 18.7

تضم الصفحة 20 سجلًا على الأكثر.

## الصلاحيات والتخزين

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

تشترك المؤسسة المستأجرة في مساحة عمل واحدة. امنح الصلاحيات لمن يحق له الاطلاع على كامل سجلاتها فقط. استخدم مستأجرًا غير الجذر دون انتحال حساب آخر.

تفرض PostgreSQL فرادة الرمز الموحّد داخل المستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-assets/tree/main/src/Modules/Assets) · [التطوير](development.md)
