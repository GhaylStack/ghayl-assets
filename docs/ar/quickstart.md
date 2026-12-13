# التشغيل السريع

شغّل الخدمات محليًا وافتح لوحة المؤسسة باستخدام مستأجر تجريبي.

## المتطلبات

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux) · Git

```sh
git clone -b codex/assets-release https://github.com/GhaylStack/ghayl-assets.git
cd ghayl-assets
dotnet --version
node --version
docker info
```

تحقّق من وجود ملف الحل `src/GhaylAssets.slnx` والترحيل `InitialAssets`. إذا غاب أحدهما فاستخدم نسخة المصدر المكتملة بعد نجاح سير العمل Prepare foundation قبل التشغيل.

## اختر طريقة تشغيل واحدة

- Windows PowerShell · `.\run-local.cmd`
- Linux / macOS · `bash run-local.sh`

افتح رابط لوحة Aspire الظاهر في الطرفية وانتظر اكتمال DbMigrator ثم افتح رابطَي لوحة المؤسسة وواجهة البرمجة من قائمة الموارد. اعتمد المنافذ الفعلية هناك قبل القيم الافتراضية التالية.

| المورد | مثال محلي |
| --- | --- |
| Dashboard | `http://localhost:5174/assets` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/assets/records?unitId={uuid}` |
| API (HTTP) | `http://localhost:5030/api/v1/assets/records?unitId={uuid}` |

## التحقق من الوصول

اختر وحدة تنظيمية نشطة في مستأجر غير الجذر. امنح المشغّل صلاحيتي القراءة والإدارة في الدور ونطاق الوحدة. تكفي القراءة للاستعراض. تُمنع الكتابة عند انتحال حساب آخر.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

افتح لوحة المؤسسة بعد تسجيل الدخول. قد يعيد رابط الواجهة المباشر 401 عند غياب الرمز. عند ظهور 403 راجع صلاحيات المستأجر الحالي. عند غياب الجداول راجع سجل DbMigrator. أوقف المشغّل بمفاتيح Ctrl+C.

[دليل الاستخدام](product.md)
