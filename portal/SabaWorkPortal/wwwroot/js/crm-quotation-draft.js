(() => {
    const lines = document.getElementById("draft-quotation-lines");
    const lineTemplate = document.getElementById("draft-quotation-line-template");
    const specTemplate = document.getElementById("draft-quotation-spec-template");
    const addLineButton = document.getElementById("add-draft-quotation-line");

    if (!lines || !lineTemplate || !specTemplate || !addLineButton) return;

    let nextLineIndex = Number(lines.dataset.nextLineIndex || "0");

    addLineButton.addEventListener("click", () => {
        const markup = lineTemplate.innerHTML.replace(/__line__/g, String(nextLineIndex));
        lines.insertAdjacentHTML("beforeend", markup);
        nextLineIndex += 1;
    });

    lines.addEventListener("click", event => {
        if (!(event.target instanceof Element)) return;
        const removeLine = event.target.closest("[data-remove-draft-line]");
        if (removeLine) {
            removeLine.closest(".draft-quotation-line")?.remove();
            return;
        }

        const removeSpec = event.target.closest("[data-remove-draft-spec]");
        if (removeSpec) {
            removeSpec.closest(".draft-quotation-spec")?.remove();
            return;
        }

        const addSpec = event.target.closest("[data-add-draft-spec]");
        if (!addSpec) return;
        const line = addSpec.closest(".draft-quotation-line");
        const list = line?.querySelector(".draft-spec-list");
        if (!line || !list) return;

        const lineIndex = line.dataset.lineIndex;
        const specIndex = Number(line.dataset.nextSpecIndex || "0");
        const markup = specTemplate.innerHTML
            .replace(/__line__/g, String(lineIndex))
            .replace(/__spec__/g, String(specIndex));
        list.insertAdjacentHTML("beforeend", markup);
        line.dataset.nextSpecIndex = String(specIndex + 1);
    });
})();
