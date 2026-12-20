document.addEventListener("click", function (event) {
    const trigger = event.target instanceof Element ? event.target.closest("[data-print-page]") : null;
    if (!trigger) return;
    event.preventDefault();
    window.print();
});
