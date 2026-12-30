// Remember me: keeps only the user name, in this browser. The password is never stored.
(function () {
    "use strict";
    var key = "aitems.rememberedUser";
    var form = document.getElementById("loginForm");
    var username = document.getElementById("UserName");
    var password = document.getElementById("Password");
    var remember = document.getElementById("remember");
    var store;
    try { store = window.localStorage; store.getItem(key); } catch (e) { return; } // storage blocked: do nothing

    var saved = store.getItem(key);
    if (saved) {
        remember.checked = true;
        if (!username.value) username.value = saved;
        password.focus();
    }

    form.addEventListener("submit", function () {
        var name = username.value.trim();
        if (remember.checked && name) store.setItem(key, name);
        else store.removeItem(key);
    });
})();
