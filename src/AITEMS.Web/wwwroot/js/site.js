// Behaviour shared by every page.
(function () {
    "use strict";

    // Show / hide password: <button data-toggle-password="#inputId">
    document.addEventListener("click", function (event) {
        var button = event.target.closest("[data-toggle-password]");
        if (!button) return;
        var input = document.querySelector(button.getAttribute("data-toggle-password"));
        if (!input) return;
        var show = input.type === "password";
        input.type = show ? "text" : "password";
        var icon = button.querySelector("img");
        // The version query string is dropped so the other icon is not asked for with the wrong version.
        if (icon) icon.src = icon.src.split("?")[0].replace(show ? "eye-slash" : "eye-open", show ? "eye-open" : "eye-slash") + "?v=2";
        button.setAttribute("aria-pressed", show ? "true" : "false");
        button.setAttribute("aria-label", show ? "Hide password" : "Show password");
    });

    // Export: <a data-export href="/X/Export?format=pdf"> downloads the list as a file. Whatever is typed in the
    // page's search box is sent along, so the file holds the rows that are showing.
    document.addEventListener("click", function (event) {
        var link = event.target.closest("a[data-export]");
        if (!link) return;
        event.preventDefault();

        var address = new URL(link.href, window.location.href);
        var search = document.querySelector("[data-table-filter]");
        if (search && search.value.trim()) address.searchParams.set("q", search.value.trim());
        ["from", "to"].forEach(function (name) {
            var date = document.querySelector("[data-date-filter=" + name + "]");
            if (date && date.value) address.searchParams.set(name, date.value);
        });

        if (window.AitLoading) window.AitLoading.show();
        fetch(address, { credentials: "same-origin" })
            .then(function (response) {
                if (!response.ok || response.redirected) throw new Error("export failed");
                var name = /filename="?([^";]+)"?/.exec(response.headers.get("content-disposition") || "");
                return response.blob().then(function (blob) { return { blob: blob, name: name ? name[1] : "export" }; });
            })
            .then(function (file) {
                var temporary = document.createElement("a");
                temporary.href = URL.createObjectURL(file.blob);
                temporary.download = file.name;
                document.body.appendChild(temporary);
                temporary.click();
                temporary.remove();
                setTimeout(function () { URL.revokeObjectURL(temporary.href); }, 10000);
            })
            .catch(function () { window.alert("The export could not be created. Reload the page and try again."); })
            .then(function () { if (window.AitLoading) window.AitLoading.hide(); });
    });

    // File inputs marked data-submit-on-change post their form as soon as a file is picked.
    // With data-shrink-image="640" a picture is first made smaller in the browser (longest side 640 pixels),
    // so a large phone photo uploads quickly and stays under the size limit given in data-max-bytes.
    document.addEventListener("change", function (event) {
        var input = event.target;
        if (!input.matches("input[type=file][data-submit-on-change]") || !input.files.length) return;

        var send = function () {
            var limit = parseInt(input.getAttribute("data-max-bytes"), 10);
            if (limit && input.files[0].size > limit) {
                input.value = "";
                window.alert("This file is too large. Choose a picture of " + Math.round(limit / 1048576) + " MB or smaller.");
                return;
            }
            if (window.AitLoading) window.AitLoading.show();
            input.form.submit();
        };

        var side = parseInt(input.getAttribute("data-shrink-image"), 10);
        var file = input.files[0];
        if (!side || !/^image\/(jpeg|png|webp)$/.test(file.type) || !window.createImageBitmap || !window.DataTransfer) return send();

        createImageBitmap(file).then(function (picture) {
            var scale = Math.min(1, side / Math.max(picture.width, picture.height));
            if (scale === 1 && file.size <= 300 * 1024) return send(); // already small: send it untouched
            var canvas = document.createElement("canvas");
            canvas.width = Math.round(picture.width * scale);
            canvas.height = Math.round(picture.height * scale);
            var context = canvas.getContext("2d");
            context.fillStyle = "#fff"; // JPEG has no transparency
            context.fillRect(0, 0, canvas.width, canvas.height);
            context.drawImage(picture, 0, 0, canvas.width, canvas.height);
            canvas.toBlob(function (blob) {
                if (blob) {
                    var smaller = new DataTransfer();
                    smaller.items.add(new File([blob], "photo.jpg", { type: "image/jpeg" }));
                    input.files = smaller.files;
                }
                send();
            }, "image/jpeg", 0.88);
        }).catch(send); // not a picture the browser can read: let the server explain
    });

    // Notification bell: asks the server now and then; a message is opened by its link, which also marks it read.
    var bell = document.getElementById("notificationBell");
    if (bell) {
        var bellCount = bell.querySelector(".bell-count");
        var bellList = bell.querySelector(".bell-list");
        var markAll = bell.querySelector(".bell-head form");

        var element = function (tag, className, text) {
            var node = document.createElement(tag);
            node.className = className;
            if (text) node.textContent = text; // textContent: messages are never treated as HTML
            return node;
        };

        var showBell = function (summary) {
            bellCount.hidden = summary.unread === 0;
            bellCount.textContent = summary.unread > 99 ? "99+" : summary.unread;
            markAll.hidden = summary.unread === 0;
            bell.querySelector(".topbar-bell").setAttribute("aria-label",
                summary.unread === 0 ? "Notifications" : "Notifications, " + summary.unread + " unread");

            bellList.replaceChildren();
            if (summary.items.length === 0) {
                bellList.appendChild(element("p", "bell-empty", "You have no notifications yet."));
                return;
            }
            summary.items.forEach(function (item) {
                var link = element("a", "notice" + (item.isRead ? "" : " unread"));
                link.href = item.url;
                var text = element("span", "notice-text");
                text.appendChild(element("span", "notice-message", item.message));
                text.appendChild(element("span", "notice-time", item.time));
                link.appendChild(text);
                bellList.appendChild(link);
            });
        };

        // A pop-up message for a notification that has just arrived. Clicking it opens the notification.
        var announce = function (item) {
            var holder = document.querySelector(".app-toasts");
            if (!holder) {
                holder = element("div", "app-toasts");
                holder.setAttribute("aria-live", "polite");
                document.body.appendChild(holder);
            }
            var toast = element("a", "app-toast live");
            toast.href = item.url;
            toast.setAttribute("role", "status");
            var text = element("span", "notice-text");
            text.appendChild(element("span", "app-toast-title", "New notification"));
            text.appendChild(element("span", "", item.message));
            toast.appendChild(text);
            holder.appendChild(toast);
            setTimeout(function () { toast.classList.add("hide"); }, 8000);
            setTimeout(function () { toast.remove(); }, 8600);
        };

        // justArrived: the server has just said there is something new, so the newest unread message is announced.
        var refreshBell = function (justArrived) {
            fetch(bell.getAttribute("data-summary-url"), { credentials: "same-origin" })
                .then(function (response) {
                    // When the session has ended the server answers with the login page, not JSON.
                    var isJson = (response.headers.get("content-type") || "").indexOf("json") >= 0;
                    return response.ok && isJson ? response.json() : null;
                })
                .then(function (summary) {
                    if (!summary) return;
                    showBell(summary);
                    if (justArrived === true && summary.items.length && !summary.items[0].isRead) announce(summary.items[0]);
                })
                .catch(function () { /* offline: try again next time */ });
        };

        // The parts of a page that show requests: the list rows, the "nothing found" line and the summary cards.
        // When a notification arrives they are replaced with a fresh copy, so nobody has to reload to see the change.
        var liveParts = ["#listTable tbody", "#listEmpty", ".balance-grid", ".tile-grid"];
        var refreshWaiting = false;

        var refreshLists = function () {
            if (!liveParts.some(function (part) { return document.querySelector(part); })) return;

            // Not underneath an open popup (a row being approved or declined would vanish): wait until it closes.
            if (document.querySelector(".modal.show")) {
                if (!refreshWaiting) {
                    refreshWaiting = true;
                    document.addEventListener("hidden.bs.modal", function () { refreshWaiting = false; refreshLists(); }, { once: true });
                }
                return;
            }

            fetch(window.location.href, { credentials: "same-origin" })
                .then(function (response) { return response.ok && !response.redirected ? response.text() : null; })
                .then(function (html) {
                    if (!html || document.querySelector(".modal.show")) return;
                    var fresh = new DOMParser().parseFromString(html, "text/html");
                    liveParts.forEach(function (part) {
                        var now = document.querySelectorAll(part), next = fresh.querySelectorAll(part);
                        if (now.length !== next.length) return; // the page changed shape: leave it for a reload
                        now.forEach(function (node, index) {
                            node.innerHTML = next[index].innerHTML;
                            node.hidden = next[index].hidden;
                        });
                    });
                    // Keep the search text and the chosen dates applied to the new rows.
                    document.querySelectorAll("[data-table-filter]").forEach(function (search) {
                        search.dispatchEvent(new Event("input"));
                    });
                })
                .catch(function () { /* offline: the next notification or a reload will catch up */ });
        };

        refreshBell();

        // Live: the server keeps this connection open and writes a line the moment something new is saved.
        // The browser reconnects by itself after a network break. The regular check below stays as a fallback.
        var streamUrl = bell.getAttribute("data-stream-url");
        if (streamUrl && window.EventSource) {
            var stream = new EventSource(streamUrl);
            stream.addEventListener("notification", function () { refreshBell(true); refreshLists(); });
            window.addEventListener("pagehide", function () { stream.close(); });
        }

        setInterval(function () { if (!document.hidden) refreshBell(); }, 30000);
        document.addEventListener("visibilitychange", function () { if (!document.hidden) refreshBell(); });
    }

    // Side menu: collapses to icons on desktop, slides over the page on small screens.
    var toggle = document.getElementById("sidebarToggle");
    if (toggle) {
        var body = document.body;
        var key = "aitems.sidebarCollapsed";
        var small = window.matchMedia("(max-width: 991.98px)");
        try { if (localStorage.getItem(key) === "1") body.classList.add("sidebar-collapsed"); } catch (e) { /* storage blocked */ }

        toggle.addEventListener("click", function () {
            if (small.matches) {
                body.classList.toggle("sidebar-open");
            } else {
                var collapsed = body.classList.toggle("sidebar-collapsed");
                try { localStorage.setItem(key, collapsed ? "1" : "0"); } catch (e) { /* storage blocked */ }
            }
        });
        document.getElementById("sidebarBackdrop").addEventListener("click", function () {
            body.classList.remove("sidebar-open");
        });
    }
})();
