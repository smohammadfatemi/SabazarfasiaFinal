(() => {
    const lines = document.getElementById('quotation-lines');
    const template = document.getElementById('quotation-line-template');
    const addButton = document.getElementById('add-quotation-line');
    if (!lines || !template || !addButton) return;

    addButton.addEventListener('click', () => {
        const index = Number.parseInt(lines.dataset.nextIndex || '1', 10);
        lines.dataset.nextIndex = String(index + 1);
        const wrapper = document.createElement('div');
        wrapper.innerHTML = template.innerHTML.replaceAll('__index__', String(index)).trim();
        const row = wrapper.firstElementChild;
        if (row) lines.appendChild(row);
    });

    lines.addEventListener('click', event => {
        const remove = event.target.closest('[data-remove-line]');
        if (remove) remove.closest('.quotation-line')?.remove();
    });

    const timers = new WeakMap();
    lines.addEventListener('input', event => {
        const input = event.target.closest('[data-product-search]');
        if (!input) return;
        const row = input.closest('.quotation-line');
        const results = row?.querySelector('[data-product-results]');
        if (!row || !results) return;
        const term = input.value.trim();
        if (timers.has(input)) clearTimeout(timers.get(input));
        if (term.length < 2) {
            results.replaceChildren();
            return;
        }
        timers.set(input, setTimeout(async () => {
            try {
                const url = new URL(input.dataset.searchUrl, window.location.origin);
                url.searchParams.set('term', term);
                const response = await fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } });
                if (!response.ok) return;
                const items = await response.json();
                if (input.value.trim() !== term) return;
                results.replaceChildren();
                for (const item of items) {
                    const option = document.createElement('button');
                    option.type = 'button';
                    option.className = 'product-search-option';
                    option.dataset.name = item.name ?? '';
                    option.dataset.sku = item.sku ?? '';
                    option.dataset.unit = item.unit ?? 'عدد';
                    option.textContent = [item.name, item.sku, item.unit].filter(Boolean).join(' · ');
                    results.appendChild(option);
                }
            } catch {
                results.replaceChildren();
            }
        }, 220));
    });

    lines.addEventListener('click', event => {
        const option = event.target.closest('.product-search-option');
        if (!option) return;
        const row = option.closest('.quotation-line');
        if (!row) return;
        const name = row.querySelector('[data-product-search]');
        const code = row.querySelector('[data-product-code]');
        const unit = row.querySelector('[data-product-unit]');
        if (name) name.value = option.dataset.name ?? '';
        if (code) code.value = option.dataset.sku ?? '';
        if (unit) unit.value = option.dataset.unit || 'عدد';
        row.querySelector('[data-product-results]')?.replaceChildren();
    });
})();