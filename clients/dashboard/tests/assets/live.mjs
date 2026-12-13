// Run against a disposable local seed-demo instance only. No mocked requests.
import { chromium, expect } from "@playwright/test";
import QRCode from "qrcode";
import { randomUUID } from "node:crypto";

function localOrigin(value) {
  const url = new URL(value);
  if (!["localhost", "127.0.0.1"].includes(url.hostname) || !["http:", "https:"].includes(url.protocol)) {
    throw new Error("Use only disposable loopback services");
  }
  return url.origin;
}
const origin = localOrigin(process.env.ASSET_API ?? "http://127.0.0.1:5030");
const dashboard = localOrigin(process.env.ASSET_DASHBOARD ?? "http://localhost:5174");
const password = process.env.Seed__DemoPassword;
if (!password) throw new Error("Provide Seed__DemoPassword for the isolated demo instance");
let access;
async function call(route, body, token = access) {
  const r = await fetch(origin + "/api/v1/" + route, {
    method: body ? "POST" : "GET",
    headers: { tenant: "acme", "content-type": "application/json", ...(token ? { authorization: "Bearer " + token } : {}) },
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
const closer = process.env.ASSET_CLOSER_EMAIL
  ? await call("identity/token/issue", { email: process.env.ASSET_CLOSER_EMAIL, password }, null)
  : session;
const technicianId = (await call("identity/profile")).id;
const closerId = (await call("identity/profile", undefined, closer.accessToken)).id;
if (process.env.ASSET_CLOSER_EMAIL) {
  expect(technicianId).not.toEqual(closerId);
  for (const right of ["View", "Manage"]) {
    await call("organizations/units/" + unit + "/grants", {
      id: unit, userId: closerId, permission: "Permissions.Assets.Records." + right, includeDescendants: false,
      validFromUtc: new Date(Date.now() - 86400000).toISOString(),
    });
  }
}
const route = "assets/records?unitId=" + unit;
const browser = await chromium.launch();
try {
  for (const ar of [false, true]) {
    async function open(account) {
      const page = await browser.newPage({ viewport: { width: ar ? 390 : 1280, height: 900 } });
      page.setDefaultTimeout(18000);
      await page.addInitScript(({ session, ar }) => {
        localStorage.setItem("GhaylAssets.dashboard.tenant", "acme");
        localStorage.setItem("GhaylAssets.dashboard.accessToken", session.accessToken);
        localStorage.setItem("GhaylAssets.dashboard.refreshToken", session.refreshToken);
        localStorage.setItem("GhaylAssets.theme", ar ? "dark" : "light");
      }, { session: account, ar });
      await page.goto(dashboard + "/assets?culture=" + (ar ? "ar-OM" : "en-US"));
      await page.locator("select").filter({ has: page.locator('option[value="' + unit + '"]') }).selectOption(unit);
      expect(await page.evaluate(() => document.documentElement.dir)).toEqual(ar ? "rtl" : "ltr");
      expect(await page.evaluate(() => document.documentElement.classList.contains("dark"))).toEqual(ar);
      return page;
    }
    let page = await open(session);
    const code = ar ? "LT-AR" : "LT-EN";
    const register = page.locator("form").filter({ has: page.locator('[name="code"]') });
    let article = page.locator("article").filter({ hasText: code });
    async function submit(form, fields) {
      for (const [key, value] of Object.entries(fields)) await form.locator('[name="' + key + '"]').fill(value);
      const response = page.waitForResponse(r => r.url().includes("/assets/records?") && r.request().method() === "POST");
      await form.locator("button").click();
      const result = await response;
      expect(result.status()).toBe(200);
      const { version } = await result.json();
      await expect(article.locator("summary").first()).toContainText("(" + version + ")", { timeout: 15000 });
    }
    await submit(register, { code, text: "حاسوب Laptop", location: "Muscat", category: "IT" });
    async function act(en, arabic, fields = {}) {
      await article.locator("summary").last().press("Enter");
      const form = article.locator("form").filter({ has: page.getByRole("button", { name: ar ? arabic : en, exact: true }) });
      await submit(form, fields);
    }
    const label = (await call(route + "&search=" + code)).items[0].id;
    const download = page.waitForEvent("download");
    await article.locator("a[download]").click();
    const png = await download;
    expect(png.suggestedFilename()).toEqual(label + ".png");
    const modules = QRCode.create(label).modules;
    const observed = await article.locator("a[download]").evaluate(async (link, size) => {
      const image = new Image();
      image.src = link.href;
      await image.decode();
      const canvas = document.createElement("canvas");
      canvas.width = canvas.height = image.width;
      const ctx = canvas.getContext("2d");
      ctx.drawImage(image, 0, 0);
      const point = i => Math.floor((i + 4.5) * image.width / (size + 8));
      return Array.from({ length: size ** 2 }, (_, i) =>
        Number(ctx.getImageData(point(i % size), point(Math.floor(i / size)), 1, 1).data[0] === 0));
    }, modules.size);
    expect(observed).toEqual([...modules.data]);
    await expect(call(route + "&search=" + label, undefined, null)).rejects.toThrow("401");
    const lookup = page.locator("input[name=search]");
    await lookup.pressSequentially(label);
    const found = page.waitForResponse(r => r.url().includes("/assets/records?") && new URL(r.url()).searchParams.get("search") === label);
    await lookup.press("Enter");
    expect((await (await found).json()).items.map(x => x.id)).toEqual([label]);
    await expect(article.locator("h2")).toHaveText(code);
    await act("Issue asset", "تسليم الأصل", { text: people[0] });
    await act("Transfer custody", "نقل العهدة", { text: people[1] });
    await act("Corrective service", "صيانة تصحيحية", { text: "Screen", due: "2026-06-09" });
    await act("Record return", "تسجيل الاستلام");
    await act("Admit to workshop", "استلام في الورشة");
    if (closer !== session) {
      await page.close();
      page = await open(closer);
      article = page.locator("article").filter({ hasText: code });
      await expect(article.getByText(technicianId, { exact: true })).toBeVisible();
    }
    await act("Complete service", "إنهاء الصيانة", { text: "Repaired" });
    await act("Retire permanently", "إخراج نهائي من الخدمة", { text: "End of life" });
    await article.locator("summary").first().press("Enter");
    await expect(article.getByText("Repaired", { exact: true })).toBeVisible();
    const completion = article.locator("li").filter({ hasText: "Repaired" });
    for (const detail of [technicianId, closerId, "2026-06-09", ar ? "صيانة تصحيحية" : "Corrective service"]) {
      await expect(completion).toContainText(detail);
    }
    const journal = await call(route + "&historyId=" + label);
    expect(journal.items).toHaveLength(8);
    expect(journal.items[0].movement).toMatchObject({ action: "retire", note: "End of life" });
    expect(journal.items[1].movement).toMatchObject({ action: "finish", technician: technicianId,
      actor: closerId, due: "2026-06-09", serviceType: "corrective", note: "Repaired" });
    expect(journal.items[2].movement).toMatchObject({ action: "intake", actor: technicianId });
    for (const change of [{ action: "issue", text: people[0] }, { action: "preventive", due: "2027-06-09", text: "Check" }]) {
      await expect(call(route, { code, version: 8, ...change })).rejects.toThrow("422");
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
    console.log(code, "8 saved movements with history");
    await page.close();
  }
} finally {
  await browser.close();
}

// Exercise two distinct writes against one version, then reconcile stocktake discrepancies.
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

// The due filter spans a full page plus today. Tomorrow is outside the result.
const { today } = await call(route);
const relative = days => new Date(Date.parse(today + "T00:00:00Z") + days * 86400000).toISOString().slice(0, 10);
for (let i = 0; i < 22; i++) {
  const code = "DUE-" + String(i).padStart(2, "0");
  await call(route, { code, version: 0, action: "register", text: "Monitor", location: "Store", category: "IT" });
  await call(route, { code, version: 1, action: "preventive", text: "Inspect", due: relative(i < 20 ? -1 : i - 20) });
}
const overdue = await call(route + "&filter=due");
const dueNow = await call(route + "&filter=due&page=2");
expect(overdue.more).toBe(true);
expect(overdue.items).toHaveLength(20);
expect(overdue.items.every(x => x.data.due < today)).toBe(true);
expect(dueNow.more).toBe(false);
expect(dueNow.items.map(x => [x.code, x.data.due])).toEqual([["DUE-20", today]]);
console.log("Due across pages: 20 overdue, 1 today, 1 future excluded");
