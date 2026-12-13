# Ghayl Assets · QA cycle 2 · 2026-12-13

[Draft 2](https://github.com/GhaylStack/ghayl-assets/pull/2) started this cycle at cbf0def70eb2b8642a97873178f3c20ac68ed82b. Tested **772089c8cd5470bc28bf747017d20576b4212ac8** on Linux. The API was unchanged and reused the previous Release build. See [earlier evidence](TEST-EVIDENCE.md) for transactional retirement and transfer tests and [PR 1](https://github.com/GhaylStack/ghayl-assets/pull/1) for acceptance scope.

## Reproduction

Use the [Connected Chromium setup](en/testing.md#connected-chromium) with isolated seed-demo data, a private demo password and two distinct active synthetic member IDs. This run used restored PostgreSQL 18.7, Kestrel, Vite, Node 26.14.0 and headless Chromium 159.0.8154.6. Each mode creates its own unit. From the repository root run the modes in separate shells with the same demo environment. The final measurement overlapped browser checks, build and lint.

```sh
npm install --prefix ../work/qa-tools --ignore-scripts --no-fund --no-audit axe-core@4.11.0
node clients/dashboard/tests/assets/cycle2.mjs load
AXE_SCRIPT="$PWD/../work/qa-tools/node_modules/axe-core/axe.min.js" node clients/dashboard/tests/assets/cycle2.mjs keyboard
cd clients/dashboard
npm run build
npm run lint
npm run test:e2e -- --project=chromium --workers=2 tests/assets/records.spec.ts
```

## Sustained HTTP run

Two loops under one API-issued admin session, each targeting one cycle per 800 ms for 60 seconds. Both completed 75 cycles. The fleet in this unit grew from zero to 150. Each cycle registered one asset, raced two different recipients, raced transfer against return, raced two different locations in a fresh round, then read back the version, winning holder or return and winning observation. All 150 reconciled at version 3. Each of 450 pairs produced one success and one 409. Across 1,200 measured requests in 60.550 s (19.82 requests/s including pacing), 750 succeeded with no unexpected statuses. Setup and browser traffic are excluded from these counts.

Client elapsed milliseconds, nearest rank, 150 samples per row.

| Operation | p50 | p95 | p99 | Max |
|---|---:|---:|---:|---:|
| Register |58.92|146.67|227.47|243.20|
| Issue |69.77|139.68|162.28|334.15|
| Issue 409 |68.54|140.33|163.24|333.60|
| Transfer or return |63.98|218.89|372.06|385.27|
| Transfer or return 409 |64.34|213.97|366.28|373.55|
| Scan |60.34|202.89|389.41|392.44|
| Scan 409 |76.05|259.86|408.76|471.12|
| Lookup |40.41|133.80|304.84|397.00|

This measures local contention at a fixed pace. Production capacity, multi-session saturation and long-duration soak remain unmeasured.

## Keyboard and accessibility

Starting a round now selects the lookup field. After a successful scan the disappearing form returns focus to lookup and selects the previous value. Empty results and observation states have status roles. The first axe run flagged button contrast. Asset actions now use the darker brand-800 shade.

Four connected journeys passed at 900 px height. English LTR used light 1280 and dark 390. Arabic RTL used light 390 and dark 1280. After API sign-in, only keyboard events selected the unit, opened a round and entered two opaque IDs and locations per journey. Each round persisted one match, one wrong site and one missing item. All eight saves restored focus. Eight axe-core checks of the assets section before and after scans reported zero violations under WCAG 2.0/2.1 A/AA tags. Checked accessible names on tab targets, document direction, theme and horizontal overflow. Dashboard build passed, lint reported zero errors and 12 existing Fast Refresh warnings, and all six separate mocked Chromium tests passed.

Remaining checks include a physical QR reader and printed labels, assistive technology, other browser engines and real handhelds. Automated checks alone cannot establish WCAG conformance. Windows startup, independent verification, CI disposition and merges remain with the coordinator.

## خلاصة الجرد والعهد

نجحت ١٥٠ دورة على PostgreSQL خلال ٦٠٫٥٥ ثانية. من أصل ١٢٠٠ طلب نجح ٧٥٠ وعاد ٤٥٠ بتعارض متوقع. تطابقت الحيازة والموقع والإصدار بعد كل دورة. بلغ زمن البحث عند المئين ٩٥ نحو ١٣٤ مللي ثانية مع تشغيل البناء وفحوص الواجهة بالتزامن.

تحسّن تباين الأزرار وعاد التركيز إلى حقل البحث بعد الحفظ. نجحت أربعة مسارات بلوحة المفاتيح بالعربية والإنجليزية وثمانية فحوص آلية للإتاحة. يلزم التحقق بقارئ فعلي وملصقات مطبوعة وقارئ شاشة وأجهزة محمولة. يتولى المنسق تشغيل Windows والمراجعة المستقلة وبوابات الإصدار.
