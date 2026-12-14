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
  const layer = (name, content, delay = 0) =>
    `<g class="${name}" style="--wait:${delay}ms">${content}</g>`;
  const number = n => n.toLocaleString(ar ? "ar-OM" : "en", {useGrouping:false});
  const reduce = matchMedia("(prefers-reduced-motion: reduce)");

  const scenarios=[t("All labels","كل الملصقات"),t("Unscanned","لم تُمسح"),t("Wrong site","موقع مختلف")];
  const control={name:t("Scan A-03 at its assigned site","مسح A-03 في موقعه المسجّل")};
  function illustrate(i, scanned) {
    const missing=scanned?[5,8]:[2,5,8], moved=[3,10];
    const cabinet=repeat(12,n=>{
      const x=32+(n%4)*121, y=25+Math.floor(n/4)*80;
      const blank=missing.includes(n), mismatch=moved.includes(n);
      const selected=i===0||(i===1?blank:mismatch);
      const mark=blank?path(`M${x+75} ${y+21}h16`,sub,2):mismatch?
        path(`M${x+74} ${y+21}h17m-6-6 6 6 -6 6`,tone,2):
        path(`M${x+74} ${y+21}l6 6 11-12`,tone,2);
      return layer(selected?"appear":"",`<g opacity="${selected?1:.36}">`+
        rect(x,y,110,68,selected?panel:bg,9,selected?tone:line)+
        label(x+33,y+27,"A-"+String(n+1).padStart(2,"0"),"number")+mark+
        repeat(21,k=>rect(x+12+k*4,y+39,1+(k+n*3)%3,16,blank?sub:ink,0,"none",blank?.24:.8))+"</g>",n*32);
    });
    const beam=layer("scan",rect(28,28,479,2,tone,1));
    return [cabinet+beam,[t("12 expected assets.","١٢ أصلًا متوقعًا."),
      t(missing.length+" awaiting a scan.","بانتظار المسح "+number(missing.length)+"."),
      t("2 location mismatches.","أصلان في موقعين مختلفين.")][i],
      [t((10-missing.length)+" matched, 2 elsewhere, "+missing.length+" unscanned.",
        "تطابق "+number(10-missing.length)+" وظهر اثنان في موقع آخر وبقي "+number(missing.length)+" دون مسح."),
        scanned?t("A-03 matched. Check A-06 and A-09 next.","تطابق A-03. تحقّق من A-06 وA-09."):
          t("Check A-03, A-06 and A-09 before reporting any item missing.","تحقّق من A-03 وA-06 وA-09 قبل تسجيل أي منها كمفقود."),
        t("Compare the observed and assigned sites for A-04 and A-11.","قارن الموقع الفعلي بالموقع المسجّل للأصلين A-04 وA-11.")][i]];
  }

  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const controls = document.createElement("div");
  controls.className = "lab-controls";
  const caption = document.createElement("label");
  const input = document.createElement("input");
  const measure = document.createElement("bdi");
  measure.className = "setting";
  input.type = control.steps ? "range" : "checkbox";
  input.id = "lab-input";
  if (control.steps) {
    [input.min, input.max, input.step] = control.steps;
    input.value = control.initial;
  }
  caption.textContent = control.name;
  caption.htmlFor = input.id;
  const reset = document.createElement("button");
  reset.type = "button";
  reset.className = "restart";
  reset.title = t("Reset example", "إعادة ضبط المثال");
  reset.setAttribute("aria-label", reset.title);
  reset.innerHTML = '<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="2"><path d="M4 11a8 8 0 1 1 2 7M4 4v7h7"/></svg>';
  if (control.steps) controls.append(caption, input, measure, reset);
  else controls.append(input, caption, reset);
  choices.after(controls);

  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    b.addEventListener("keydown", event => {
      const forward = ar ? "ArrowLeft" : "ArrowRight";
      const backward = ar ? "ArrowRight" : "ArrowLeft";
      const key = event.key;
      if (![forward, backward, "Home", "End"].includes(key)) return;
      event.preventDefault();
      const next = key === "Home" ? 0 : key === "End" ? scenarios.length - 1 :
        (index + (key === forward ? 1 : -1) + scenarios.length) % scenarios.length;
      buttons[next].focus();
      select(next);
    });
    choices.append(b);
    return b;
  });

  let current = 1;
  function select(index, scrubbing = false) {
    current = index;
    const value = control.steps ? input.valueAsNumber : input.checked;
    if (control.steps) {
      const amount = control.describe(value);
      measure.textContent = amount;
      input.setAttribute("aria-valuetext", amount);
      input.style.setProperty("--fill", (value-input.min)/(input.max-input.min)*100+"%");
    }
    const [drawing, title, detail] = illustrate(index, value);
    const motion = !reduce.matches && !scrubbing;
    view.innerHTML = `<svg class="${motion ? "story" : ""}" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    if (motion) {
      for (const stroke of view.querySelectorAll(".draw path")) stroke.setAttribute("pathLength", "1");
    }
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  reset.addEventListener("click", () => {
    if (control.steps) input.value = control.initial;
    else input.checked = false;
    select(1);
  });
  input.addEventListener("input", () => select(current, !!control.steps));
  select(1);
  lab.hidden = false;
  const demo = document.querySelector("[data-demo]");
  demo.href = "#example";
  demo.addEventListener("click", event => {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    requestAnimationFrame(() => buttons[current].focus({preventScroll:true}));
  });
})();
