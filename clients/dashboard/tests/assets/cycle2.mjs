// Run against a disposable local seed-demo instance only. No mocked requests.
import { chromium, expect } from "@playwright/test";
import { randomUUID } from "node:crypto";

if (!["keyboard", "load"].includes(process.argv[2])) throw new Error("Choose keyboard or load");
if (process.argv[2] === "keyboard" && !process.env.AXE_SCRIPT) throw new Error("Set AXE_SCRIPT to axe.min.js");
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
const route = "assets/records?unitId=" + unit;
const register = code => call(route, { code, version: 0, action: "register", text: "Scanner", category: "IT", location: "Store" });
if (process.argv[2] === "load") {
  const samples = {};
  const start = performance.now();
  async function timed(label, operation) {
    const before = performance.now();
    try {
      return await operation();
    } catch (error) {
      if (error.message !== "assets/records returned 409") throw error;
      label += "-409";
      return null;
    } finally {
      (samples[label] ??= []).push(performance.now() - before);
    }
  }
  async function lane(prefix) {
    let count = 0;
    while (performance.now() - start < 60000) {
      const before = performance.now();
      const code = prefix + String(++count).padStart(5, "0");
      const round = route + "&round=" + randomUUID();
      await timed("register", () => register(code));
      async function race(label, version, pair, url = route) {
        const results = await Promise.all(pair.map(fields =>
          timed(label, () => call(url, { code, version, ...fields }))));
        expect(results.filter(Boolean)).toHaveLength(1);
        return results.findIndex(Boolean);
      }
      const owner = await race("issue", 1, people.map(text => ({ action: "issue", text })));
      const next = await race("transfer-return", 2, [{ action: "transfer", text: people[1-owner] }, { action: "checkin" }]);
      const locations = ["Store", "Office"];
      const winner = await race("scan", 3, locations.map(location => ({ action: "scan", location })), round);
      const result = await timed("lookup", () => call(round + "&search=" + code));
      expect(result.items).toHaveLength(1);
      expect(result.items[0]).toMatchObject({ code, version: 3, observed: locations[winner] });
      expect(result.items[0].data.holder ?? null).toBe(next === 0 ? people[1-owner] : null);
      await new Promise(resolve => setTimeout(resolve, Math.max(0, 800 - (performance.now() - before))));
    }
    return count;
  }
  const counts = await Promise.all(["A", "B"].map(lane));
  console.log(counts, performance.now() - start);
  for (const [name, times] of Object.entries(samples)) {
    times.sort((a,b) => a-b);
    console.log(name, times.length, ...[.5,.95,.99,1].map(p => times[Math.ceil(p*times.length)-1].toFixed(2)));
  }
}

if (process.argv[2] === "keyboard") {
  for (const code of ["QA-01", "QA-02", "QA-03"]) await register(code);
  const { items } = await call(route);
  const browser = await chromium.launch();
  try {
    console.log(browser.version());
    for (const ar of [false, true]) {
      for (const dark of [false, true]) {
        const width = dark === ar ? 1280 : 390;
        const page = await browser.newPage({ viewport: { width, height: 900 } });
        await page.addInitScript(({ session, dark }) => {
          localStorage.setItem("GhaylAssets.dashboard.tenant", "acme");
          localStorage.setItem("GhaylAssets.dashboard.accessToken", session.accessToken);
          localStorage.setItem("GhaylAssets.dashboard.refreshToken", session.refreshToken);
          localStorage.setItem("GhaylAssets.theme", dark ? "dark" : "light");
        }, { session, dark });
        await page.goto("http://localhost:5174/assets?culture=" + (ar ? "ar-OM" : "en-US"));
        const press = key => page.keyboard.press(key);
        async function tabTo(target) {
          await expect(target).toBeVisible();
          await expect(target).toHaveAccessibleName(/\S/);
          for (let n = 0; n < 80; n++) {
            if (await target.evaluate(el => el === document.activeElement)) return;
            await press("Tab");
          }
          throw new Error("Tab unreachable " + target);
        }
        const select = page.locator("select").filter({ has: page.locator('option[value="' + unit + '"]') });
        await tabTo(select);
        expect(await page.evaluate(() => document.documentElement.classList.contains("dark"))).toBe(dark);
        await expect(page.locator("html")).toHaveAttribute("dir", ar ? "rtl" : "ltr");
        await press("Home");
        const index = await select.evaluate((el, id) => [...el.options].findIndex(o => o.value === id), unit);
        for (let i = 0; i < index; i++) await press("ArrowDown");
        await expect(select).toHaveValue(unit);
        const search = page.locator('input[name="search"]');
        const panel = page.locator("section").filter({ has: search }).last();
        await tabTo(panel.locator('form button[type="button"]').first());
        await press("Enter");
        await expect(search).toBeFocused();
        await expect(panel.locator("article")).toHaveCount(3);
        await page.addScriptTag({ path: process.env.AXE_SCRIPT });
        async function check() {
          expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
          const violations = await panel.evaluate(async el => (await window.axe.run(el, {
            runOnly: { type: "tag", values: ["wcag2a","wcag2aa","wcag21a","wcag21aa"] },
          })).violations.map(v => [v.id, v.nodes[0].target]));
          expect(violations).toEqual([]);
        }
        await check();
        for (const [i, location] of ["Store", "Office"].entries()) {
          await page.keyboard.type(items[i].id);
          await expect(search).toHaveValue(items[i].id);
          await press("Enter");
          const article = panel.locator("article");
          await expect(article).toHaveCount(1);
          await expect(article.locator("h2")).toHaveText(items[i].code);
          await tabTo(article.locator('input[name="location"]').first());
          await page.keyboard.type(location);
          await press("Enter");
          await expect(article.locator('form input[name="location"]:visible')).toHaveCount(0);
          await expect(search).toBeFocused();
          await expect(article.getByText(location, { exact: true }).last()).toBeVisible();
        }
        await check();
        const round = await panel.locator('[name="round"]').inputValue();
        const result = await call(route + "&round=" + round);
        expect(result.items.map(x => x.observed)).toEqual(["Store","Office",null]);
        console.log(ar ? "ar" : "en", dark ? "dark" : "light", width, "passed");
        await page.close();
      }
    }
  } finally {
    await browser.close();
  }
}
