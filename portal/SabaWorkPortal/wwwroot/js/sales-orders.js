(() => {
    const lines = document.getElementById('sales-order-lines');
    const template = document.getElementById('sales-order-line-template');
    const add = document.getElementById('add-sales-order-line');
    if (!lines || !template || !add) return;
    add.addEventListener('click', () => {
        const index = Number.parseInt(lines.dataset.nextIndex || '1', 10);
        lines.dataset.nextIndex = String(index + 1);
        const wrapper = document.createElement('div');
        wrapper.innerHTML = template.innerHTML.replaceAll('__index__', String(index)).trim();
        if (wrapper.firstElementChild) lines.appendChild(wrapper.firstElementChild);
    });
    lines.addEventListener('click', e => {
        const remove = e.target.closest('[data-remove-line]');
        if (remove) remove.closest('.quotation-line')?.remove();
        const option = e.target.closest('.product-search-option');
        if (!option) return;
        const row = option.closest('.quotation-line');
        if (!row) return;
        const name = row.querySelector('[data-product-search]');
        const id = row.querySelector('[data-product-id]');
        const code = row.querySelector('[data-product-code]');
        const unit = row.querySelector('[data-product-unit]');
        if (name) name.value = option.dataset.name || '';
        if (id) id.value = option.dataset.id || '';
        if (code) code.value = option.dataset.sku || '';
        if (unit) unit.value = option.dataset.unit || 'عدد';
        row.querySelector('[data-product-results]')?.replaceChildren();
    });
    const timers = new WeakMap();
    lines.addEventListener('input', e => {
        const input = e.target.closest('[data-product-search]');
        if (!input) return;
        const row = input.closest('.quotation-line');
        const results = row?.querySelector('[data-product-results]');
        if (!row || !results) return;
        const term = input.value.trim();
        const id = row.querySelector('[data-product-id]');
        if (id) id.value = '';
        if (timers.has(input)) clearTimeout(timers.get(input));
        if (term.length < 2) { results.replaceChildren(); return; }
        timers.set(input, setTimeout(async () => {
            try {
                const url = new URL(input.dataset.searchUrl, window.location.origin);
                url.searchParams.set('term', term);
                const response = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
                if (!response.ok) return;
                const items = await response.json();
                if (input.value.trim() !== term) return;
                results.replaceChildren();
                for (const item of items) {
                    const button = document.createElement('button');
                    button.type = 'button';
                    button.className = 'product-search-option';
                    button.dataset.id = item.id;
                    button.dataset.name = item.name || '';
                    button.dataset.sku = item.sku || '';
                    button.dataset.unit = item.unit || 'عدد';
                    button.textContent = [item.name, item.sku, item.unit].filter(Boolean).join(' · ');
                    results.appendChild(button);
                }
            } catch { results.replaceChildren(); }
        }, 200));
    });
})();