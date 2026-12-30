// Choosing a profile photo: <input type="file" data-crop-photo="#modalId"> opens a popup where the picture is
// moved and zoomed inside a circle. "Use this photo" uploads just that square, at most 640 pixels a side.
(function () {
    "use strict";

    var input = document.querySelector("input[type=file][data-crop-photo]");
    if (!input) return;

    var modalElement = document.querySelector(input.getAttribute("data-crop-photo"));
    var stage = modalElement.querySelector(".crop-stage");
    var canvas = stage.querySelector("canvas");
    var zoom = modalElement.querySelector("input[type=range]");
    var save = modalElement.querySelector("[data-crop-save]");
    var modal = new bootstrap.Modal(modalElement);
    var OUTPUT = 640;

    var picture = null;   // the chosen image
    var size = 0;         // width and height of the square stage, in CSS pixels
    var fit = 1;          // the scale at which the picture just covers the stage
    var left = 0, top = 0; // where the picture's top-left corner sits on the stage

    function scale() { return fit * parseFloat(zoom.value); }

    // The picture always covers the whole stage: it can never be dragged so far that a gap shows.
    function keepInside() {
        left = Math.min(0, Math.max(size - picture.width * scale(), left));
        top = Math.min(0, Math.max(size - picture.height * scale(), top));
    }

    function draw() {
        if (!picture) return;
        keepInside();
        var ratio = window.devicePixelRatio || 1;
        if (canvas.width !== Math.round(size * ratio)) canvas.width = canvas.height = Math.round(size * ratio);
        var context = canvas.getContext("2d");
        context.setTransform(ratio, 0, 0, ratio, 0, 0);
        context.fillStyle = "#fff";
        context.fillRect(0, 0, size, size);
        context.imageSmoothingQuality = "high";
        context.drawImage(picture, left, top, picture.width * scale(), picture.height * scale());
    }

    // Zooming keeps the middle of the stage pointing at the same spot of the picture.
    function zoomTo(value) {
        var before = scale();
        var middleX = (size / 2 - left) / before, middleY = (size / 2 - top) / before;
        zoom.value = Math.min(parseFloat(zoom.max), Math.max(parseFloat(zoom.min), value));
        left = size / 2 - middleX * scale();
        top = size / 2 - middleY * scale();
        draw();
    }

    function send(file) {
        var limit = parseInt(input.getAttribute("data-max-bytes"), 10);
        if (limit && file.size > limit) {
            input.value = "";
            window.alert("This file is too large. Choose a picture of " + Math.round(limit / 1048576) + " MB or smaller.");
            return;
        }
        var files = new DataTransfer();
        files.items.add(file);
        input.files = files.files;
        if (window.AitLoading) window.AitLoading.show();
        input.form.submit();
    }

    input.addEventListener("change", function () {
        var file = input.files[0];
        if (!file) return;
        // A browser that cannot prepare the picture uploads it as it is and lets the server check it.
        if (!window.createImageBitmap || !window.DataTransfer) { send(file); return; }

        createImageBitmap(file).then(function (bitmap) {
            picture = bitmap;
            zoom.value = 1;
            modal.show();
        }).catch(function () { send(file); }); // not a picture the browser can read: the server explains
    });

    // The stage has no size until the popup is on screen.
    modalElement.addEventListener("shown.bs.modal", function () {
        size = stage.clientWidth;
        fit = size / Math.min(picture.width, picture.height);
        left = (size - picture.width * fit) / 2;
        top = (size - picture.height * fit) / 2;
        draw();
        stage.focus();
    });

    // Closing without saving forgets the chosen file, so choosing the same one again opens the popup again.
    modalElement.addEventListener("hidden.bs.modal", function () {
        input.value = "";
        if (picture && picture.close) picture.close();
        picture = null;
    });

    // Drag with mouse, pen or finger.
    var drag = null;
    stage.addEventListener("pointerdown", function (event) {
        drag = { x: event.clientX, y: event.clientY, left: left, top: top };
        // Capturing keeps the drag going when the pointer leaves the stage; a drag still works without it.
        try { stage.setPointerCapture(event.pointerId); } catch (error) { /* this pointer cannot be captured */ }
        event.preventDefault(); // no text selection or picture dragging by the browser
    });
    stage.addEventListener("pointermove", function (event) {
        if (!drag) return;
        left = drag.left + event.clientX - drag.x;
        top = drag.top + event.clientY - drag.y;
        draw();
    });
    ["pointerup", "pointercancel"].forEach(function (name) {
        stage.addEventListener(name, function () { drag = null; });
    });

    stage.addEventListener("wheel", function (event) {
        event.preventDefault();
        zoomTo(parseFloat(zoom.value) * (event.deltaY < 0 ? 1.08 : 1 / 1.08));
    }, { passive: false });

    stage.addEventListener("keydown", function (event) {
        var step = event.shiftKey ? 40 : 10;
        var moves = { ArrowLeft: [step, 0], ArrowRight: [-step, 0], ArrowUp: [0, step], ArrowDown: [0, -step] };
        if (event.key === "+" || event.key === "=") { zoomTo(parseFloat(zoom.value) * 1.08); event.preventDefault(); return; }
        if (event.key === "-") { zoomTo(parseFloat(zoom.value) / 1.08); event.preventDefault(); return; }
        if (!moves[event.key]) return;
        event.preventDefault();
        left += moves[event.key][0];
        top += moves[event.key][1];
        draw();
    });

    zoom.addEventListener("input", function () { zoomTo(parseFloat(zoom.value)); });

    save.addEventListener("click", function () {
        if (!picture) return;
        // The square of the original picture that is showing on the stage.
        var shown = size / scale();
        var side = Math.max(64, Math.min(OUTPUT, Math.round(shown))); // never blown up beyond what the picture holds
        var output = document.createElement("canvas");
        output.width = output.height = side;
        var context = output.getContext("2d");
        context.fillStyle = "#fff"; // JPEG has no transparency
        context.fillRect(0, 0, side, side);
        context.imageSmoothingQuality = "high";
        context.drawImage(picture, -left / scale(), -top / scale(), shown, shown, 0, 0, side, side);
        save.disabled = true;
        output.toBlob(function (blob) {
            save.disabled = false;
            if (!blob) return;
            // The file must be handed over before the popup closes, because closing clears the input.
            var file = new File([blob], "photo.jpg", { type: "image/jpeg" });
            modalElement.addEventListener("hidden.bs.modal", function () { send(file); }, { once: true });
            modal.hide();
        }, "image/jpeg", 0.9);
    });
})();
