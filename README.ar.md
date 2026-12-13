# غيل للأصول

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-assets) · [Actions](https://github.com/GhaylStack/ghayl-assets/actions)

يستطيع أمين العهدة معرفة من تسلّم الجهاز وجدولة صيانته ومعرفة متى يتاح مجددًا.

**نسخة تطوير خاصة** · العهدة وصيانة الأصول · `/assets`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/assets` · راجع المنفذ المخصص في Aspire.

اختر وحدة تنظيمية نشطة في مستأجر غير الجذر. امنح المشغّل صلاحيتي القراءة والإدارة في الدور ونطاق الوحدة. تكفي القراءة للاستعراض. تُمنع الكتابة عند انتحال حساب آخر.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

## أول تجربة

سلّم الجهاز LT-007 وجدول إصلاحه وتحقّق من منع استلامه في الورشة حتى يعيده حامله.

طلب صيانة مفتوح واحد لكل أصل. يتطلب التسليم معرّف حساب عضو نشط في الوحدة. تُدخل معرّفات QR باللصق أو بقارئ يحاكي لوحة المفاتيح. يقارن الجرد بالمواقع الحالية. ما زال اختبار الأجهزة الفعلية وبدء Windows مطلوبًا.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.
