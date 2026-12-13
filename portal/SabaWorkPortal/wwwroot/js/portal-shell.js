(() => {
  const themes = ["orange", "blue", "green"];
  const applyTheme = (theme) => {
    const selected = themes.includes(theme) ? theme : "orange";
    document.body.dataset.theme = selected;
    document.querySelectorAll("[data-theme-choice]").forEach((button) => {
      button.setAttribute("aria-pressed", String(button.dataset.themeChoice === selected));
    });
  };
  let savedTheme = "orange";
  try { savedTheme = localStorage.getItem("saba-portal-theme") || "orange"; } catch {}
  document.addEventListener("DOMContentLoaded", () => {
    applyTheme(savedTheme);
    document.querySelectorAll("[data-theme-choice]").forEach((button) => {
      button.addEventListener("click", () => {
        const theme = button.dataset.themeChoice;
        applyTheme(theme);
        try { localStorage.setItem("saba-portal-theme", theme); } catch {}
      });
    });

    const dashboardGrid = document.querySelector(".portal-module-grid");
    const dashboardLayoutButton = document.querySelector("[data-dashboard-layout-open]");
    if (dashboardGrid && dashboardLayoutButton) {
      const cards = () => [...dashboardGrid.querySelectorAll(".portal-module-card")];
      const userKey = document.body.dataset.dashboardUser || "anonymous";
      const storageKey = "saba-dashboard-layout:" + userKey;
      const readLayout = () => { try { return JSON.parse(localStorage.getItem(storageKey) || "{}"); } catch { return {}; } };
      const applyLayout = () => {
        const saved = readLayout();
        const hidden = new Set(saved.hidden || []);
        const order = saved.order || [];
        cards().forEach(card => { card.hidden = hidden.has(card.getAttribute("href")); });
        [...cards()].sort((a,b) => {
          const ai=order.indexOf(a.getAttribute("href")), bi=order.indexOf(b.getAttribute("href"));
          return (ai<0?999:ai)-(bi<0?999:bi);
        }).forEach(card => dashboardGrid.append(card));
      };
      applyLayout();
      dashboardLayoutButton.addEventListener("click", () => {
        const current = readLayout();
        const list = cards();
        const dialog = document.createElement("dialog");
        dialog.className = "dashboard-layout-dialog";
        const title = document.createElement("h2"); title.textContent = "چیدمان صفحه اصلی";
        const help = document.createElement("p"); help.textContent = "فقط بخش‌هایی نمایش داده می‌شوند که دسترسی آن‌ها را دارید. می‌توانید نمایش و ترتیب آن‌ها را تغییر دهید.";
        const form = document.createElement("form"); form.method = "dialog";
        const rows = document.createElement("div"); rows.className = "dashboard-layout-list";
        list.forEach((card,index) => {
          const row = document.createElement("div"); row.className = "dashboard-layout-row";
          const label = document.createElement("label");
          const check = document.createElement("input"); check.type = "checkbox"; check.checked = !new Set(current.hidden || []).has(card.getAttribute("href"));
          check.dataset.cardHref = card.getAttribute("href");
          const name = document.createElement("span"); name.textContent = card.querySelector("strong")?.textContent || card.getAttribute("href");
          label.append(check,name); row.append(label);
          const up = document.createElement("button"); up.type="button"; up.textContent="↑"; up.disabled=index===0;
          up.addEventListener("click",()=>{const prev=row.previousElementSibling;if(prev) rows.insertBefore(row,prev);});
          const down = document.createElement("button"); down.type="button"; down.textContent="↓"; down.disabled=index===list.length-1;
          down.addEventListener("click",()=>{const next=row.nextElementSibling;if(next) rows.insertBefore(next,row);});
          row.append(up,down); rows.append(row);
        });
        const actions = document.createElement("div"); actions.className="dashboard-layout-actions";
        const save = document.createElement("button"); save.type="button"; save.className="btn primary"; save.textContent="ذخیره چیدمان";
        save.addEventListener("click",()=>{const ordered=[...rows.querySelectorAll(".dashboard-layout-row")];const hidden=ordered.filter(r=>!r.querySelector("input").checked).map(r=>r.querySelector("input").dataset.cardHref);const order=ordered.map(r=>r.querySelector("input").dataset.cardHref);try{localStorage.setItem(storageKey,JSON.stringify({hidden,order}));}catch{} applyLayout();dialog.close();dialog.remove();});
        const reset = document.createElement("button"); reset.type="button"; reset.className="btn secondary"; reset.textContent="بازگشت به چیدمان پیش‌فرض";
        reset.addEventListener("click",()=>{try{localStorage.removeItem(storageKey);}catch{}cards().forEach(card=>card.hidden=false);dialog.close();dialog.remove();});
        const cancel = document.createElement("button"); cancel.type="button"; cancel.className="btn secondary"; cancel.textContent="انصراف"; cancel.addEventListener("click",()=>{dialog.close();dialog.remove();});
        actions.append(save,reset,cancel); form.append(rows,actions); dialog.append(title,help,form); document.body.append(dialog); dialog.showModal();
      });
    }

    // Normalize numeric input across Persian and Arabic keyboards, and keep
    // person-name fields free of digits and punctuation.
    const toAsciiDigits = (value) => value
      .replace(/[\u06F0-\u06F9]/g, (digit) => String(digit.charCodeAt(0) - 0x06F0))
      .replace(/[\u0660-\u0669]/g, (digit) => String(digit.charCodeAt(0) - 0x0660));
    document.querySelectorAll("input:not([data-input-kind])").forEach((input) => {
      if (input.type === "tel") { input.dataset.inputKind = "digits"; input.inputMode = "numeric"; return; }
      if (input.type === "number") {
        input.dataset.inputKind = input.step && input.step !== "1" ? "decimal" : "digits";
        input.inputMode = input.dataset.inputKind === "decimal" ? "decimal" : "numeric";
        return;
      }
      const fieldName = (input.name || input.id || "").replace(/[^a-z]/gi, "").toLowerCase();
      if (/(nationalcode|postalcode|zipcode|phone|phonenumber|sellerphone|mobile|extension|voipextension|port|count|quantity|days|hours|year|month|minute|bankaccount|manualcallernumber|manualcallednumber|phoneverificationcode)$/.test(fieldName)) {
        input.dataset.inputKind = "digits";
        input.inputMode = "numeric";
      } else if (/(amount|price|weight|height|percent|progress|rate|tax|requesteddays)$/.test(fieldName)) {
        input.dataset.inputKind = "decimal";
        input.inputMode = "decimal";
      } else if (/(firstname|lastname|fathername|accountholder|currencycode|reportcurrency|newuserdisplayname)$/.test(fieldName)) {
        input.dataset.inputKind = "letters";
      }
    });
    document.addEventListener("input", (event) => {
      const input = event.target;
      if (!(input instanceof HTMLInputElement)) return;
      const kind = input.dataset.inputKind;
      if (kind === "digits") input.value = toAsciiDigits(input.value).replace(/[^0-9]/g, "");
      if (kind === "decimal") {
        const normalized = toAsciiDigits(input.value).replace(/,/g, ".");
        const parts = normalized.replace(/[^0-9.]/g, "").split(".");
        input.value = parts.length > 1 ? parts.shift() + "." + parts.join("") : parts[0];
      }
      if (kind === "letters") input.value = input.value.replace(/[^\p{L}\p{M}\s\u200c'-]/gu, "");
    });
    // Exclusive accordion: exactly one sidebar group can be expanded.
    // Intercept the summary click and control the native details state ourselves;
    // this avoids delayed/coalesced toggle events reopening another group.
    const domainGroups = [...document.querySelectorAll(".sidebar-nav details.nav-group")];
    const currentGroup = domainGroups.find(group => group.querySelector(".side-link.active"));
    domainGroups.forEach(group => {
      group.open = group === currentGroup;
      const summary = group.querySelector(":scope > summary");
      if (!summary) return;
      summary.addEventListener("click", event => {
        event.preventDefault();
        const shouldOpen = !group.open;
        domainGroups.forEach(other => { other.open = false; });
        if (shouldOpen) group.open = true;
      });
    });
    const sidebarToggles = [...document.querySelectorAll("[data-sidebar-toggle]")];
    const setSidebarOpen = (isOpen) => {
      document.body.classList.toggle("sidebar-open", isOpen);
      sidebarToggles.forEach((button) => button.setAttribute("aria-expanded", String(isOpen)));
    };
    sidebarToggles.forEach((button) => {
      button.addEventListener("click", () => setSidebarOpen(!document.body.classList.contains("sidebar-open")));
    });
    document.querySelectorAll(".sidebar-nav a").forEach((link) => {
      link.addEventListener("click", () => setSidebarOpen(false));
    });
    document.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && document.body.classList.contains("sidebar-open")) {
        setSidebarOpen(false);
      }
    });
    document.querySelectorAll("[data-utc-time]").forEach((element) => {
      const timestamp = new Date(element.dataset.utcTime);
      if (Number.isNaN(timestamp.getTime())) return;
      const formatted = new Intl.DateTimeFormat("fa-IR", {
        year: "numeric", month: "2-digit", day: "2-digit",
        hour: "2-digit", minute: "2-digit"
      }).format(timestamp);
      const status = element.querySelector(".message-read-status");
      element.textContent = formatted;
      if (status) element.append(" ", status);
      element.dateTime = timestamp.toISOString();
    });
    document.querySelectorAll("[data-local-day-report]").forEach((link) => {
      try {
        const url = new URL(link.href, window.location.href);
        url.searchParams.set("TimeZoneOffsetMinutes", String(new Date().getTimezoneOffset()));
        link.href = url.toString();
      } catch {}
    });
    document.querySelectorAll("form[data-local-time-form]").forEach((form) => {
      form.addEventListener("submit", () => {
        const offset = form.querySelector('input[name="ReminderOffsetMinutes"]');
        const reminder = form.querySelector('input[name="ReminderLocal"]');
        const selectedLocalDate = reminder && reminder.value ? new Date(reminder.value) : new Date();
        if (offset && !Number.isNaN(selectedLocalDate.getTime())) {
          offset.value = String(selectedLocalDate.getTimezoneOffset());
        }
      });
    });
    const clock = document.querySelector("[data-live-clock]");
    const clockDate = document.querySelector("[data-live-date]");
    if (clock || clockDate) {
      const updateClock = () => {
        const now = new Date();
        if (clock) clock.textContent = new Intl.DateTimeFormat("fa-IR", { hour: "2-digit", minute: "2-digit", second: "2-digit" }).format(now);
        if (clockDate) clockDate.textContent = new Intl.DateTimeFormat("fa-IR", { year: "numeric", month: "long", day: "numeric" }).format(now);
      };
      updateClock();
      window.setInterval(updateClock, 1000);
    }
  });
  // Backward-compatible loader: older deployed Razor layouts may not yet include
  // the sorter references. New layouts already include them and are not duplicated.
  if (!document.querySelector('link[href*="/css/table-sort.css"]')) {
    const sortCss = document.createElement("link");
    sortCss.rel = "stylesheet";
    sortCss.href = "/css/table-sort.css?v=20261212.5";
    sortCss.dataset.sabaTableSort = "true";
    document.head.appendChild(sortCss);
  }
  if (!document.querySelector('script[src*="/js/table-sort.js"]')) {
    const sortScript = document.createElement("script");
    sortScript.src = "/js/table-sort.js?v=20261212.5";
    sortScript.defer = true;
    document.head.appendChild(sortScript);
  }
})();
