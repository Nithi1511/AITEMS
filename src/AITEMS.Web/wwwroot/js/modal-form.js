// Popup forms, delete confirmation, list search and toasts for the list screens.
(function () {
    "use strict";

    var formModalElement = document.getElementById("formModal");
    if (!formModalElement) return;
    var formModal = new bootstrap.Modal(formModalElement);
    var formContent = document.getElementById("formModalContent");

    var dialog = formModalElement.querySelector(".modal-dialog");

    function showForm(html) {
        formContent.innerHTML = html;
        // The loaded content may ask for a wider popup: data-modal-size="lg".
        var sized = formContent.querySelector("[data-modal-size]");
        dialog.classList.remove("modal-lg", "modal-xl");
        if (sized) dialog.classList.add("modal-" + sized.getAttribute("data-modal-size"));
        var form = formContent.querySelector("form");
        if (form && window.jQuery && jQuery.validator && jQuery.validator.unobtrusive) {
            jQuery(form).removeData("validator").removeData("unobtrusiveValidation");
            jQuery.validator.unobtrusive.parse(form);
        }
    }

    // Turns a failed request into a message that says what to do next.
    function describeFailure(error) {
        var status = error && error.status;
        if (!status) return "The application could not be reached. Check that it is running, then try again.";
        if (status === 400) return "This page has been open for too long. Reload the page and try again.";
        if (status === 401 || status === 403) return "You do not have access to do this, or you have been signed out. Reload the page and sign in again.";
        if (status === 404) return "This record no longer exists. Reload the page.";
        if (status === 429) return "Too many requests. Wait a minute and try again.";
        return "The server could not complete this (error " + status + ")." + (error.detail ? " " + error.detail : " Please try again.");
    }

    function fail(error) {
        if (window.console) console.error("Popup form request failed:", error);
        var body = document.createElement("div");
        body.className = "modal-body p-4";
        var message = document.createElement("p");
        message.className = "mb-3";
        message.textContent = describeFailure(error);
        body.appendChild(message);
        body.insertAdjacentHTML("beforeend", '<button type="button" class="btn btn-light" data-bs-dismiss="modal">Close</button>');
        formContent.innerHTML = "";
        formContent.appendChild(body);
        dialog.classList.remove("modal-lg", "modal-xl");
        formModal.show();
    }

    // A reply that is not OK becomes an error carrying its status and, on a developer machine, the server's own error title.
    function ensureOk(response) {
        if (response.ok) return response;
        return response.text().then(function (text) {
            var title = /class="titleerror">([^<]*)</.exec(text);
            var error = new Error("HTTP " + response.status);
            error.status = response.status;
            error.detail = title ? title[1].trim() : "";
            throw error;
        });
    }

    // Open: any element with data-modal-url loads that URL into the popup.
    document.addEventListener("click", function (event) {
        var opener = event.target.closest("[data-modal-url]");
        if (!opener) return;
        event.preventDefault();
        fetch(opener.getAttribute("data-modal-url"), { headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(ensureOk)
            .then(function (response) { return response.text(); })
            .then(function (html) { showForm(html); formModal.show(); })
            .catch(fail);
    });

    formModalElement.addEventListener("shown.bs.modal", function () {
        var first = formContent.querySelector("[data-autofocus]");
        if (first) first.focus();
    });

    // Save: post the form; the reply is either {ok:true} or the form again with its errors.
    formContent.addEventListener("submit", function (event) {
        var form = event.target;
        event.preventDefault();
        if (window.jQuery && jQuery.fn.valid && !jQuery(form).valid()) return;

        var button = form.querySelector("[type=submit]");
        if (button) button.disabled = true;
        fetch(form.action, { method: "POST", body: new FormData(form), headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(ensureOk)
            .then(function (response) {
                var isJson = (response.headers.get("content-type") || "").indexOf("application/json") >= 0;
                return isJson ? response.json() : response.text();
            })
            .then(function (result) {
                if (typeof result === "string") showForm(result);
                else window.location.reload();
            })
            .catch(function (error) { if (button) button.disabled = false; fail(error); });
    });

    // Dependent dropdown: <select data-depends-on="#other" data-options-url="/x?id="> reloads when the other changes.
    formContent.addEventListener("change", function (event) {
        formContent.querySelectorAll("[data-depends-on]").forEach(function (target) {
            if (!event.target.matches(target.getAttribute("data-depends-on"))) return;
            var placeholder = target.getAttribute("data-placeholder") || "Choose";
            target.innerHTML = "";
            target.add(new Option(placeholder, ""));
            if (!event.target.value) return;
            fetch(target.getAttribute("data-options-url") + encodeURIComponent(event.target.value))
                .then(function (response) { return response.json(); })
                .then(function (items) { items.forEach(function (item) { target.add(new Option(item.name, item.id)); }); });
        });
    });

    // Either/or sections: radios inside <div data-toggle-fields> show the parts of the form marked
    // data-show-when="<their value>" and hide the others.
    formContent.addEventListener("change", function (event) {
        var group = event.target.closest("[data-toggle-fields]");
        if (!group) return;
        event.target.form.querySelectorAll("[data-show-when]").forEach(function (part) {
            part.hidden = part.getAttribute("data-show-when") !== event.target.value;
        });
    });

    // A "to" date never earlier than its "from" date: <input data-not-before="FromDate">.
    formContent.addEventListener("change", function (event) {
        formContent.querySelectorAll("[data-not-before]").forEach(function (to) {
            var from = to.form.elements[to.getAttribute("data-not-before")];
            // Also when a switch reveals the field, so it never appears holding an earlier date.
            if ((event.target !== from && !event.target.closest("[data-toggle-fields]")) || !from.value) return;
            to.min = from.value;
            if (!to.value || to.value < from.value) to.value = from.value;
        });
    });

    // Live hint: <p data-hint-url="/x" data-hint-fields="A,B"> shows the text the server returns for those fields.
    function refreshHints() {
        formContent.querySelectorAll("[data-hint-url]").forEach(function (hint) {
            var form = hint.closest("form");
            var query = hint.getAttribute("data-hint-fields").split(",").map(function (name) {
                var field = form.elements[name];
                return encodeURIComponent(name) + "=" + encodeURIComponent(field ? field.value : "");
            }).join("&");
            fetch(hint.getAttribute("data-hint-url") + "?" + query)
                .then(function (response) { return response.ok ? response.text() : ""; })
                .then(function (text) { hint.textContent = text; });
        });
    }
    formContent.addEventListener("change", refreshHints);
    formModalElement.addEventListener("shown.bs.modal", refreshHints);

    // Delete: forms with data-confirm ask first.
    var confirmElement = document.getElementById("confirmModal");
    var confirmModal = new bootstrap.Modal(confirmElement);
    var pendingForm = null;
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form.hasAttribute("data-confirm") || form === pendingForm) return;
        event.preventDefault();
        pendingForm = null;
        document.getElementById("confirmMessage").textContent = form.getAttribute("data-confirm");
        // The bin icon is for deletes only; other actions name their own button.
        document.querySelector("#confirmModal .confirm-icon").hidden = form.hasAttribute("data-confirm-label");
        document.getElementById("confirmOk").textContent = form.getAttribute("data-confirm-label") || "Delete";
        document.getElementById("confirmOk").onclick = function () { pendingForm = form; form.submit(); };
        confirmModal.show();
    });

    // Search and dates: hides the rows that do not contain the typed text, or that fall outside the chosen dates.
    // A row covers the days from its data-from to its data-to (yyyy-MM-dd, which compares correctly as text).
    document.querySelectorAll("[data-table-filter]").forEach(function (input) {
        var table = document.querySelector(input.getAttribute("data-table-filter"));
        var empty = document.getElementById("listEmpty");
        if (!table) return;
        var from = document.querySelector("[data-date-filter=from]");
        var to = document.querySelector("[data-date-filter=to]");
        var clear = document.querySelector("[data-date-clear]");

        var apply = function () {
            var text = input.value.trim().toLowerCase();
            var first = from ? from.value : "", last = to ? to.value : "";
            var visible = 0;
            table.querySelectorAll("tbody tr").forEach(function (row) {
                var show = row.textContent.toLowerCase().indexOf(text) >= 0;
                var starts = row.getAttribute("data-from"), ends = row.getAttribute("data-to");
                if (show && starts && first && ends < first) show = false; // over before the range begins
                if (show && starts && last && starts > last) show = false; // begins after the range ends
                row.hidden = !show;
                if (show) visible++;
            });
            if (empty) empty.hidden = visible > 0;
            if (clear) clear.hidden = !first && !last;
        };

        input.addEventListener("input", apply); // also sent by site.js after the rows are refreshed
        [from, to].forEach(function (date) { if (date) date.addEventListener("change", apply); });
        if (from && to) {
            // "To" is never before "From".
            from.addEventListener("change", function () { to.min = from.value; if (to.value && to.value < from.value) { to.value = from.value; apply(); } });
        }
        if (clear) clear.addEventListener("click", function () { from.value = ""; to.value = ""; to.min = ""; apply(); });
    });

    // Toasts fade out on their own.
    document.querySelectorAll(".app-toast[data-autohide]").forEach(function (toast) {
        setTimeout(function () { toast.classList.add("hide"); }, parseInt(toast.getAttribute("data-autohide"), 10));
    });
})();
