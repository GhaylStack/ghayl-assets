import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

for (const manage of [false, true]) {
  test("mocked product permissions, manage=" + manage, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/assets/units", [{ id: "one", name: "Muscat" }]);
    const grants = ["Permissions.Assets.Records.View"];
    if (manage) grants.push("Permissions.Assets.Records.Manage");
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", grants);
    await mockJsonResponse(page, "**/api/v1/assets/records**", {
      items: [], more: false, today: "2026-06-10",
    });
    await page.goto("/assets");
    await expect(page.getByText("No records on this page.")).toBeVisible();
    await expect(page.locator('input[name="code"]')).toHaveCount(manage ? 1 : 0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
}

for (const culture of ["ar-OM", "en-US"]) {
  for (const theme of ["dark", "light"]) {
    test(`asset transfer and reminders · ${culture} · ${theme}`, async ({ page }) => {
      const ar = culture === "ar-OM";
      await page.setViewportSize({ width: theme === "dark" ? 360 : 1280, height: 900 });
      await seedAuthedSession(page, TEST_USER);
      await page.addInitScript(mode => localStorage.setItem("GhaylAssets.theme", mode), theme);
      await installShellMocks(page);
      await mockJsonResponse(page, "**/api/v1/identity/permissions**",
        ["Permissions.Assets.Records.View", "Permissions.Assets.Records.Manage"]);
      await mockJsonResponse(page, "**/api/v1/assets/units", [{ id: "one", name: "Muscat", arabicName: "مسقط" }]);
      let holder = "A";
      await page.route("**/api/v1/assets/records**", async route => {
        const request = route.request();
        expect(new URL(request.url()).searchParams.get("unitId")).toBe("one");
        if (new URL(request.url()).searchParams.has("historyId")) {
          return route.fulfill({ json: { more: false, items: [{ sequence: 1, movement: {
            action: "finish", actor: "Closer", note: "Fixed", serviceType: "corrective",
            technician: "Tech-07", due: "2026-06-02", at: "2026-06-03T08:00:00Z",
          } }] } });
        }
        if (request.method() === "POST") {
          expect(request.postDataJSON()).toEqual({ action: "transfer", code: "LT-007", version: 2, text: "B" });
          holder = "B";
          return route.fulfill({ json: { code: "LT-007", version: 3 } });
        }
        await route.fulfill({ json: { today: "2026-06-10", more: false, items: [{
          id: "b1a28fcc-0179-4c38-bf41-85879aabeffd", code: "LT-007", version: holder === "A" ? 2 : 3,
          data: { name: "Laptop", location: "مسقط", category: "IT", holder, status: "ready",
            nextService: "2026-06-10", intervalDays: 30, history: [] },
        }] } });
      });
      await page.goto("/assets?culture=" + culture);
      const article = page.locator("article").filter({ hasText: "LT-007" });
      await expect(article).toContainText(ar ? "مستحق اليوم" : "Due today");
      await expect(page.locator("html")).toHaveAttribute("dir", ar ? "rtl" : "ltr");
      expect(await page.evaluate(() => document.documentElement.classList.contains("dark"))).toBe(theme === "dark");
      await expect(article.locator("a[download]")).toHaveAttribute("href", /^data:image\/png/);
      await article.locator("summary").first().press("Enter");
      await expect(article.getByText("Tech-07")).toBeVisible();
      await expect(article.getByText("2026-06-02")).toBeVisible();
      await article.locator("summary").last().press("Enter");
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
      await article.getByLabel(ar ? "معرّف حساب المستلم الجديد" : "New custodian user ID").fill("B");
      await article.getByRole("button", { name: ar ? "نقل العهدة" : "Transfer custody" }).click();
      await expect(article.getByText("B", { exact: true })).toBeVisible();
    });
  }
}

for (const ar of [false, true]) {
  test(`workshop charges and journal metrics · ${ar ? "ar" : "en"}`, async ({ page }) => {
    await page.setViewportSize({ width: ar ? 360 : 1280, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await page.addInitScript(theme => localStorage.setItem("GhaylAssets.theme", theme), ar ? "dark" : "light");
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**",
      ["Permissions.Assets.Records.View", "Permissions.Assets.Records.Manage"]);
    await mockJsonResponse(page, "**/api/v1/assets/units", [{ id: "one", name: "Muscat" }]);
    const id = "b1a28fcc-0179-4c38-bf41-85879aabeffd";
    const charge = { itemCode: "BAT-1", sourceLine: "INV-42-1", unit: "piece", currency: "OMR", quantity: 2, unitPrice: 1.125 };
    let version = 3;
    await page.route("**/api/v1/assets/records**", async route => {
      const request = route.request();
      const params = new URL(request.url()).searchParams;
      expect(params.get("unitId")).toBe("one");
      if (request.method() === "POST") {
        expect(request.postDataJSON()).toEqual({ action: "charge", code: "LT-007", version: 3, charge });
        version++;
        return route.fulfill({ json: { code: "LT-007", version } });
      }
      if (params.has("reportId")) {
        expect(params.get("reportId")).toBe(id);
        return route.fulfill({ json: { complete: true, start: "2026-06-05T10:00:00Z", end: "2026-06-09T10:00:00Z",
          intervals: [{ kind: "workshop", start: "2026-06-09T08:00:00Z", end: null }], chargeCount: 1,
          custodyHours: 48, workshopHours: 8.5, utilization: 50, totals: { OMR: 2.25 },
          moreIntervals: true, completedCorrectiveRepairs: 2, meanCorrectiveRepairHours: 3.25 } });
      }
      if (params.has("historyId")) {
        return route.fulfill({ json: { items: [{ sequence: 4, movement: { action: "charge", actor: "Workshop",
          charge, at: "2026-06-09T08:30:00Z" } }] } });
      }
      return route.fulfill({ json: { items: [{ id, code: "LT-007", version, data: { name: "Laptop", status: "workshop",
        location: "Muscat", history: [] } }], today: "2026-06-09" } });
    });
    await page.goto("/assets?culture=" + (ar ? "ar-OM" : "en-US"));
    const article = page.locator("article");
    await article.locator("summary").last().press("Enter");
    const form = article.locator("form").filter({ has: page.locator("input[name=sourceLine]") });
    for (const [key, value] of Object.entries(charge)) {
      const field = form.locator('[name="' + key + '"]');
      if (key === "unit" || key === "currency") await field.selectOption(String(value));
      else await field.fill(String(value));
    }
    await form.locator("button").press("Enter");
    await expect(article.locator("summary").first()).toContainText("(4)");
    await article.getByRole("button", { name: ar ? "تقرير العهدة والصيانة" : "Custody and service report" }).click();
    await expect(article).toContainText("OMR");
    await expect(article).toContainText(ar ? "مستمر" : "In progress");
    const format = new Intl.NumberFormat(ar ? "ar-OM" : "en-US");
    await expect(article.locator("dl div").filter({ hasText: ar ? "من الاستلام إلى الإتمام" : "from intake to completion" })
      .locator("dd")).toHaveText(format.format(3.25));
    await expect(article.locator("dl div").filter({ has: page.getByText(ar ? "الإصلاحات التصحيحية المكتملة" :
      "Completed corrective repairs", { exact: true }) }).locator("dd")).toHaveText(format.format(2));
    await article.locator("summary").first().press("Enter");
    await expect(article).toContainText("INV-42-1");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  });
}
