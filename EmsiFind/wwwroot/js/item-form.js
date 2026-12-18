// Item form (Create / Edit): show the verification fields only for "Trouvé",
// and preview the chosen photo. Everything is validated again on the server.
(function () {
    "use strict";

    const form = document.querySelector("[data-item-form]");
    if (!form) {
        return;
    }

    // ----- Verification question / answer: Found items only -----
    const verification = document.getElementById("verification-fields");

    function selectedType() {
        const input = form.querySelector('input[name="Type"]:checked')
            || form.querySelector('input[name="Type"][type="hidden"]');
        return input ? input.value : null;
    }

    function toggleVerification() {
        if (!verification) {
            return;
        }
        const show = selectedType() === "Found";
        verification.hidden = !show;
        // Disabled fields are neither validated by jQuery nor posted.
        verification.querySelectorAll("input, textarea").forEach(function (field) {
            field.disabled = !show;
        });
    }

    form.querySelectorAll('input[name="Type"]').forEach(function (radio) {
        radio.addEventListener("change", toggleVerification);
    });
    toggleVerification();

    // ----- Photo preview + size check before upload -----
    const maxBytes = 5 * 1024 * 1024;
    const photo = document.getElementById("Photo");
    const preview = document.getElementById("photo-preview");
    const error = document.getElementById("photo-error");
    let objectUrl = null;

    if (!photo || !preview) {
        return;
    }

    function showOriginal() {
        const original = preview.dataset.original;
        preview.src = original || "";
        preview.hidden = !original;
    }

    photo.addEventListener("change", function () {
        error.textContent = "";
        if (objectUrl) {
            URL.revokeObjectURL(objectUrl);
            objectUrl = null;
        }

        const file = photo.files && photo.files[0];
        if (!file) {
            showOriginal();
            return;
        }
        if (file.size > maxBytes) {
            error.textContent = "La photo ne doit pas dépasser 5 Mo.";
            photo.value = "";
            showOriginal();
            return;
        }
        if (!/^image\/(jpeg|png|webp)$/.test(file.type)) {
            error.textContent = "Format de photo non accepté : utilisez JPG, PNG ou WEBP.";
            photo.value = "";
            showOriginal();
            return;
        }

        objectUrl = URL.createObjectURL(file);
        preview.src = objectUrl;
        preview.hidden = false;
    });
})();
