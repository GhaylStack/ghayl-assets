# Ghayl Assets · غيل للأصول

[جرّب في المتصفّح](https://ghaylstack.github.io/ghayl-assets/#case) · [Try in browser](https://ghaylstack.github.io/ghayl-assets/index.en.html#case) · [المصدر · Source ZIP](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip) · [SHA-256](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip.sha256) · [2026.12](https://github.com/GhaylStack/ghayl-assets/releases/tag/source-2026.12)

نفّذ أحد الأوامر التالية في مجلد التنزيل، ثم قارن الناتج بمحتوى [ملف التحقق](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip.sha256) قبل فكّ الضغط. توقّف إذا اختلفت البصمة.

Run one command in the download folder. Compare its output with the [checksum file](https://github.com/GhaylStack/ghayl-assets/releases/download/source-2026.12/ghayl-assets-2026.12-source.zip.sha256) before extracting. Stop if the hashes differ.

**PowerShell**

~~~powershell
(Get-FileHash -Algorithm SHA256 .\ghayl-assets-2026.12-source.zip).Hash.ToLowerInvariant()
~~~

**Linux** · `sha256sum ghayl-assets-2026.12-source.zip`

**macOS** · `shasum -a 256 ghayl-assets-2026.12-source.zip`

**SHA-256**

~~~text
3008a904e1be59ab1740c2215a7c28011277c6fc3a834966c680314cf85eabad
~~~

## العربية

[جرد أجهزة الفروع](https://ghaylstack.github.io/ghayl-assets/#case) · [التشغيل المحلي](https://ghaylstack.github.io/ghayl-assets/#start)

1. للتجربة دون اتصال، فكّ الملف وافتح `site/index.html`. يعمل المثال ببيانات تجريبية دون حساب. يعكس الدليل المضمّن في الملف نسخة الإصدار. يتوفّر [المثال الأحدث](https://ghaylstack.github.io/ghayl-assets/#case) على الموقع.
2. لتشغيل التطبيق كاملًا، جهّز Docker بحاويات لينكس و‎.NET SDK 11.0.101 وNode.js 26.14.0 في بيئة تطوير منفصلة. راجع [دليل التشغيل](docs/ar/quickstart.md) قبل البدء.
3. بعد تشغيل الخدمات، افتح لوحة المؤسسة من Aspire وسجّل الدخول بحساب تجريبي ثم انتقل إلى `/assets`. راجع [الدليل](docs/ar/product.md) و[القيود](docs/ar/known-limitations.md).

نجحت الفحوص السبعة في بيئات معزولة. يلزم اختبار بيئة النشر الفعلية. [اختبارات التطبيق](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320134) · [النشر والاستعادة](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320220)

## English

[Branch stocktake](https://ghaylstack.github.io/ghayl-assets/index.en.html#case) · [Local setup](https://ghaylstack.github.io/ghayl-assets/index.en.html#start)

1. For an offline sample, extract the ZIP and open `site/index.en.html`. No account needed. The bundled guide reflects the release. The [newer scenario](https://ghaylstack.github.io/ghayl-assets/index.en.html#case) is available online.
2. For the full development build, prepare Docker with Linux containers, .NET SDK 11.0.101 and Node.js 26.14.0 in an isolated workspace. Follow the [setup instructions](docs/en/quickstart.md).
3. Open Dashboard from Aspire, sign in with a test account and open `/assets`. Check the [user guide](docs/en/product.md) and [limitations](docs/en/known-limitations.md).

Seven isolated checks passed. Verify your deployment environment separately. [Application tests](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320134) · [Deployment and recovery](https://github.com/GhaylStack/ghayl-assets/actions/runs/49370320220)

[Security](SECURITY.md) · [License](LICENSE) · [Notice](NOTICE) · [Attributions](THIRD-PARTY-NOTICES.md)
