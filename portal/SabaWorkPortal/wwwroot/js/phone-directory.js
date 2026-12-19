document.addEventListener("click", async event => {
    const button = event.target.closest("[data-copy-contact]");
    if (!button) return;
    const value = button.getAttribute("data-copy-contact") || "";
    try {
        await navigator.clipboard.writeText(value);
        const old = button.textContent;
        button.textContent = "کپی شد";
        button.classList.add("copied");
        window.setTimeout(() => { button.textContent = old; button.classList.remove("copied"); }, 1400);
    } catch {
        const field = document.createElement("textarea");
        field.value = value;
        field.style.position = "fixed";
        field.style.opacity = "0";
        document.body.appendChild(field);
        field.select();
        const ok = document.execCommand("copy");
        field.remove();
        if (ok) button.textContent = "کپی شد";
    }
});