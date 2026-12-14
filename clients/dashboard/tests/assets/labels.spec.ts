import { execFileSync } from "node:child_process";
import { readFile } from "node:fs/promises";
import { resolve } from "node:path";
import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

const decoder = process.env.ASSET_QR_PYTHON;
const ids = ["b1a28fcc-0179-4c38-bf41-85879aabeffd", "602f83e5-fb1a-4958-84ce-0a36bc4d831b"];

for (const ar of [true, false]) {
  test(`stocktake via ${decoder ? "decoded PNG" : "keyboard fixture"} · ${ar ? "Arabic" : "English"}`, async ({ page }, info) => {
    await page.setViewportSize({ width: ar ? 360 : 1280, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await page.addInitScript(theme => localStorage.setItem("GhaylAssets.theme", theme), ar ? "dark" : "light");
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**",
      ["Permissions.Assets.Records.View", "Permissions.Assets.Records.Manage"]);
    await mockJsonResponse(page, "**/api/v1/assets/units", [{ id: "one", name: "Muscat", arabicName: "مسقط" }]);

    const observations = new Map<string, string>();
    const records = ids.map((id, i) => ({ id, code: "QR-" + i, version: 1,
      data: { name: "Laptop حاسوب", location: "Store", category: "IT", status: "ready", history: [] } }));
    let round = "";
    await page.route("**/api/v1/assets/records**", async route => {
      const request = route.request();
      const params = new URL(request.url()).searchParams;
      expect(params.get("unitId")).toBe("one");
      const search = params.get("search");
      if (request.method() === "POST") {
        expect(params.get("round")).toBe(round);
        const change = request.postDataJSON();
        expect(change.action).toBe("scan");
        expect(change.version).toBe(1);
        expect(observations.has(change.code)).toBe(false);
        observations.set(change.code, change.location);
        return route.fulfill({ json: { code: change.code, version: 1 } });
      }
      const items = records.filter(item => !search || item.id === search)
        .map(item => ({ ...item, observed: observations.get(item.code) }));
      return route.fulfill({ json: { items, more: false, today: "2026-06-10" } });
    });

    await page.goto("/assets?culture=" + (ar ? "ar-OM" : "en-US"));
    const labels = [];
    for (const item of records) {
      const downloading = page.waitForEvent("download");
      await page.locator("article").filter({ hasText: item.code }).locator("a[download]").click();
      const download = await downloading;
      expect(download.suggestedFilename()).toBe(item.id + ".png");
      const path = info.outputPath(item.id + ".png");
      await download.saveAs(path);
      const bytes = await readFile(path);
      expect(bytes.subarray(0, 8).toString("hex")).toBe("89504e470d0a1a0a");
      expect([bytes.readUInt32BE(16), bytes.readUInt32BE(20)]).toEqual([320, 320]);
      const value = decoder ? execFileSync(decoder,
        [resolve("..", "..", "scripts", "verify-asset-label.py"), path, item.id], { encoding: "utf8" }).trim() : item.id;
      expect(value).toBe(item.id);
      labels.push(value);
    }

    const lookup = page.locator('input[name="search"]');
    await page.getByRole("button", { name: ar ? "بدء جرد جديد" : "New stocktake", exact: true }).click();
    round = await page.locator('input[name="round"]').inputValue();
    expect(round).toMatch(/^[a-f0-9-]{36}$/);
    for (const index of [0, 1, 0]) {
      await expect(lookup).toBeFocused();
      await page.keyboard.type(labels[index]);
      await expect(lookup).toHaveValue(labels[index]);
      await page.keyboard.press("Enter");
      const article = page.locator("article");
      await expect(article).toHaveCount(1);
      await expect(article.locator("h2")).toHaveText(records[index].code);
      const observed = article.getByLabel(ar ? "الموقع الفعلي" : "Observed location", { exact: true });
      if (observations.size < 2) {
        await observed.fill(index === 0 ? "Store" : "Workshop");
        await observed.press("Enter");
      }
      await expect(article.locator("strong[role=status]")).toHaveText(index === 0
        ? (ar ? "الموقع مطابق" : "Location confirmed") : (ar ? "موقع مختلف" : "Wrong location"));
      await expect(observed).toHaveCount(0);
    }
    expect([...observations]).toEqual([["QR-0", "Store"], ["QR-1", "Workshop"]]);
    const result = page.getByLabel(ar ? "نتيجة الجرد" : "Stocktake result");
    const next = () => page.waitForRequest(req => req.url().includes("/assets/records?"));
    await lookup.fill("");
    const cleared = next();
    await lookup.press("Enter");
    await cleared;
    for (const mode of ["unscanned", "mismatch", "matched"]) {
      const request = next();
      await result.selectOption(mode);
      const query = new URL((await request).url()).searchParams;
      expect(query.get("stocktake")).toBe(mode);
      expect(query.get("round")).toBe(round);
      expect(query.get("page")).toBe("1");
      expect(query.has("search")).toBe(false);
    }
    const changed = next();
    await page.getByRole("button", { name: ar ? "بدء جرد جديد" : "New stocktake", exact: true }).click();
    const params = new URL((await changed).url()).searchParams;
    expect(params.get("round")).not.toBe(round);
    expect(params.has("stocktake")).toBe(false);
    await expect(result).toHaveValue("");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  });
}
