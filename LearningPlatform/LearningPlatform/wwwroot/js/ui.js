// Codex UI helpers — vanilla JS, no dependencies.
// Supports: sidebar drawer, dropdowns, modals, dismissible alerts, password reveal, toasts.
(function () {
    "use strict";

    const body = document.body;

    // ---------- Sidebar drawer (tablet / mobile) ----------
    function setSidebar(open) {
        body.classList.toggle("sidebar-open", open);
        document.querySelectorAll("[data-sidebar-toggle]").forEach(b => b.setAttribute("aria-expanded", String(open)));
    }

    // ---------- Dropdowns ----------
    function closeDropdowns(except) {
        document.querySelectorAll("[data-dropdown].is-open").forEach(dd => {
            if (dd === except) return;
            dd.classList.remove("is-open");
            const menu = dd.querySelector(".dropdown-menu");
            const trigger = dd.querySelector("[data-dropdown-toggle]");
            if (menu) menu.hidden = true;
            if (trigger) trigger.setAttribute("aria-expanded", "false");
        });
    }

    function toggleDropdown(dd) {
        const open = !dd.classList.contains("is-open");
        closeDropdowns(dd);
        dd.classList.toggle("is-open", open);
        const menu = dd.querySelector(".dropdown-menu");
        const trigger = dd.querySelector("[data-dropdown-toggle]");
        if (menu) menu.hidden = !open;
        if (trigger) trigger.setAttribute("aria-expanded", String(open));
    }

    // ---------- Modals ----------
    let lastFocus = null;

    function openModal(id) {
        const modal = document.getElementById(id);
        if (!modal) return;
        lastFocus = document.activeElement;
        modal.hidden = false;
        body.classList.add("modal-open");
        const focusTarget = modal.querySelector("[data-modal-initial-focus]") || modal.querySelector("button, a, input");
        if (focusTarget) focusTarget.focus();
    }

    function closeModal(modal) {
        if (!modal) return;
        modal.hidden = true;
        if (!document.querySelector(".modal-backdrop:not([hidden])")) body.classList.remove("modal-open");
        if (lastFocus) lastFocus.focus();
    }

    // ---------- Toasts ----------
    window.CodexUI = {
        toast(title, message, type) {
            let region = document.querySelector(".toast-region");
            if (!region) {
                region = document.createElement("div");
                region.className = "toast-region";
                region.setAttribute("aria-live", "polite");
                body.appendChild(region);
            }
            const el = document.createElement("div");
            el.className = "alert alert-" + (type || "success");
            el.setAttribute("role", "status");
            const b = document.createElement("div");
            b.className = "alert-body";
            const t = document.createElement("p"); t.className = "alert-title"; t.textContent = title;
            const m = document.createElement("p"); m.className = "alert-message"; m.textContent = message || "";
            b.append(t, m);
            el.appendChild(b);
            region.appendChild(el);
            setTimeout(() => el.remove(), 5000);
        },
        openModal,
        closeModal: id => closeModal(document.getElementById(id))
    };

    // ---------- Delegated events ----------
    document.addEventListener("click", function (e) {
        const t = e.target;

        if (t.closest("[data-sidebar-toggle]")) { setSidebar(!body.classList.contains("sidebar-open")); return; }
        if (t.closest("[data-sidebar-close]")) { setSidebar(false); return; }

        const ddToggle = t.closest("[data-dropdown-toggle]");
        if (ddToggle) { e.preventDefault(); toggleDropdown(ddToggle.closest("[data-dropdown]")); return; }
        if (!t.closest("[data-dropdown]")) closeDropdowns();

        const opener = t.closest("[data-modal-open]");
        if (opener) { e.preventDefault(); openModal(opener.getAttribute("data-modal-open")); return; }

        if (t.closest("[data-modal-close]")) { closeModal(t.closest(".modal-backdrop")); return; }
        if (t.classList.contains("modal-backdrop")) { closeModal(t); return; }

        const dismiss = t.closest("[data-dismiss]");
        if (dismiss) { const a = dismiss.closest(".alert"); if (a) a.remove(); return; }

        const reveal = t.closest("[data-password-toggle]");
        if (reveal) {
            const input = reveal.parentElement.querySelector("input");
            if (input) {
                const show = input.type === "password";
                input.type = show ? "text" : "password";
                reveal.setAttribute("aria-pressed", String(show));
                reveal.setAttribute("aria-label", show ? "Hide password" : "Show password");
            }
            return;
        }

        const roleBtn = t.closest("[data-role-option]");
        if (roleBtn) {
            const container = roleBtn.closest("[data-role-switcher]");
            if (!container) return;
            const role = roleBtn.getAttribute("data-role-option");
            const roleInput = container.querySelector("[data-role-input]");
            if (roleInput) roleInput.value = role;

            container.querySelectorAll("[data-role-option]").forEach(btn => {
                const active = btn === roleBtn;
                btn.classList.toggle("is-active", active);
                btn.setAttribute("aria-pressed", String(active));
                btn.textContent = (active ? "✓ " : "") + btn.getAttribute("data-role-option");
            });

            container.querySelectorAll("[data-role-panel]").forEach(panel => {
                const match = panel.getAttribute("data-role-panel") === role;
                panel.hidden = !match;
                panel.disabled = !match;
            });

            const submitBtn = container.querySelector("[data-role-submit]");
            if (submitBtn) submitBtn.textContent = "Create " + role + " account →";
            return;
        }

        // Star-rating picker (Student Course Review)
        const starBtn = t.closest("[data-star-value]");
        if (starBtn) {
            const picker = starBtn.closest("[data-star-picker]");
            if (!picker) return;
            const val = Number(starBtn.getAttribute("data-star-value"));
            const input = picker.querySelector("[data-star-input]");
            if (input) input.value = String(val);
            picker.querySelectorAll("[data-star-value]").forEach(btn => {
                const active = Number(btn.getAttribute("data-star-value")) <= val;
                btn.classList.toggle("is-active", active);
                btn.setAttribute("aria-pressed", String(active));
            });
            return;
        }
    });

    // Conditional Teacher/TA target dropdown on Student Complaints (Decision 6C)
    document.addEventListener("change", function (e) {
        const typeSelect = e.target.closest("[data-complaint-type]");
        if (!typeSelect) return;
        const form = typeSelect.closest("[data-complaint-form]");
        if (!form) return;
        const selected = typeSelect.value;
        form.querySelectorAll("[data-complaint-target]").forEach(group => {
            group.hidden = group.getAttribute("data-complaint-target") !== selected;
        });
    });

    document.addEventListener("keydown", function (e) {
        if (e.key !== "Escape") return;
        closeDropdowns();
        document.querySelectorAll(".modal-backdrop:not([hidden])").forEach(closeModal);
        setSidebar(false);
    });
})();

// ---------- 6-Second Dismissible Toast + In-Place AJAX Module Enrollment ----------
(function () {
    "use strict";

    function getToastContainer() {
        let el = document.querySelector(".codex-toast-container");
        if (!el) {
            el = document.createElement("div");
            el.className = "codex-toast-container";
            el.setAttribute("aria-live", "polite");
            el.setAttribute("aria-atomic", "true");
            document.body.appendChild(el);
        }
        return el;
    }

    window.showToast = function (message, type) {
        if (!message) return;
        const kind = (type === "warning" || type === "error") ? type : "success";
        const icon = kind === "success" ? "✓" : kind === "warning" ? "!" : "✕";

        const container = getToastContainer();
        const toast = document.createElement("div");
        toast.className = "codex-toast codex-toast--" + kind;
        toast.setAttribute("role", "status");

        const iconEl = document.createElement("span");
        iconEl.className = "codex-toast-icon";
        iconEl.setAttribute("aria-hidden", "true");
        iconEl.textContent = icon;

        const msgEl = document.createElement("span");
        msgEl.className = "codex-toast-msg";
        msgEl.textContent = message;

        const closeBtn = document.createElement("button");
        closeBtn.type = "button";
        closeBtn.className = "codex-toast-close";
        closeBtn.setAttribute("aria-label", "Close notification");
        closeBtn.innerHTML = "&times;";

        toast.appendChild(iconEl);
        toast.appendChild(msgEl);
        toast.appendChild(closeBtn);
        container.appendChild(toast);

        requestAnimationFrame(function () {
            toast.classList.add("is-visible");
        });

        let dismissed = false;
        const timer = setTimeout(dismiss, 6000);

        function dismiss() {
            if (dismissed) return;
            dismissed = true;
            clearTimeout(timer);
            toast.classList.remove("is-visible");
            toast.classList.add("is-hiding");
            setTimeout(function () {
                if (toast.parentNode) toast.parentNode.removeChild(toast);
            }, 240);
        }

        closeBtn.addEventListener("click", dismiss);
    };

    document.addEventListener("DOMContentLoaded", function () {
        const carrier = document.querySelector("[data-server-toast]");
        if (carrier) {
            const msg = carrier.getAttribute("data-toast-message");
            const type = carrier.getAttribute("data-toast-type") || "success";
            if (msg) window.showToast(msg, type);
        }
    });

    // Global AJAX handler for [data-enroll-form]
    document.addEventListener("submit", async function (e) {
        const form = e.target.closest("[data-enroll-form]");
        if (!form) return;
        e.preventDefault();

        const btn = form.querySelector('button[type="submit"]');
        const originalText = btn ? btn.textContent : "";
        if (btn) {
            btn.disabled = true;
            btn.textContent = "Enrolling...";
        }

        try {
            const formData = new FormData(form);
            const resp = await fetch(form.action, {
                method: "POST",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "application/json"
                },
                body: formData
            });

            if (resp.redirected && resp.url && resp.url.includes("/Account/Login")) {
                window.location.href = resp.url;
                return;
            }

            const data = await resp.json();
            if (data.status === "Success" || data.status === "AlreadyEnrolled") {
                const toastType = data.status === "Success" ? "success" : "warning";
                window.showToast(data.message, toastType);

                const link = document.createElement("a");
                link.className = "btn btn-secondary btn-sm";
                link.href = data.learningUrl || ("/Student/Learning/Module/" + data.moduleId);
                link.textContent = "Go to Module \u2192";
                form.replaceWith(link);
            } else {
                window.showToast(data.message || "Could not enroll in this module.", "error");
                if (btn) {
                    btn.disabled = false;
                    btn.textContent = originalText;
                }
            }
        } catch {
            window.showToast("Could not complete enrollment right now. Please try again.", "error");
            if (btn) {
                btn.disabled = false;
                btn.textContent = originalText;
            }
        }
    });
})();
