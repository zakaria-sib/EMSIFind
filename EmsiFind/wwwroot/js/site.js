// Shared small scripts (vanilla JavaScript).

// Forms marked with data-once: disable the submit button once the form is really sent,
// to avoid a double click creating two requests. Skipped when the submit was cancelled
// (client validation errors or a confirm() answered "Annuler").
document.addEventListener("submit", function (event) {
    const form = event.target;
    if (!(form instanceof HTMLFormElement) || !form.hasAttribute("data-once") || event.defaultPrevented) {
        return;
    }
    if (window.jQuery && window.jQuery(form).valid && !window.jQuery(form).valid()) {
        return;
    }
    form.querySelectorAll('button[type="submit"]').forEach(function (button) {
        button.disabled = true;
    });
});
