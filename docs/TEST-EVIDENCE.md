# Ghayl Assets verification record

[Actions](https://github.com/GhaylStack/ghayl-assets/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `InitialAssets` migration |
| Domain | Release build, architecture report and `Assets.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~ProductBoundaryTests` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/assets/records.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

سلّم الجهاز LT-007 وجدول إصلاحه وتحقّق من منع استلامه في الورشة حتى يعيده حامله.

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
