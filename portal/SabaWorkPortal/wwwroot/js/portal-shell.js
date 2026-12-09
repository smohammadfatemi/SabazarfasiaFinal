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
})();
