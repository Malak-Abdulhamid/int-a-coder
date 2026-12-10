// Codex Teachers Directory — live client-side filtering & accessible profile preview modal.
(function () {
    "use strict";

    const dataEl = document.getElementById("teachers-directory-data");
    const grid = document.querySelector("[data-teachers-grid]");
    if (!dataEl || !grid) return;

    let teachers = [];
    try {
        teachers = JSON.parse(dataEl.textContent || "[]");
    } catch {
        teachers = [];
    }
    const byId = new Map(teachers.map(t => [String(t.teacherId), t]));

    const searchInput = document.querySelector("[data-teachers-search]");
    const gradeSelect = document.querySelector("[data-teachers-grade]");
    const countEl = document.querySelector("[data-teachers-count]");
    const emptyEl = document.querySelector("[data-teachers-empty]");
    const cards = Array.from(grid.querySelectorAll("[data-teacher-card]"));
    const totalCount = cards.length;

    function applyFilters() {
        const q = (searchInput ? searchInput.value : "").trim().toLowerCase();
        const grade = (gradeSelect ? gradeSelect.value : "").trim().toLowerCase();

        let visible = 0;
        cards.forEach(function (card) {
            const blob = card.getAttribute("data-search") || "";
            const grades = (card.getAttribute("data-grades") || "").toLowerCase().split("|");

            const matchQ = !q || blob.indexOf(q) !== -1;
            const matchG = !grade || grades.indexOf(grade) !== -1;

            const show = matchQ && matchG;
            card.hidden = !show;
            if (show) visible++;
        });

        if (countEl) {
            countEl.textContent = "Showing " + visible + " of " + totalCount + " teachers";
        }
        if (emptyEl) {
            emptyEl.hidden = visible > 0;
        }
    }

    if (searchInput) searchInput.addEventListener("input", applyFilters);
    if (gradeSelect) gradeSelect.addEventListener("change", applyFilters);

    document.querySelectorAll("[data-teachers-reset]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            if (searchInput) searchInput.value = "";
            if (gradeSelect) gradeSelect.value = "";
            applyFilters();
            if (searchInput) searchInput.focus();
        });
    });

    // Modal preview
    const modalBackdrop = document.querySelector("[data-teacher-modal]");
    const modalMonogram = modalBackdrop && modalBackdrop.querySelector("[data-modal-monogram]");
    const modalAvatar = modalBackdrop && modalBackdrop.querySelector("[data-modal-avatar]");
    const modalInitials = modalBackdrop && modalBackdrop.querySelector("[data-modal-initials]");
    const modalName = modalBackdrop && modalBackdrop.querySelector("[data-modal-name]");
    const modalTitle = modalBackdrop && modalBackdrop.querySelector("[data-modal-title]");
    const modalStats = modalBackdrop && modalBackdrop.querySelector("[data-modal-stats]");
    const modalBio = modalBackdrop && modalBackdrop.querySelector("[data-modal-bio]");
    const modalGradesWrap = modalBackdrop && modalBackdrop.querySelector("[data-modal-grades-wrap]");
    const modalTags = modalBackdrop && modalBackdrop.querySelector("[data-modal-tags]");
    const modalCourses = modalBackdrop && modalBackdrop.querySelector("[data-modal-courses]");

    function openModal(teacher) {
        if (!modalBackdrop || !teacher) return;

        if (modalMonogram) {
            modalMonogram.classList.remove("is-mint", "is-peach", "is-slate");
            modalMonogram.classList.add("is-" + (teacher.accentVariant || "mint"));
        }
        if (modalInitials) modalInitials.textContent = teacher.initials || "T";

        if (modalAvatar) {
            if (teacher.avatarUrl) {
                modalAvatar.src = teacher.avatarUrl;
                modalAvatar.alt = teacher.fullName || "";
                modalAvatar.style.display = "block";
                if (modalInitials) modalInitials.style.display = "none";
                modalAvatar.onerror = function () {
                    modalAvatar.style.display = "none";
                    if (modalInitials) modalInitials.style.display = "inline";
                };
            } else {
                modalAvatar.src = "";
                modalAvatar.style.display = "none";
                if (modalInitials) modalInitials.style.display = "inline";
            }
        }

        if (modalName) modalName.textContent = teacher.fullName || "";
        if (modalTitle) modalTitle.textContent = teacher.title || "";
        if (modalBio) modalBio.textContent = teacher.bio || "";

        if (modalStats) {
            const parts = [
                '<span class="badge badge-neutral">' + teacher.coursesCount + (teacher.coursesCount === 1 ? ' course' : ' courses') + '</span>'
            ];
            if (teacher.experienceYears > 0) {
                parts.push('<span class="badge badge-neutral">' + teacher.experienceYears + ' yrs experience</span>');
            }
            if (teacher.reviewsCount > 0) {
                parts.push('<span class="badge badge-warning">&#9733; ' + Number(teacher.averageRating).toFixed(1) + ' (' + teacher.reviewsCount + ')</span>');
            } else {
                parts.push('<span class="badge badge-info">New</span>');
            }
            modalStats.innerHTML = parts.join("");
        }

        if (modalTags && modalGradesWrap) {
            modalTags.innerHTML = "";
            const grades = teacher.grades || [];
            modalGradesWrap.hidden = grades.length === 0;
            grades.forEach(function (g) {
                const span = document.createElement("span");
                span.className = "badge badge-neutral";
                span.textContent = g;
                modalTags.appendChild(span);
            });
        }

        if (modalCourses) {
            modalCourses.innerHTML = "";
            const courses = teacher.publishedCourses || [];
            if (courses.length === 0) {
                const li = document.createElement("li");
                li.className = "meta";
                li.textContent = "No published courses yet.";
                modalCourses.appendChild(li);
            } else {
                courses.forEach(function (c) {
                    const li = document.createElement("li");
                    const a = document.createElement("a");
                    a.href = "/Courses/Details/" + c.courseId;
                    a.textContent = c.courseTitle + (c.grade ? " (" + c.grade + ")" : "");
                    li.appendChild(a);
                    modalCourses.appendChild(li);
                });
            }
        }

        modalBackdrop.hidden = false;
        document.body.style.overflow = "hidden";
    }

    function closeModal() {
        if (!modalBackdrop || modalBackdrop.hidden) return;
        modalBackdrop.hidden = true;
        document.body.style.overflow = "";
    }

    document.addEventListener("click", function (e) {
        const trigger = e.target.closest("[data-teacher-preview]");
        if (trigger) {
            const id = trigger.getAttribute("data-teacher-preview");
            openModal(byId.get(String(id)));
            return;
        }
        if (e.target.closest("[data-teacher-modal-close]") || e.target === modalBackdrop) {
            closeModal();
        }
    });

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") closeModal();
    });
})();
