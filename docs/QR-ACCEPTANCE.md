# AS-07 · QR reader acceptance

## Verify the exported file

Use synthetic labels only. From clients/dashboard, install the locked dashboard dependencies and Playwright Chromium as described in [Testing](en/testing.md). For independent decoding, point ASSET_QR_PYTHON to a Python environment with Pillow and zxing-cpp. The verified combination was Python 3.13, Pillow 13.0.0 and zxing-cpp 3.2.2. These are optional test tools outside the runtime.

~~~powershell
$env:ASSET_QR_PYTHON = (Get-Command python).Source
npm run test:e2e -- --project=chromium --workers=1 tests/assets/labels.spec.ts tests/assets/records.spec.ts
~~~

Check the two cases named **stocktake via decoded PNG**. They read actual browser downloads and compare raw QR bytes against an independent expected UUID. Each fixture has two labelled assets. The test types decoded values, submits Enter, confirms one matching site and one discrepancy, then repeats the first scan. Without the variable, the two **keyboard fixture** cases check downloaded PNG headers and dimensions and use predetermined IDs for input. They give no optical decoding evidence.

To check an individual export from the repository root, run `python scripts/verify-asset-label.py PATH_TO_PNG EXPECTED_UUID`. Read the expected ID from the authenticated records response in the correct unit. Keep the file separate from customer data. A successful check prints only the expected UUID. A different value, multiple codes, incorrect format or a failed read must return a nonzero exit.

## Physical reader test

1. Record commit, date, browser, operating system, scanner model and firmware, keyboard layout, printer, DPI and actual printed size. Use the real local API with a test tenant, a scoped editor and a second user without that grant. Set the scanner to keyboard input with an Enter suffix.
2. Register two synthetic assets in one unit at Store. Download each PNG, check its expected ID independently and print without cropping the white margin. Stop if the payload includes anything other than the ID.
3. Open a new stocktake. With focus in Find, scan the first print and confirm exactly one matching asset. Enter Store. Confirm location match and that focus returns to Find with the previous value selected.
4. Scan the second without touching the keyboard. Record Workshop. Confirm the discrepancy. Rescan the first. Confirm no second observation form. Clear only the search field, keep the round and confirm both observations survive reload using that round ID.
5. Check another unit and the user lacking scope. No protected record or history may appear. Repeat in English light and Arabic dark. Record each result, mismatches and a redacted evidence reference. Never retain credentials or production labels.

Keep AS-07 open until all physical checks pass on a named device.

## التحقق بالقارئ الفعلي

استخدم مستأجرًا تجريبيًا وحسابًا بصلاحية الإدارة وآخر بلا صلاحية الوحدة. دوّن الالتزام والتاريخ ونظام التشغيل والمتصفح وطراز القارئ وإصداره وتخطيط لوحة المفاتيح والطابعة والدقة وأبعاد الملصق. اضبط القارئ لإرسال Enter بعد المعرّف.

نزّل ملصقين لأصلين تجريبيين في المخزن نفسه. طابق كل معرّف مع استجابة الخادم ثم اطبع الملصق كاملًا بهامشه الأبيض. ابدأ جردًا جديدًا وامسح الأول وسجّل موقعه الصحيح. تأكد من عودة التركيز إلى البحث وتحديد النص. امسح الثاني دون لمس لوحة المفاتيح وسجّل موقعًا مختلفًا. أعد مسح الأول وتحقّق من منع تكرار المشاهدة. أعد عرض الجولة بمعرّفها وتحقق من حفظ النتيجتين. جرّب وحدة أخرى وحسابًا بلا صلاحية وتأكد من عدم ظهور بيانات الأصل أو سجله. كرر بالعربية الداكنة والإنجليزية الفاتحة ووثّق النتائج دون بيانات حساسة.
