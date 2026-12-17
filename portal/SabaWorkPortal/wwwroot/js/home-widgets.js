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
  wrap.append(manager);

  // Keep widget administration in the global toolbar. It is a workspace
  // control, not a content card, and must never push the home grid downward.
  const toolbar = document.querySelector(".topbar-tools");
  const homeCopy = root.querySelector(".portal-home-copy");
  if (toolbar) {
    wrap.classList.add("home-widget-manager-toolbar");
    toolbar.append(wrap);
  } else if (homeCopy) {
    wrap.classList.add("home-widget-manager-home");
    homeCopy.append(wrap);
  } else {
    root.insertBefore(wrap, grid);
  }
  // The panel is viewport-anchored and positioned against the toolbar button.
  document.body.append(panel);

  toggle.addEventListener("click", () => {
    const opening = panel.hidden;
    panel.hidden = !opening;
    toggle.setAttribute("aria-expanded", String(opening));
    if (opening) {
      const bounds = toggle.getBoundingClientRect();
      const margin = 12;
      const sidebar = document.querySelector("#portal-sidebar");
      const contentRight = sidebar
        ? Math.min(window.innerWidth - margin, sidebar.getBoundingClientRect().left - margin)
        : window.innerWidth - margin;
      const availableWidth = Math.max(250, contentRight - margin);
      const panelWidth = Math.min(620, availableWidth);
      panel.style.position = "fixed";
      panel.style.width = `${panelWidth}px`;
      const panelHeight = Math.min(panel.scrollHeight, window.innerHeight - margin * 2);
      // Keep the entire settings panel inside the page content, never over the
      // fixed right-hand navigation rail, even when the viewport is narrow.
      const panelRight = Math.min(bounds.right, contentRight);
      panel.style.left = `${Math.max(margin, panelRight - panelWidth)}px`;
      panel.style.top = `${Math.max(margin, Math.min(bounds.bottom + 7, window.innerHeight - panelHeight - margin))}px`;
    }
  });

  document.addEventListener("pointerdown", event => {
    if (!panel.hidden && !wrap.contains(event.target) && !panel.contains(event.target)) {
      panel.hidden = true;
      toggle.setAttribute("aria-expanded", "false");
    }
  });
  document.addEventListener("keydown", event => {
    if (event.key === "Escape" && !panel.hidden) {
      panel.hidden = true;
      toggle.setAttribute("aria-expanded", "false");
    }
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