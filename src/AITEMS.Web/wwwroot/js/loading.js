// The global loading indicator. It appears by itself while the browser is leaving for another page
// (a link, a form, a delete) and while a popup form is loading or saving. Other scripts may also call
// AitLoading.show() and AitLoading.hide() around their own slow work.
(function () {
    "use strict";

    var overlay = document.getElementById("aitLoading");
    if (!overlay) return;

    var pending = 0;          // how many things are currently loading
    var safety = null;        // never leave the page covered if something goes wrong

    function render() {
        var busy = pending > 0;
        if (busy) {
            overlay.hidden = false;
            // Read a layout value so the browser registers the hidden -> shown change before the fade starts.
            void overlay.offsetWidth;
            overlay.classList.add("is-visible");
        } else {
            overlay.classList.remove("is-visible");
            overlay.hidden = true;
        }
        clearTimeout(safety);
        if (busy) safety = setTimeout(function () { pending = 0; render(); }, 30000);
    }

    var api = {
        show: function () { pending++; render(); },
        hide: function () { pending = Math.max(0, pending - 1); render(); },
        reset: function () { pending = 0; render(); }
    };
    window.AitLoading = api;

    // Leaving the page: covers links, forms and scripted submits alike.
    window.addEventListener("beforeunload", function () { api.show(); });
    // Arriving (also when the browser's Back button restores a page from its cache): nothing is loading.
    window.addEventListener("pageshow", function () { api.reset(); });

    // Popup forms load and save in the background; those requests are marked with X-Requested-With.
    var realFetch = window.fetch;
    if (realFetch) {
        window.fetch = function (input, init) {
            var headers = init && init.headers;
            var marked = headers && (typeof headers.get === "function" ? headers.get("X-Requested-With") : headers["X-Requested-With"]);
            if (!marked) return realFetch.apply(this, arguments);
            api.show();
            return realFetch.apply(this, arguments).then(
                function (response) { api.hide(); return response; },
                function (error) { api.hide(); throw error; });
        };
    }
})();
