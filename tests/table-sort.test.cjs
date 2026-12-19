const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const source = fs.readFileSync("portal/SabaWorkPortal/wwwroot/js/table-sort.js", "utf8");
const document = { readyState: "complete", documentElement: null, querySelectorAll: () => [], addEventListener: () => {} };
const window = {};
vm.runInNewContext(source, { document, window, Date, Map, Set, Number, String, Math, Object, RegExp, Intl, MutationObserver: undefined, queueMicrotask });
const sort = window.SabaTableSort;

test("Persian and Arabic digits and grouped amounts parse correctly", () => {
  assert.equal(sort.parseNumber("۱٬۲۳۴٫۵"), 1234.5);
  assert.equal(sort.parseNumber("١٢٣"), 123);
  assert.equal(sort.parseNumber("(۲۵۰)"), -250);
  assert.equal(sort.parseNumber("—"), null);
});

test("Jalali dates sort chronologically and reject impossible dates", () => {
  assert.ok(sort.parseDate("۱۴۰۵/۰۷/۰۱") > sort.parseDate("۱۴۰۵/۰۶/۳۱"));
  assert.ok(sort.parseDate("1405/07/01") > sort.parseDate("1405/06/31"));
  assert.equal(sort.parseDate("1405/07/31"), null);
});

test("Gregorian ISO, slash dates and times parse consistently", () => {
  assert.ok(sort.parseDate("2026-12-12") > sort.parseDate("2026-12-11"));
  assert.equal(sort.parseDate("2026/12/12"), sort.parseDate("2026-12-12"));
  assert.ok(sort.parseDate("2026-12-12 12:30") > sort.parseDate("2026-12-12 09:30"));
});

test("invalid or empty values are not coerced into zero", () => {
  assert.equal(sort.parseNumber("not a number"), null);
  assert.equal(sort.parseDate("not a date"), null);
  assert.equal(sort.cleanText("  يک‌نام  "), "یکنام");
});

test("Persian names sort alphabetically and keep equal names stable", () => {
  const values = ["زهرا", "احمد", "علی", "احمد", null];
  assert.deepEqual(sort.sortValues(values, "text", "asc"), [1, 3, 0, 2, 4]);
});

test("numeric and date sort keep blanks last in both directions", () => {
  assert.deepEqual(sort.sortValues([10, null, 2, 1], "number", "asc"), [3, 2, 0, 1]);
  assert.deepEqual(sort.sortValues([10, null, 2, 1], "number", "desc"), [0, 2, 3, 1]);
  const dates = [sort.parseDate("1405/02/01"), null, sort.parseDate("1405/01/01")];
  assert.deepEqual(sort.sortValues(dates, "date", "asc"), [2, 0, 1]);
});

class Cell {
  constructor(tagName, text) {
    this.tagName = tagName;
    this.textContent = text;
    this.innerText = text;
    this.dataset = {};
    this.colSpan = 1;
    this.attributes = new Map();
    this.listeners = {};
    this.classList = { add: () => {} };
  }
  addEventListener(name, fn) { this.listeners[name] = fn; }
  setAttribute(name, value) { this.attributes.set(name, String(value)); }
  getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; }
  hasAttribute(name) { return this.attributes.has(name); }
}
class Row {
  constructor(values) { this.cells = values.map(v => new Cell("TD", v)); this.attributes = new Map(); }
  hasAttribute(name) { return this.attributes.has(name); }
}
class Body {
  constructor(rows) { this.rows = rows; }
  appendChild(row) {
    const current = this.rows.indexOf(row);
    if (current >= 0) this.rows.splice(current, 1);
    this.rows.push(row);
  }
}
class Table {
  constructor(headers, rows) {
    this.tHead = { rows: [{ cells: headers.map(v => new Cell("TH", v)) }] };
    this.tBodies = [new Body(rows.map(values => new Row(values)))];
    this.dataset = {};
  }
  matches(selector) { return selector === "table"; }
  querySelectorAll(selector) {
    return selector === "table:not([data-no-sort])" ? [] :
      selector === "thead th[aria-sort]" ? this.tHead.rows.flatMap(r => r.cells).filter(c => c.hasAttribute("aria-sort")) : [];
  }
}

test("clicking a real table header sorts rows by Persian name and toggles direction", () => {
  const table = new Table(["نام", "کد"], [["زهرا", "3"], ["احمد", "2"], ["علی", "1"]]);
  sort.initialize(table);
  const nameHeader = table.tHead.rows[0].cells[0];
  assert.equal(nameHeader.getAttribute("aria-sort"), "none");
  nameHeader.listeners.click();
  assert.deepEqual(table.tBodies[0].rows.map(row => row.cells[0].textContent), ["احمد", "زهرا", "علی"]);
  assert.equal(nameHeader.getAttribute("aria-sort"), "ascending");
  nameHeader.listeners.click();
  assert.deepEqual(table.tBodies[0].rows.map(row => row.cells[0].textContent), ["علی", "زهرا", "احمد"]);
  assert.equal(nameHeader.getAttribute("aria-sort"), "descending");
});

test("ignored rows retain their original positions while other rows sort", () => {
  const table = new Table(["Name"], [["Zed"], ["Pinned"], ["Amy"]]);
  const pinned = table.tBodies[0].rows[1];
  pinned.attributes.set("data-sort-ignore", "");
  sort.initialize(table);
  table.tHead.rows[0].cells[0].listeners.click();
  assert.deepEqual(table.tBodies[0].rows.map(row => row.cells[0].textContent), ["Amy", "Pinned", "Zed"]);
  assert.equal(table.tBodies[0].rows[1], pinned);
});
