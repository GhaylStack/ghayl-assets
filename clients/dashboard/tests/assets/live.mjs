// Run against a disposable local seed-demo instance only. No mocked requests.
import { chromium, expect } from "@playwright/test";
import { randomUUID } from "node:crypto";

const origin = "http://127.0.0.1:5030";
const password = process.env.Seed__DemoPassword;
if (!password) throw new Error("Provide Seed__DemoPassword for the isolated demo instance");
let access;
async function call(route, body) {
  const r = await fetch(origin + "/api/v1/" + route, {
    method: body ? "POST" : "GET",
    headers: { tenant: "acme", "content-type": "application/json", ...(access ? { authorization: "Bearer " + access } : {}) },
    body: JSON.stringify(body),
  });
  if (!r.ok) throw new Error(route.split("?")[0] + " returned " + r.status);
  return r.json();
}
const session = await call("identity/token/issue", { email: "admin@acme.com", password });
access = session.accessToken;
const suffix = randomUUID().slice(0, 8);
const typeId = await call("organizations/types", { name: "Demo-" + suffix });
const unit = await call("organizations/units", { name: "Assets-" + suffix, typeId, code: "QA-" + suffix });
const people = process.env.ASSET_TEST_MEMBERS?.split(",") ?? [];
if (people.length !== 2) throw new Error("Provide two active synthetic acme UUIDs in ASSET_TEST_MEMBERS");
for (const userId of people) {
  await call("organizations/units/" + unit + "/memberships", {
    id: unit, userId, isPrimary: false, validFromUtc: new Date(Date.now() - 86400000).toISOString(),
  });
}
const browser = await chromium.launch();
try {
  for (const ar of [false, true]) {
    const page = await browser.newPage({ viewport: { width: ar ? 390 : 1280, height: 900 } });
    page.setDefaultTimeout(18000);
    await page.addInitScript(({ session, ar }) => {
      localStorage.setItem("GhaylAssets.dashboard.tenant", "acme");
      localStorage.setItem("GhaylAssets.dashboard.accessToken", session.accessToken);
      localStorage.setItem("GhaylAssets.dashboard.refreshToken", session.refreshToken);
      localStorage.setItem("GhaylAssets.theme", ar ? "dark" : "light");
    }, { session, ar });
    await page.goto("http://localhost:5174/assets?culture=" + (ar ? "ar-OM" : "en-US"));
    await page.locator("select").filter({ has: page.locator('option[value="' + unit + '"]') }).selectOption(unit);
    const code = ar ? "LT-AR" : "LT-EN";
    const register = page.locator("form").filter({ has: page.locator('[name="code"]') });
    const article = page.locator("article").filter({ hasText: code });
    async function submit(form, fields) {
      for (const [key, value] of Object.entries(fields)) await form.locator('[name="' + key + '"]').fill(value);
      const response = page.waitForResponse(r => r.url().includes("/assets/records?") && r.request().method() === "POST");
      await form.locator("button").click();
      const result = await response;
      expect(result.status()).toBe(200);
      const { version } = await result.json();
      await expect(article.locator("summary").first()).toContainText("(" + version + ")", { timeout: 15000 });
    }
    await submit(register, { code, text: "Laptop", location: "Muscat", category: "IT" });
    async function act(en, arabic, fields = {}) {
      await article.locator("summary").last().press("Enter");
      const form = article.locator("form").filter({ has: page.getByRole("button", { name: ar ? arabic : en, exact: true }) });
      await submit(form, fields);
    }
    await act("Issue asset", "تسليم الأصل", { text: people[0] });
    await act("Transfer custody", "نقل العهدة", { text: people[1] });
    await act("Corrective service", "صيانة تصحيحية", { text: "Screen", due: "2026-06-09" });
    await act("Record return", "تسجيل الاستلام");
    await act("Admit to workshop", "استلام في الورشة");
    await act("Complete service", "إنهاء الصيانة", { text: "Repaired" });
    await act("Retire permanently", "إخراج نهائي من الخدمة", { text: "End of life" });
    await article.locator("summary").first().press("Enter");
    await expect(article.getByText("Repaired", { exact: true })).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
    console.log(code, "8 saved movements with history");
    await page.close();
  }
} finally {
  await browser.close();
}

// Exercise two distinct writes against one version, then reconcile stocktake discrepancies.
const route = "assets/records?unitId=" + unit;
const code = "RACE";
const change = (version, action, fields = {}) => call(route, { code, version, action, ...fields });
await change(0, "register", { location: "Store", category: "Loan", text: "Scanner" });
await change(1, "move", { location: "Muscat" });
await change(2, "classify", { category: "IT" });
const filtered = await call(route + "&location=Muscat&category=IT&search=RACE");
expect(filtered.items).toHaveLength(1);
await change(3, "issue", { text: people[0] });
const race = await Promise.allSettled([change(4, "transfer", { text: people[1] }), change(4, "checkin")]);
expect(race.filter(r => r.status === "fulfilled")).toHaveLength(1);
expect(race.some(r => r.status === "rejected" && r.reason.message.endsWith("409"))).toBeTruthy();
const after = (await call(route + "&search=RACE")).items[0];
expect(after.version).toBe(5);
const round = randomUUID();
const scan = { action: "scan", version: 5, code, location: "Store" };
await call(route + "&round=" + round, scan);
await expect(call(route + "&round=" + round, scan)).rejects.toThrow("409");
await call(route, { code: "OTHER", action: "register", version: 0, text: "Phone", location: "Muscat", category: "IT" });
const inventory = await call(route + "&round=" + round + "&location=Muscat");
expect(inventory.items.filter(x => !x.observed)).toHaveLength(1);
expect(inventory.items.filter(x => x.observed && x.observed !== x.data.location)).toHaveLength(1);
console.log("Transfer vs return serialized, one missing item and one wrong site, duplicate scan rejected");
