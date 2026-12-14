// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join("");
  const scenarios = [t("All labels","كل الملصقات"),t("Unscanned","لم تُمسح"),t("Wrong site","موقع مختلف")];
  function illustrate(i) {
    // Twelve sample labels. The square brackets mean the location differs.
    const missing = [2,5,8], moved = [3,10];
    const cabinet = repeat(12, n => {
      const x = 32+(n%4)*121, y = 25+Math.floor(n/4)*80;
      const blank = missing.includes(n), mismatch = moved.includes(n);
      const selected = i === 0 || (i === 1 ? blank : mismatch);
      const mark = blank ? path(`M${x+75} ${y+21}h16`,sub,2) : mismatch ?
        path(`M${x+74} ${y+21}h17m-6-6 6 6 -6 6`,tone,2) :
        path(`M${x+74} ${y+21}l6 6 11-12`,tone,2);
      return `<g opacity="${selected?1:.36}">` +
        rect(x,y,110,68,selected?panel:bg,9,selected?tone:line) +
        label(x+33,y+27,"A-"+String(n+1).padStart(2,"0"),"number") + mark +
        repeat(21,k=>rect(x+12+k*4,y+39,1+(k+n*3)%3,16,blank?sub:ink,0,"none",blank?.24:.8)) + "</g>";
    });
    return [cabinet,[t("12 expected assets.","١٢ أصلًا متوقعًا."),t("3 awaiting a scan.","٣ أصول بانتظار المسح."),t("2 location mismatches.","أصلان في موقعين مختلفين.")][i],
      [t("Seven matched, two appeared elsewhere and three have no observation.","تطابقت سبعة أصول وظهر اثنان في موقع آخر ولم تُسجّل ملاحظة لثلاثة."),
       t("Check A-03, A-06 and A-09 before reporting any item missing.","تحقّق من A-03 وA-06 وA-09 قبل تسجيل أي منها كمفقود."),
       t("Compare the observed and assigned sites for A-04 and A-11.","قارن الموقع الفعلي بالموقع المسجّل للأصلين A-04 وA-11.")][i]];
  }
  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
