(function () {
    "use strict";

    const shell = document.getElementById("tch-landing-shell");
    const svg = document.getElementById("tch-cable-svg");
    const trackPath = document.getElementById("tch-cable-track");
    const livePath = document.getElementById("tch-cable-live");
    const pulseDot = document.getElementById("tch-cable-pulse");

    const topSocket = document.getElementById("linky-top-socket");
    const bottomSocket = document.getElementById("cta-bottom-socket");
    const bottomLabel = document.getElementById("cta-socket-label");
    const finalCtaBtn = document.getElementById("tch-final-cta-btn");

    const nodeConfigs = [1, 2, 3].map(function (num) {
        const card = document.getElementById("pipeline-node-" + num);
        const socket = document.getElementById("node-socket-" + num);
        return {
            num: num,
            card: card,
            socket: socket,
            statusText: card ? card.querySelector("[data-status-text]") : null,
            pathLength: 0
        };
    });

    let totalLength = 0;
    let bottomLength = 0;
    let rafPending = false;

    function getCenterRelative(el, containerRect) {
        const r = el.getBoundingClientRect();
        return {
            x: r.left - containerRect.left + r.width / 2,
            y: r.top - containerRect.top + r.height / 2
        };
    }

    /**
     * Builds an orthogonal rounded-corner SVG path connecting two points
     * by routing horizontally at a mid-Y bend.
     */
    function appendSteppedSegment(parts, from, to, radius) {
        const dx = to.x - from.x;
        const dy = to.y - from.y;
        if (Math.abs(dx) < 2) {
            parts.push("L " + to.x.toFixed(1) + " " + to.y.toFixed(1));
            return;
        }
        const r = Math.min(radius, Math.abs(dx) / 2, Math.abs(dy) / 3);
        const midY = from.y + Math.min(56, Math.max(24, dy * 0.45));
        const signX = dx > 0 ? 1 : -1;

        parts.push("L " + from.x.toFixed(1) + " " + (midY - r).toFixed(1));
        parts.push("Q " + from.x.toFixed(1) + " " + midY.toFixed(1) + " " + (from.x + signX * r).toFixed(1) + " " + midY.toFixed(1));
        parts.push("L " + (to.x - signX * r).toFixed(1) + " " + midY.toFixed(1));
        parts.push("Q " + to.x.toFixed(1) + " " + midY.toFixed(1) + " " + to.x.toFixed(1) + " " + (midY + r).toFixed(1));
        parts.push("L " + to.x.toFixed(1) + " " + to.y.toFixed(1));
    }

    function findLengthAtY(pathEl, maxLen, targetY) {
        let lo = 0;
        let hi = maxLen;
        for (let i = 0; i < 22; i++) {
            const mid = (lo + hi) / 2;
            const pt = pathEl.getPointAtLength(mid);
            if (pt.y < targetY) {
                lo = mid;
            } else {
                hi = mid;
            }
        }
        return (lo + hi) / 2;
    }

    function rebuildPipelinePath() {
        if (!shell || !svg || !trackPath || !livePath || !topSocket || !bottomSocket) return;

        const shellRect = shell.getBoundingClientRect();
        svg.setAttribute("viewBox", "0 0 " + shellRect.width.toFixed(1) + " " + shellRect.height.toFixed(1));

        const p0 = getCenterRelative(topSocket, shellRect);
        const p1 = getCenterRelative(nodeConfigs[0].socket, shellRect);
        const p2 = getCenterRelative(nodeConfigs[1].socket, shellRect);
        const p3 = getCenterRelative(nodeConfigs[2].socket, shellRect);
        const pEnd = getCenterRelative(bottomSocket, shellRect);

        const parts = ["M " + p0.x.toFixed(1) + " " + p0.y.toFixed(1)];
        appendSteppedSegment(parts, p0, p1, 18);
        appendSteppedSegment(parts, p1, p2, 14);
        appendSteppedSegment(parts, p2, p3, 14);
        appendSteppedSegment(parts, p3, pEnd, 18);

        const d = parts.join(" ");
        trackPath.setAttribute("d", d);
        livePath.setAttribute("d", d);

        totalLength = livePath.getTotalLength();
        livePath.style.strokeDasharray = totalLength + " " + totalLength;

        nodeConfigs[0].pathLength = findLengthAtY(livePath, totalLength, p1.y);
        nodeConfigs[1].pathLength = findLengthAtY(livePath, totalLength, p2.y);
        nodeConfigs[2].pathLength = findLengthAtY(livePath, totalLength, p3.y);
        bottomLength = totalLength - 6;

        updateCableOnScroll();
    }

    function updateCableOnScroll() {
        rafPending = false;
        if (!totalLength || !shell) return;

        const shellRect = shell.getBoundingClientRect();
        const startY = getCenterRelative(topSocket, shellRect).y;
        const endY = getCenterRelative(bottomSocket, shellRect).y;

        // Current viewport probe line (~62% down the viewport)
        const probeYInViewport = window.innerHeight * 0.62;
        const probeYInShell = probeYInViewport - shellRect.top;

        let progress = (probeYInShell - startY) / Math.max(1, endY - startY);

        // Snap to 100% when user reaches the bottom of the document
        const scrolledToBottom = (window.scrollY + window.innerHeight) >= (document.documentElement.scrollHeight - 24);
        if (scrolledToBottom) {
            progress = 1;
        }

        progress = Math.max(0, Math.min(1, progress));
        const drawnLength = totalLength * progress;

        livePath.style.strokeDashoffset = (totalLength - drawnLength).toFixed(2);

        if (pulseDot) {
            if (progress > 0.005 && progress < 0.995) {
                const tip = livePath.getPointAtLength(drawnLength);
                pulseDot.setAttribute("cx", tip.x.toFixed(1));
                pulseDot.setAttribute("cy", tip.y.toFixed(1));
                pulseDot.classList.add("is-visible");
            } else {
                pulseDot.classList.remove("is-visible");
            }
        }

        // Snap each workflow node status from gray to Terminal Green
        nodeConfigs.forEach(function (node) {
            if (!node.card || !node.socket) return;
            const connected = drawnLength >= node.pathLength;
            node.card.classList.toggle("is-connected", connected);
            node.socket.classList.toggle("is-connected", connected);
            if (node.statusText) {
                node.statusText.textContent = connected ? "CONNECTED" : "STANDBY";
            }
        });

        // Bottom CTA socket & green glow
        const bottomConnected = drawnLength >= bottomLength;
        if (bottomSocket) bottomSocket.classList.toggle("is-connected", bottomConnected);
        if (finalCtaBtn) finalCtaBtn.classList.toggle("is-energized", bottomConnected);
        if (bottomLabel) {
            bottomLabel.textContent = bottomConnected
                ? "TERMINAL_SOCKET // ENERGIZED"
                : "TERMINAL_SOCKET // AWAITING_SIGNAL";
            bottomLabel.style.color = bottomConnected ? "#10B981" : "#9CA3AF";
        }
    }

    function requestCableUpdate() {
        if (!rafPending) {
            rafPending = true;
            window.requestAnimationFrame(updateCableOnScroll);
        }
    }

    window.addEventListener("scroll", requestCableUpdate, { passive: true });
    window.addEventListener("resize", rebuildPipelinePath, { passive: true });

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", rebuildPipelinePath);
    } else {
        rebuildPipelinePath();
    }
    window.addEventListener("load", rebuildPipelinePath);

    // Featured Public Workflows Filter Bar (All / Verified / Community)
    const filterButtons = document.querySelectorAll(".tch-filter-btn");
    const chainCards = document.querySelectorAll(".tch-chain-card");

    filterButtons.forEach(function (btn) {
        btn.addEventListener("click", function () {
            const selected = btn.getAttribute("data-filter");
            filterButtons.forEach(function (b) { b.classList.remove("is-active"); });
            btn.classList.add("is-active");

            chainCards.forEach(function (card) {
                const status = card.getAttribute("data-verified");
                const show = selected === "all" || status === selected;
                card.classList.toggle("is-hidden", !show);
            });

            window.requestAnimationFrame(rebuildPipelinePath);
        });
    });
})();
