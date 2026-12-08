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
