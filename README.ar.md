<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-assets/"><img src="branding/showcase/cover-ar.svg" width="100%" alt="غيل للأصول — العهدة وصيانة الأصول"></a>
</p>

<p align="center" dir="rtl"><strong>تابع الجهاز من تسليم العهدة حتى الإصلاح.</strong><br>
يستطيع أمين العهدة معرفة من تسلّم الجهاز وجدولة صيانته ومعرفة متى يتاح مجددًا.</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-assets/#example"><strong>جرّب غيل للأصول الآن ←</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-assets/archive/refs/heads/preview.zip"><strong>نزّل المصدر ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/docs/ar/quickstart/"><strong>شغّل التطبيق محليًا ←</strong></a>
</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-assets/#modules">المميزات</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/#case">جرّب قرارًا</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/#architecture">بنية النظام</a> ·
  <a href="https://ghaylstack.github.io/ghayl-assets/docs/ar/">دليل المطوّر</a> ·
  <a href="START-HERE.md">التجربة دون اتصال</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-assets/actions/workflows/ci.yml"><img alt="اختبارات طلبات المراجعة" src="https://github.com/GhaylStack/ghayl-assets/actions/workflows/ci.yml/badge.svg?event=pull_request"></a>
</p>

<p align="center"><strong>العربية</strong> · <a href="README.md">English</a> · <a href="RELEASE-CHECKLIST.md">قائمة الإصدار</a></p>

<div dir="rtl" lang="ar">

## استكشف غيل للأصول

[![غيل للأصول · العهدة وصيانة الأصول](site/showcase/ar.webp)](https://ghaylstack.github.io/ghayl-assets/#tour)

<p align="center" dir="rtl">
  <a href="site/showcase/en.webp">English</a> ·
  <a href="site/showcase/ar.webp">العربية</a> ·
  <a href="docs/ar/architecture.md">بنية النظام</a>
</p>

استخدم **لوحة الإدارة** لإعدادات المستأجر و**لوحة المؤسسة** للعمل اليومي. افتح `/assets` بعد تسجيل الدخول.

### جرّب التطبيق في المتصفّح

[افتح المثال](https://ghaylstack.github.io/ghayl-assets/). امسح رمز الأصل A-03 في موقعه المسجّل وقارن فروقات الجرد قبل المسح وبعده. استخدم زر الإعادة للبدء من جديد. تعمل التجربة ببيانات افتراضية دون حساب.

### أول مهمة بعد التشغيل المحلي

سلّم الجهاز LT-007 وجدول إصلاحه وتحقّق من منع استلامه في الورشة حتى يعيده حامله.

## ما الذي يمكنك إنجازه؟

| المجال | جرّب بنفسك |
| --- | --- |
| السجل | ميّز كل جهاز برمز داخل وحدته |
| العهدة | انقل الأصل بين الأعضاء النشطين |
| الصيانة | جدول العمل الوقائي ودوّن تفاصيل الإصلاح |
| الجرد | قارن المواقع المرصودة بالمواقع المسجّلة حاليًا |
| السجل الزمني | راجع من نفّذ إجراء الصيانة ومتى |

[دليل الاستخدام](docs/ar/product.md) · [القيود الحالية](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

### من العهدة إلى الورشة

طلب صيانة مفتوح واحد لكل أصل. يتطلب التسليم معرّف حساب عضو نشط في الوحدة. تُدخل معرّفات QR باللصق أو بقارئ يحاكي لوحة المفاتيح. يقارن الجرد بالمواقع الحالية. ما زال اختبار الأجهزة الفعلية وبدء Windows مطلوبًا.

![من العهدة إلى الورشة · التسجيل · العهدة · الصيانة · الإرجاع · الورشة](branding/showcase/request-ar.svg)

## بنية النظام

![تتصل لوحة الإدارة ولوحة المؤسسة والهاتف الاختياري بواجهة الخادم](branding/showcase/architecture-ar.svg)

تتصل واجهتا الويب بخادم ASP.NET Core 11 الذي يعزل المستأجرين ويتحقق من الصلاحيات. تُحفظ البيانات في PostgreSQL والملفات في RustFS ويُستخدم Valkey للتخزين المؤقت. ينسّق Aspire تشغيل الخدمات محليًا.

[تعرّف على بنية التطبيق](docs/ar/architecture.md)

## ابدأ العمل · غيل للأصول

### 1. جهّز بيئة العمل

فكّ [ملف المصدر](https://github.com/GhaylStack/ghayl-assets/archive/refs/heads/preview.zip) في مسار قصير. افتح `site/index.html` لتجربة المثال دون اتصال. لتشغيل التطبيق كاملًا استخدم بيئة تطوير معزولة. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

شغّل Docker أولًا. احتفظ بنسخة احتياطية من البيانات الدائمة والمفاتيح قبل الترقية.

### 2. افحص نسخة المصدر وشغّلها

من جذر المستودع في PowerShell، افحص المتطلبات ثم شغّل Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/assets` · راجع المنفذ المخصص في Aspire.

### 3. اضبط صلاحيات الوصول

اختر وحدة تنظيمية نشطة في مستأجر غير الجذر. امنح المشغّل صلاحيتي القراءة والإدارة في الدور ونطاق الوحدة. تكفي القراءة للاستعراض. تُمنع الكتابة عند انتحال حساب آخر.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

## جودة الإصدار والتحقق

[GitHub Actions](https://github.com/GhaylStack/ghayl-assets/actions) · [معايير القبول](docs/ACCEPTANCE.md) · [أدلة الاختبار](docs/TEST-EVIDENCE.md) · [قائمة الإصدار](RELEASE-CHECKLIST.md)

قبل النشر، راجع [القيود المعروفة](KNOWN-LIMITATIONS.md) و[دليل النشر الآمن](docs/DEPLOY-HTTPS.md). تحقّق من إعدادات الأسرار والنسخ الاحتياطي والاستعادة في بيئة التشغيل المستهدفة.

## الأدلة والمجتمع

| المهمة | الدليل |
| --- | --- |
| البدء وحل المشكلات | [المقدمة](docs/ar/introduction.md) · [التشغيل السريع](https://ghaylstack.github.io/ghayl-assets/docs/ar/quickstart/) · [دليل ويندوز](docs/WINDOWS-LOCAL.md) |
| استخدام التطبيق | [دليل الاستخدام](docs/ar/product.md) · [الدليل المنشور](https://ghaylstack.github.io/ghayl-assets/docs/ar/) |
| التطوير والاختبار | [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) |
| النشر والاستعادة | [النشر](docs/ar/deployment.md) · [التقدّم](PROGRESS.md) |
| الإبلاغ عن مشكلة | [المشكلات](https://github.com/GhaylStack/ghayl-assets/issues) · [الأمان](SECURITY.md) |

لبناء الدليل المحلي استخدم `npm ci --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[رخصة MIT](LICENSE) · [NOTICE](NOTICE) · [إشعارات الأطراف الأخرى](THIRD-PARTY-NOTICES.md)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

</div>
