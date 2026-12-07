document.addEventListener("DOMContentLoaded", () => {
    const container = document.getElementById("quotation-lines");
    const template = document.getElementById("quotation-line-template");
    const addButton = document.getElementById("add-quotation-line");
    if (!container || !template || !addButton) return;

    addButton.addEventListener("click", () => {
        const index = Number(container.dataset.nextIndex || "1");
        const row = template.content.cloneNode(true);
        row.querySelectorAll("[name]").forEach(input => {
            input.name = input.name.replace(/__index__/g, String(index));
        });
        container.dataset.nextIndex = String(index + 1);
        container.appendChild(row);
    });

    container.addEventListener("click", event => {
        const target = event.target;
        if (!(target instanceof Element)) return;
        const button = target.closest("[data-remove-line]");
        if (button) button.closest(".quotation-line")?.remove();
    });
});