// Codex Student Lesson Player — Official YouTube IFrame Player API integration.
// Unlocks Lesson Quiz, Assignment, and Next Lesson when YT.PlayerState.PLAYING fires.
(function () {
    "use strict";

    const playerEl = document.getElementById("yt-lesson-player");
    const lessonRoot = document.querySelector("[data-yt-lesson]");
    if (!playerEl || !lessonRoot) return;

    const lessonId = playerEl.getAttribute("data-lesson-id");
    const markUrl = playerEl.getAttribute("data-mark-url");
    const initialVideoId = playerEl.getAttribute("data-video-id");
    const totalVideos = Number(playerEl.getAttribute("data-total-videos") || "1");

    const startedVideos = new Set();
    let currentVideoId = initialVideoId;
    let player = null;

    // Prevent clicking locked Quiz/Assignment/Next Lesson actions before playback starts
    lessonRoot.addEventListener("click", function (e) {
        const action = e.target.closest("[data-gate-action]");
        if (action && action.getAttribute("aria-disabled") === "true") {
            e.preventDefault();
        }
    });

    function getAntiForgeryToken() {
        const input = document.querySelector("#yt-antiforgery-form input[name='__RequestVerificationToken']");
        return input ? input.value : "";
    }

    function unlockLessonActions() {
        lessonRoot.setAttribute("data-unlocked", "true");
        const box = lessonRoot.querySelector("[data-gate-box]");
        if (box) box.classList.add("is-unlocked");

        const msg = lessonRoot.querySelector("[data-gate-message]");
        if (msg) msg.textContent = "Video playback started — your quiz, assignment, and next lesson are unlocked.";

        const statusBadge = lessonRoot.querySelector("[data-yt-status]");
        if (statusBadge) {
            statusBadge.className = "badge badge-success";
            statusBadge.textContent = "✓ Playback started";
        }

        lessonRoot.querySelectorAll("[data-gate-action]").forEach(a => {
            a.classList.remove("is-disabled");
            a.setAttribute("aria-disabled", "false");
        });
    }

    function reportVideoStarted(videoId) {
        if (!videoId || startedVideos.has(videoId)) return;
        startedVideos.add(videoId);

        if (startedVideos.size >= totalVideos || totalVideos <= 1) {
            unlockLessonActions();
        }

        if (!markUrl) return;
        const body = new URLSearchParams({ lessonId: lessonId || "", videoId });
        fetch(markUrl, {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "RequestVerificationToken": getAntiForgeryToken()
            },
            body: body.toString()
        }).catch(function () {
            // Non-blocking preview fallback; UI stays unlocked.
        });
    }

    function showPlayerError(code) {
        const errorBox = lessonRoot.querySelector("[data-yt-error]");
        const errorText = lessonRoot.querySelector("[data-yt-error-text]");
        if (!errorBox) return;
        if (errorText) {
            if (code === 101 || code === 150) {
                errorText.textContent = "Embedding is disabled for this video by its uploader. Please notify your teacher.";
            } else {
                errorText.textContent = "This video could not be loaded right now. Please try again later or notify your teacher.";
            }
        }
        errorBox.hidden = false;
    }

    function initPlayer() {
        if (!initialVideoId || !window.YT || !window.YT.Player) return;
        player = new window.YT.Player("yt-lesson-player", {
            videoId: initialVideoId,
            playerVars: {
                rel: 0,
                modestbranding: 1
            },
            events: {
                onStateChange: function (event) {
                    if (event.data === window.YT.PlayerState.PLAYING) {
                        reportVideoStarted(currentVideoId);
                    }
                },
                onError: function (event) {
                    showPlayerError(event.data);
                }
            }
        });
    }

    // Multi-video switcher support
    lessonRoot.addEventListener("click", function (e) {
        const btn = e.target.closest("[data-yt-switch]");
        if (!btn) return;
        const nextId = btn.getAttribute("data-yt-switch");
        if (!nextId) return;

        currentVideoId = nextId;
        lessonRoot.querySelectorAll("[data-yt-switch]").forEach(b => {
            const active = b === btn;
            b.classList.toggle("is-active", active);
            b.setAttribute("aria-selected", String(active));
        });

        const heading = lessonRoot.querySelector(".video-stage h2");
        const title = btn.getAttribute("data-yt-title");
        if (heading && title) heading.textContent = title;

        const errorBox = lessonRoot.querySelector("[data-yt-error]");
        if (errorBox) errorBox.hidden = true;

        if (player && typeof player.loadVideoById === "function") {
            player.loadVideoById(nextId);
        }
    });

    // Load YouTube IFrame Player API script once
    if (window.YT && window.YT.Player) {
        initPlayer();
    } else {
        const prevReady = window.onYouTubeIframeAPIReady;
        window.onYouTubeIframeAPIReady = function () {
            if (typeof prevReady === "function") prevReady();
            initPlayer();
        };
        if (!document.querySelector("script[src='https://www.youtube.com/iframe_api']")) {
            const tag = document.createElement("script");
            tag.src = "https://www.youtube.com/iframe_api";
            document.head.appendChild(tag);
        }
    }
})();
