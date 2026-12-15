(() => {
  const selectors = 'table.data-table, table.personnel-table, table.audited-table';
  const addRowNumbers = (root = document) => {
    root.querySelectorAll(selectors).forEach(table => {
      if (table.dataset.rowNumbers === 'false' || table.dataset.rowNumbersApplied === 'true') return;
      const headRow = table.tHead?.rows?.[0];
      if (!headRow) return;
      const firstHeader = headRow.cells[0]?.textContent?.trim() ?? '';
      if (firstHeader === 'ردیف' || firstHeader === '#') { table.dataset.rowNumbersApplied = 'true'; return; }
      const th = document.createElement('th'); th.className = 'table-row-index'; th.scope = 'col'; th.textContent = 'ردیف';
      headRow.insertBefore(th, headRow.firstChild);
      Array.from(table.tBodies).forEach(body => Array.from(body.rows).forEach(row => {
        if (row.querySelector('.empty-state')) row.dataset.noRowNumber = 'true';
        const cell = document.createElement('td'); cell.className = 'table-row-index'; cell.setAttribute('aria-label', 'شماره ردیف');
        const firstCell = row.cells[0]; if (firstCell && Number(firstCell.colSpan) > 1) firstCell.colSpan += 1;
        row.insertBefore(cell, row.firstChild);
      }));
      table.dataset.rowNumbersApplied = 'true';
    });
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', () => addRowNumbers());
  else addRowNumbers();
})();