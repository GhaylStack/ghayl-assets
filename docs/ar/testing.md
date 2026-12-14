# الاختبارات

نفّذ الفحوص على نسخة مصدر واحدة مع تشغيل Docker لاختبارات التكامل.

## الفحوص المحددة

```sh
dotnet build src/GhaylAssets.slnx -c Release -warnaserror
dotnet test src/Tests/Assets.Tests/Assets.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/assets/records.spec.ts
```

يُنفذ الأمران الأخيران داخل مجلد لوحة المؤسسة. تحاكي اختبارات Playwright استجابات الخادم. للتحقق من الحفظ الفعلي شغّل اختبارات التكامل وكرّر الخطوات في [التطبيق المحلي](quickstart.md).

## القبول اليدوي

1. سلّم الجهاز LT-007 وجدول إصلاحه وتحقّق من منع استلامه في الورشة حتى يعيده حامله.
2. سجّل الدخول بمستأجر آخر وتأكد من تعذر قراءة السجل الأول. كرّر الكتابة دون الصلاحية اللازمة وتحقق من الرفض.
3. أعد التحميل بعد إعادة تشغيل الخادم. اختبر اتجاه العربية والإنجليزية والمظهرين وعرض الهاتف ومؤشر التركيز بلوحة المفاتيح.

وثّق معرّف النسخة ورابط التشغيل والنتائج والفحوص المتجاوزة. يعرض الدليل أوامر الاختبار والسلوك المتوقع. تحقّق من النتائج في [GitHub Actions](https://github.com/GhaylStack/ghayl-assets/actions).

## متصفح متصل بالخادم

استخدم قاعدة تطوير مؤقتة بعد apply --seed ثم seed-demo. شغّل الخادم على `http://127.0.0.1:5030` والواجهة على `http://localhost:5174` مع توجيه VITE_API_BASE_URL إلى الخادم والسماح بأصل الواجهة في إعدادات التطوير. مرّر Seed__DemoPassword بسرية وضع معرّفَي مستخدمين تجريبيين نشطين في acme مفصولين بفاصلة في ASSET_TEST_MEMBERS. شغّل `node clients/dashboard/tests/assets/live.mjs` من جذر المستودع. ينشئ الاختبار وحدة وعضويات وأصولًا ويسجّل الدخول عبر الخادم. لا تستخدم بيانات العملاء.
