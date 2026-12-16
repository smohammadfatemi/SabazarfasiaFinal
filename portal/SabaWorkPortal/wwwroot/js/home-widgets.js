(()=> {
  "use strict";
  const root = document.querySelector(".portal-home");
  if (!root) return;
  const grid = root.querySelector(".home-utility-grid");
  if (!grid) return;

  const isEnglish = (document.documentElement.lang || "").toLowerCase().startsWith("en");
  const labels = isEnglish
    ? { weather: "Weather", fx: "Exchange rates", promotion: "Promotions", motivation: "Daily quote", workspace: "Workspace overview" }
    : { weather: "آب‌وهوا", fx: "نرخ ارز", promotion: "تبلیغات", motivation: "جمله روز", workspace: "معرفی محیط کاری" };
  const hideText = isEnglish ? "Hide widget" : "پنهان‌کردن ابزارک";
  const storageKey = "saba-home-widgets-v1";

  let preferences = {};
  try {
    preferences = JSON.parse(localStorage.getItem(storageKey) || "{}") || {};
  } catch {
    preferences = {};
  }

  const wrap = document.createElement("div");
  wrap.className = "home-widget-manager-wrap";

  const manager = document.createElement("div");
  manager.className = "home-widget-manager";

  const toggle = document.createElement("button");
  toggle.type = "button";
  toggle.textContent = isEnglish ? "⚙ Manage widgets" : "⚙ مدیریت ابزارک‌ها";
  toggle.setAttribute("aria-expanded", "false");
  toggle.setAttribute("aria-controls", "home-widget-manager-panel");

  const panel = document.createElement("div");
  panel.className = "home-widget-manager-panel";
  panel.id = "home-widget-manager-panel";
  panel.hidden = true;

  manager.append(toggle);
  wrap.append(manager, panel);

  // Widget preferences belong to the global toolbar, not to the fixed-height
  // homepage grid. Inserting a fifth grid child shifts every row and clips the
  // homepage footer/widgets at common desktop viewport heights.
  const toolbar = document.querySelector(".topbar-tools");
  if (toolbar) {
    toolbar.append(wrap);
  } else {
    const hero = root.querySelector(".portal-home-hero");
    if (hero) hero.append(wrap);
    else root.prepend(wrap);
  }

  toggle.addEventListener("click", () => {
    panel.hidden = !panel.hidden;
    toggle.setAttribute("aria-expanded", String(!panel.hidden));
  });

  const widgets = [...root.querySelectorAll("[data-home-widget]")];
  const persist = () => {
    try {
      localStorage.setItem(storageKey, JSON.stringify(preferences));
    } catch {
      // The control remains functional for this page view if storage is unavailable.
    }
  };

  for (const widget of widgets) {
    const id = widget.dataset.homeWidget;
    if (!id) continue;

    const labelText = labels[id] || id;
    const checkbox = document.createElement("input");
    checkbox.type = "checkbox";
    checkbox.checked = preferences[id] !== false;

    const item = document.createElement("label");
    item.append(checkbox, document.createTextNode(labelText));
    panel.append(item);

    const syncVisibility = () => {
      widget.hidden = !checkbox.checked;
      if (id === "workspace") {
        const section = widget.closest(".portal-home-public");
        if (section) {
          // Keep the sign-in action available on the public landing page, but
          // collapse the otherwise-empty workspace band for signed-in users.
          const hasCompanionAction = !!section.querySelector(":scope > a, :scope > button");
          section.hidden = !checkbox.checked && !hasCompanionAction;
        }
      }
    };
    const applyVisibility = () => {
      preferences[id] = checkbox.checked;
      syncVisibility();
      persist();
    };
    checkbox.addEventListener("change", applyVisibility);
    syncVisibility();

    if (id !== "motivation" && id !== "workspace") {
      const hide = document.createElement("button");
      hide.type = "button";
      hide.className = "home-widget-hide";
      hide.textContent = "×";
      hide.title = hideText;
      hide.setAttribute("aria-label", hideText + ": " + labelText);
      hide.addEventListener("click", () => {
        checkbox.checked = false;
        applyVisibility();
      });
      const heading = widget.querySelector(".home-widget-heading,.promo-showcase-heading,.promo-empty-state");
      (heading || widget).append(hide);
    }
  }
})();