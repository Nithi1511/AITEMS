// Animated "network" lines behind the login and password pages (as on aitechindia.com).
(function () {
    var canvas = document.getElementById("aitNetwork");
    if (!canvas || !canvas.getContext) return;
    var ctx = canvas.getContext("2d");
    var still = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var points = [], w = 0, h = 0, linkDistance = 170;

    function resize() {
        var ratio = window.devicePixelRatio || 1;
        w = canvas.clientWidth; h = canvas.clientHeight;
        if (!w || !h) return;
        canvas.width = w * ratio; canvas.height = h * ratio;
        ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
        var count = Math.max(18, Math.min(60, Math.round(w * h / 16000)));
        points = [];
        for (var i = 0; i < count; i++) {
            points.push({
                x: Math.random() * w, y: Math.random() * h,
                vx: (Math.random() - 0.5) * 0.35, vy: (Math.random() - 0.5) * 0.35
            });
        }
    }

    function draw() {
        ctx.clearRect(0, 0, w, h);
        for (var i = 0; i < points.length; i++) {
            var p = points[i];
            p.x += p.vx; p.y += p.vy;
            if (p.x < 0 || p.x > w) p.vx = -p.vx;
            if (p.y < 0 || p.y > h) p.vy = -p.vy;
            for (var j = i + 1; j < points.length; j++) {
                var q = points[j], dx = p.x - q.x, dy = p.y - q.y;
                var d = Math.sqrt(dx * dx + dy * dy);
                if (d < linkDistance) {
                    ctx.strokeStyle = "rgba(255, 79, 170, " + (0.45 * (1 - d / linkDistance)).toFixed(3) + ")";
                    ctx.lineWidth = 1;
                    ctx.beginPath(); ctx.moveTo(p.x, p.y); ctx.lineTo(q.x, q.y); ctx.stroke();
                }
            }
            ctx.fillStyle = "rgba(255, 120, 190, 0.9)";
            ctx.beginPath(); ctx.arc(p.x, p.y, 2.2, 0, Math.PI * 2); ctx.fill();
        }
        if (!still) window.requestAnimationFrame(draw);
    }

    resize();
    window.addEventListener("resize", function () { resize(); if (still) draw(); });
    draw();
})();
