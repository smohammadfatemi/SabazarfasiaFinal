(() => {
  "use strict";

  const normalizeDigits = value => String(value ?? "").replace(/[0-9\u06F0-\u06F9\u0660-\u0669]/g, c => {
    const n = c.charCodeAt(0);
    return n >= 0x06F0 && n <= 0x06F9 ? String(n - 0x06F0) :
      n >= 0x0660 && n <= 0x0669 ? String(n - 0x0660) : c;
  });

  const cleanText = value => normalizeDigits(value)
    .normalize("NFKC")
    .replace(/[\u064A\u0649]/g, "\u06CC")
    .replace(/[\u0643]/g, "\u06A9")
    .replace(/[\u200e\u200f\u202a-\u202e\u2066-\u2069]/g, "")
    .replace(/[\u200c\u200b]/g, "")
    .replace(/[\u066c\u060c]/g, ",")
    .replace(/\u066b/g, ".")
    .replace(/\s+/g, " ")
    .trim();

  const jalaliToJdn = (jy, jm, jd) => {
    const epbase = jy - (jy >= 0 ? 474 : 473);
    const epyear = 474 + ((epbase % 2820) + 2820) % 2820;
    const monthDays = jm <= 7 ? (jm - 1) * 31 : (jm - 1) * 30 + 6;
    return jd + monthDays + Math.floor((epyear * 682 - 110) / 2816) +
      (epyear - 1) * 365 + Math.floor(epbase / 2820) * 1029983 + 1948320;
  };

  const parseDate = value => {
    const s = cleanText(value);
    const m = s.match(/^(\d{1,4})[\/\-.](\d{1,2})[\/\-.](\d{1,4})(?:[ T]+(\d{1,2}):(\d{2})(?::(\d{2}))?)?$/);
    if (!m) return null;
    let year = Number(m[1]), month = Number(m[2]), day = Number(m[3]);
    if (year < 1000 && Number(m[3]) > 1000) {
      const first = year;
      year = Number(m[3]);
      day = first;
    }
    if (month < 1 || month > 12 || day < 1) return null;
    const timeParts = [Number(m[4] || 0), Number(m[5] || 0), Number(m[6] || 0)];
    if (timeParts[0] > 23 || timeParts[1] > 59 || timeParts[2] > 59) return null;
    const seconds = timeParts[0] * 3600 + timeParts[1] * 60 + timeParts[2];

    if (year >= 1000 && year < 1700) {
      const maxDay = month <= 6 ? 31 : month <= 11 ? 30 :
        (jalaliToJdn(year + 1, 1, 1) - jalaliToJdn(year, 1, 1) === 366 ? 30 : 29);
      if (day > maxDay) return null;
      return jalaliToJdn(year, month, day) * 86400 + seconds;
    }
    if (year >= 1700 && year <= 2500) {
      const dt = new Date(Date.UTC(year, month - 1, day));
      if (dt.getUTCFullYear() !== year || dt.getUTCMonth() !== month - 1 || dt.getUTCDate() !== day) return null;
      return Math.floor(dt.getTime() / 1000) + seconds;
    }
    return null;
  };

  const parseNumber = value => {
    let s = cleanText(value).replace(/[\s\u00a0]/g, "");
    if (!s || /^[-–—]+$/.test(s)) return null;
    const negative = /^\(.*\)$/.test(s);
    s = s.replace(/[()]/g, "").replace(/[%\u066a]/g, "").replace(/[,]/g, "");
    s = s.replace(/[^0-9+.-]/g, "");
    if (!/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)$/.test(s)) return null;
    const n = Number(s);
    return Number.isFinite(n) ? (negative ? -Math.abs(n) : n) : null;
  };

  const readCell = cell => {
    if (!cell) return "";
    const explicit = cell.dataset?.sortValue ?? cell.getAttribute?.("data-sort-value") ?? cell.getAttribute?.("data-value");
    if (explicit !== null && explicit !== undefined) return explicit;
    return cell.innerText ?? cell.textContent ?? "";
  };

  const valueFor = (cell, type) => {
    const raw = readCell(cell);
    const cleaned = cleanText(raw);
    if (!cleaned) return null;
    if (type === "date") return parseDate(cleaned);
    if (type === "number") return parseNumber(cleaned);
    if (type === "text") return cleaned;
    const date = parseDate(cleaned);
    if (date !== null) return date;
    const number = parseNumber(cleaned);
    return number !== null ? number : cleaned;
  };

  const inferType = (rows, index, explicit) => {
    if (["text", "number", "date"].includes(explicit)) return explicit;
    const values = rows.map(row => cleanText(readCell(cellAtColumn(row, index)))).filter(Boolean);
    if (!values.length) return "text";
    if (values.every(value => parseDate(value) !== null)) return "date";
    if (values.every(value => parseNumber(value) !== null)) return "number";
    return "text";
  };
  const collator = new Intl.Collator("fa", { numeric: true, sensitivity: "base", ignorePunctuation: false });
  const compareValues = (a, b, type = "text") => {
    const av = type === "auto" ? a : a;
    const bv = type === "auto" ? b : b;
    if (av === null && bv === null) return 0;
    if (av === null) return 1;
    if (bv === null) return -1;
    return type === "text" ? collator.compare(String(av), String(bv)) : av - bv;
  };

  function cellAtColumn(row, columnIndex) {
    if (!row) return null;
    let cursor = 0;
    for (const cell of [...row.cells]) {
      const span = Math.max(1, Number(cell.colSpan) || 1);
      if (columnIndex >= cursor && columnIndex < cursor + span) return cell;
      cursor += span;
    }
    return null;
  }

  const sortValues = (values, type = "text", direction = "asc") =>
    values.map((value, index) => ({ value, index }))
      .sort((a, b) => {
        if (a.value === null && b.value !== null) return 1;
        if (b.value === null && a.value !== null) return -1;
        const result = compareValues(a.value, b.value, type);
        return (direction === "desc" ? -1 : 1) * result || a.index - b.index;
      })
      .map(item => item.index);

  const sortTable = (table, header, index) => {
    const bodies = [...table.tBodies];
    const allRows = bodies.flatMap(body => [...body.rows]).filter(row => !row.hasAttribute("data-sort-ignore"));
    if (allRows.length < 2) return;
    const explicit = header.dataset.sortType || table.dataset.sortType || "";
    const type = inferType(allRows, index, explicit);
    const next = header.getAttribute("aria-sort") === "ascending" ? "descending" : "ascending";
    const direction = next === "ascending" ? 1 : -1;

    for (const body of bodies) {
      const rows = [...body.rows].filter(row => !row.hasAttribute("data-sort-ignore"));
      const sorted = rows.map((row, originalIndex) => ({ row, originalIndex, value: valueFor(cellAtColumn(row, index), type) }))
        .sort((a, b) => {
          if (a.value === null && b.value !== null) return 1;
          if (b.value === null && a.value !== null) return -1;
          const result = compareValues(a.value, b.value, type);
          return direction * result || a.originalIndex - b.originalIndex;
        }).map(x => x.row);
      let offset = 0;
      const replacement = [...body.rows].map(row =>
        row.hasAttribute("data-sort-ignore") ? row : sorted[offset++]);
      replacement.forEach(row => body.appendChild(row));
    }
    updateRowNumbers(table);

    table.querySelectorAll("thead th[aria-sort]").forEach(th => th.setAttribute("aria-sort", "none"));
    header.setAttribute("aria-sort", next);
  };

  const updateRowNumbers = table => {
    table.querySelectorAll("tbody").forEach(body => {
      [...body.rows].forEach((row, index) => {
        const cell = row.cells[0];
        if (cell?.classList.contains("row-number-cell")) cell.textContent = String(index + 1);
      });
    });
  };

  const ensureRowNumbers = table => {
    if (table.dataset.rowNumbersReady === "true" || table.matches("[data-no-row-numbers]")) return;
    if (!table.matches(".data-table,.table")) return;
    const headerRows = table.tHead ? [...table.tHead.rows] : [];
    if (!headerRows.length) return;
    const header = headerRows[headerRows.length - 1];
    if ([...header.cells].some(cell => /^(ردیف|شماره ردیف|#)$/i.test((cell.textContent || "").trim()))) {
      table.dataset.rowNumbersReady = "true"; return;
    }
    if ([...header.cells].some(cell => cell.colSpan > 1 || cell.rowSpan > 1)) return;
    const th = document.createElement("th");
    th.textContent = "ردیف"; th.scope = "col"; th.dataset.sortIgnore = "";
    th.className = "row-number-cell"; th.setAttribute("aria-label", "شماره ردیف");
    header.insertBefore(th, header.firstChild);
    [...table.tBodies].forEach(body => [...body.rows].forEach((row, index) => {
      const td = document.createElement("td");
      td.textContent = String(index + 1); td.dataset.sortIgnore = ""; td.className = "row-number-cell";
      row.insertBefore(td, row.firstChild);
    }));
    table.dataset.rowNumbersReady = "true";
  };

  const initializeTable = table => {
    if (table.matches?.("[data-no-sort]")) return;
    ensureRowNumbers(table);
    updateRowNumbers(table);
    const headerRows = table.tHead ? [...table.tHead.rows] : [];
    if (!headerRows.length) return;
    const headerRow = headerRows[headerRows.length - 1];
    let columnIndex = 0;
    [...headerRow.cells].forEach(header => {
      const index = columnIndex;
      columnIndex += Math.max(1, Number(header.colSpan) || 1);
      if (header.tagName !== "TH" || header.hasAttribute("data-sort-ignore") || header.colSpan > 1) return;
      if (header.dataset.sortReady === "true") return;
      header.dataset.sortReady = "true";
      header.tabIndex = 0;
      header.setAttribute("aria-sort", "none");
      header.setAttribute("title", "Sort by this column");
      header.classList.add("sortable-column");
      const activate = () => sortTable(table, header, index);
      header.addEventListener("click", activate);
      header.addEventListener("keydown", event => {
        if (event.key === "Enter" || event.key === " ") { event.preventDefault(); activate(); }
      });
    });
  };

  const initialize = (root = document) => {
    if (root.matches?.("table")) initializeTable(root);
    root.querySelectorAll?.("table:not([data-no-sort])").forEach(initializeTable);
  };

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", () => initialize(), { once: true });
  } else {
    initialize();
  }

  if (typeof MutationObserver !== "undefined" && document.documentElement) {
    let queued = false;
    const observer = new MutationObserver(records => {
      if (!records.some(record => [...record.addedNodes].some(node =>
        node.nodeType === 1 && (node.matches?.("table, thead, tr") || node.querySelector?.("table"))))) return;
      if (queued) return;
      queued = true;
      queueMicrotask(() => { queued = false; initialize(); });
    });
    observer.observe(document.documentElement, { childList: true, subtree: true });
  }

  window.SabaTableSort = Object.freeze({ initialize, parseDate, parseNumber, cleanText, sortValues });
})();