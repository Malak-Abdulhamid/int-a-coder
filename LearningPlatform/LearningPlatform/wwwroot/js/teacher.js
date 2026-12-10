// Codex Teacher helpers — Live YouTube URL-to-Video-ID preview + Quiz Builder dynamic question rows.
(function () {
    "use strict";

    const YT_REGEX = /(?:youtube\.com\/(?:watch\?(?:.*&)?v=|embed\/|shorts\/)|youtu\.be\/)([A-Za-z0-9_-]{11})/i;

    // 1. Live YouTube embed preview in Lesson & Video Editor
    const urlInput = document.querySelector("[data-yt-url-input]");
    if (urlInput) {
        const previewBox = document.querySelector("[data-yt-preview-box]");
        const iframe = document.querySelector("[data-yt-preview-iframe]");
        const emptyMsg = document.querySelector("[data-yt-preview-empty]");
        const hint = document.querySelector("[data-yt-url-hint]");

        function updatePreview() {
            const raw = (urlInput.value || "").trim();
            if (!raw) {
                if (previewBox) previewBox.hidden = true;
                if (emptyMsg) emptyMsg.hidden = false;
                if (iframe) iframe.src = "";
                if (hint) hint.textContent = "Supports watch?v=, youtu.be/, embed/, and shorts/ URLs.";
                return;
            }
            const match = raw.match(YT_REGEX);
            if (match && match[1]) {
                if (iframe) iframe.src = "https://www.youtube.com/embed/" + match[1] + "?rel=0&modestbranding=1";
                if (previewBox) previewBox.hidden = false;
                if (emptyMsg) emptyMsg.hidden = true;
                if (hint) hint.textContent = "✓ Valid YouTube Video ID: " + match[1];
            } else {
                if (previewBox) previewBox.hidden = true;
                if (emptyMsg) emptyMsg.hidden = false;
                if (iframe) iframe.src = "";
                if (hint) hint.textContent = "Enter a valid YouTube link (watch?v=, youtu.be/, embed/, or shorts/).";
            }
        }

        urlInput.addEventListener("input", updatePreview);
        urlInput.addEventListener("change", updatePreview);
    }

    // 2. Dynamic add/remove question & MCQ choice rows in Quiz Builder
    const quizBuilder = document.querySelector("[data-quiz-builder]");
    if (quizBuilder) {
        const list = quizBuilder.querySelector("[data-qb-questions]");

        const totalMarksInput = quizBuilder.querySelector("[data-qb-total-marks]");
        const allocatedDisplay = quizBuilder.querySelector("[data-qb-allocated]");

        function updateAllocatedMarks() {
            if (!allocatedDisplay || !list) return;
            const total = parseFloat(totalMarksInput ? totalMarksInput.value : "0") || 0;
            let sum = 0;
            list.querySelectorAll('input[name$=".Marks"]').forEach(function (inp) {
                const v = parseFloat(inp.value);
                if (!isNaN(v) && v > 0) sum += v;
            });
            allocatedDisplay.textContent = "Allocated: " + sum.toFixed(2) + " / " + total.toFixed(2);
            const mismatch = list.querySelectorAll("[data-qb-question]").length > 0 && Math.abs(sum - total) > 0.001;
            allocatedDisplay.style.color = mismatch ? "var(--color-danger, #c62828)" : "";
            allocatedDisplay.style.fontWeight = mismatch ? "600" : "";
        }

        function setChoicesEnabled(choicesWrap, enabled) {
            if (!choicesWrap) return;
            choicesWrap.hidden = !enabled;
            choicesWrap.querySelectorAll("input").forEach(function (inp) {
                inp.disabled = !enabled;
                if (!enabled) inp.removeAttribute("required");
            });
        }

        function createChoiceRow(qIdx, cIdx, isCorrect) {
            const row = document.createElement("div");
            row.className = "qb-choice-row";
            row.setAttribute("data-qb-choice", "");
            row.innerHTML =
                '<label class="row" style="gap:6px;white-space:nowrap">' +
                '<input type="checkbox" name="Questions[' + qIdx + '].Choices[' + cIdx + '].IsCorrect" value="true"' + (isCorrect ? ' checked' : '') + ' aria-label="Model answer" />' +
                '<span class="meta">Correct</span></label>' +
                '<input class="form-control" name="Questions[' + qIdx + '].Choices[' + cIdx + '].Text" placeholder="Choice text" />' +
                '<button type="button" class="btn btn-ghost btn-sm" data-qb-remove-choice title="Remove choice">&times;</button>';
            return row;
        }

        function reindexQuestions() {
            if (!list) return;
            const cards = list.querySelectorAll("[data-qb-question]");
            cards.forEach(function (card, qIdx) {
                const title = card.querySelector("[data-qb-question-title]") || card.querySelector("h2");
                if (title) title.textContent = "Question " + (qIdx + 1);

                const prompt = card.querySelector('input[name$=".Prompt"]');
                if (prompt) prompt.name = "Questions[" + qIdx + "].Prompt";

                const typeSel = card.querySelector('select[name$=".QuestionType"]');
                if (typeSel) typeSel.name = "Questions[" + qIdx + "].QuestionType";

                const marks = card.querySelector('input[name$=".Marks"]');
                if (marks) marks.name = "Questions[" + qIdx + "].Marks";

                const choices = card.querySelectorAll("[data-qb-choice]");
                choices.forEach(function (choiceRow, cIdx) {
                    const cb = choiceRow.querySelector('input[type="checkbox"]');
                    if (cb) cb.name = "Questions[" + qIdx + "].Choices[" + cIdx + "].IsCorrect";
                    const txt = choiceRow.querySelector('input[type="text"], input:not([type])');
                    if (txt) txt.name = "Questions[" + qIdx + "].Choices[" + cIdx + "].Text";
                });
            });
        }

        quizBuilder.addEventListener("click", function (e) {
            if (e.target.closest("[data-qb-remove-question]")) {
                const card = e.target.closest("[data-qb-question]");
                if (card) {
                    card.remove();
                    reindexQuestions();
                    updateAllocatedMarks();
                }
                return;
            }

            if (e.target.closest("[data-qb-add-choice]")) {
                const card = e.target.closest("[data-qb-question]");
                const choicesList = card && card.querySelector("[data-qb-choices-list]");
                if (card && choicesList) {
                    const qIdx = Array.prototype.indexOf.call(list.querySelectorAll("[data-qb-question]"), card);
                    const cIdx = choicesList.querySelectorAll("[data-qb-choice]").length;
                    choicesList.appendChild(createChoiceRow(qIdx, cIdx, false));
                    reindexQuestions();
                }
                return;
            }

            if (e.target.closest("[data-qb-remove-choice]")) {
                const card = e.target.closest("[data-qb-question]");
                const choicesList = card && card.querySelector("[data-qb-choices-list]");
                const row = e.target.closest("[data-qb-choice]");
                if (choicesList && row && choicesList.querySelectorAll("[data-qb-choice]").length > 2) {
                    row.remove();
                    reindexQuestions();
                }
                return;
            }

            if (e.target.closest("[data-qb-add-question]") && list) {
                const idx = list.querySelectorAll("[data-qb-question]").length;
                const el = document.createElement("section");
                el.className = "qb-question stack";
                el.setAttribute("data-qb-question", "");
                el.innerHTML =
                    '<div class="row" style="justify-content:space-between">' +
                    '<h2 class="h3" data-qb-question-title>Question ' + (idx + 1) + '</h2>' +
                    '<button type="button" class="btn btn-ghost btn-sm" data-qb-remove-question>Remove</button>' +
                    '</div>' +
                    '<div class="grid grid-3">' +
                    '<div class="form-group" style="grid-column:span 2"><label class="form-label">Prompt</label>' +
                    '<input class="form-control" name="Questions[' + idx + '].Prompt" placeholder="Enter question prompt..." /></div>' +
                    '<div class="form-group"><label class="form-label">Type &amp; Marks</label><div class="row">' +
                    '<select class="form-select" name="Questions[' + idx + '].QuestionType" data-qb-type style="flex:1"><option value="MCQ">MCQ</option><option value="Written">Written</option></select>' +
                    '<input class="form-control" type="number" name="Questions[' + idx + '].Marks" value="2" min="0.5" step="any" data-qb-marks style="width:84px" />' +
                    '</div></div></div>' +
                    '<div class="stack" data-qb-choices>' +
                    '<p class="meta">Choices (check the model answer)</p>' +
                    '<div class="stack" data-qb-choices-list></div>' +
                    '<div><button type="button" class="btn btn-secondary btn-sm" data-qb-add-choice>+ Add choice</button></div>' +
                    '</div>';
                const choicesList = el.querySelector("[data-qb-choices-list]");
                choicesList.appendChild(createChoiceRow(idx, 0, true));
                choicesList.appendChild(createChoiceRow(idx, 1, false));
                list.appendChild(el);
                reindexQuestions();
                updateAllocatedMarks();
            }
        });

        quizBuilder.addEventListener("input", function (e) {
            if (e.target.matches('[data-qb-total-marks], [data-qb-marks], input[name$=".Marks"]')) {
                updateAllocatedMarks();
            }
        });

        quizBuilder.addEventListener("change", function (e) {
            if (e.target.matches('[data-qb-total-marks], [data-qb-marks], input[name$=".Marks"]')) {
                updateAllocatedMarks();
                return;
            }
            const typeSel = e.target.closest("[data-qb-type]");
            if (!typeSel) return;
            const card = typeSel.closest("[data-qb-question]");
            const choicesWrap = card && card.querySelector("[data-qb-choices]");
            if (!choicesWrap) return;
            const isMcq = typeSel.value === "MCQ";
            setChoicesEnabled(choicesWrap, isMcq);
            if (isMcq) {
                const choicesList = choicesWrap.querySelector("[data-qb-choices-list]");
                if (choicesList && choicesList.querySelectorAll("[data-qb-choice]").length < 2) {
                    const qIdx = Array.prototype.indexOf.call(list.querySelectorAll("[data-qb-question]"), card);
                    while (choicesList.querySelectorAll("[data-qb-choice]").length < 2) {
                        const cIdx = choicesList.querySelectorAll("[data-qb-choice]").length;
                        choicesList.appendChild(createChoiceRow(qIdx, cIdx, cIdx === 0));
                    }
                    reindexQuestions();
                }
            }
        });

        updateAllocatedMarks();
    }

    // 3. Live cover image preview & URL load check in Course Create/Edit
    const coverUploader = document.querySelector("[data-cover-uploader]");
    if (coverUploader) {
        const fileInput = coverUploader.querySelector("[data-cover-file]");
        const urlInputCover = coverUploader.querySelector("[data-cover-url]");
        const previewWrap = coverUploader.querySelector("[data-cover-preview-wrap]");
        const previewImg = coverUploader.querySelector("[data-cover-preview]");
        const urlWarn = coverUploader.querySelector("[data-cover-url-warn]");

        if (previewImg) {
            previewImg.addEventListener("load", function () {
                if (urlWarn) urlWarn.hidden = true;
                if (previewWrap) previewWrap.hidden = false;
            });
            previewImg.addEventListener("error", function () {
                if (previewWrap) previewWrap.hidden = true;
                if (urlWarn && urlInputCover && urlInputCover.value.trim()) {
                    urlWarn.hidden = false;
                }
            });
        }

        if (fileInput && previewImg && previewWrap) {
            fileInput.addEventListener("change", function () {
                const f = fileInput.files && fileInput.files[0];
                if (urlWarn) urlWarn.hidden = true;
                if (!f) return;
                previewImg.src = URL.createObjectURL(f);
                previewWrap.hidden = false;
            });
        }

        if (urlInputCover && previewImg && previewWrap) {
            urlInputCover.addEventListener("input", function () {
                if (fileInput && fileInput.files && fileInput.files.length > 0) return;
                const val = urlInputCover.value.trim();
                if (!val) {
                    previewWrap.hidden = true;
                    if (urlWarn) urlWarn.hidden = true;
                    return;
                }
                previewImg.src = val;
            });
        }
    }

    // 4. Live Teacher Profile Picture preview + 5 MB client-side validation
    const avatarUploader = document.querySelector("[data-avatar-uploader]");
    if (avatarUploader) {
        const fileInput = avatarUploader.querySelector("[data-avatar-file]");
        const previewImg = avatarUploader.querySelector("[data-avatar-preview]");
        const initialsEl = avatarUploader.querySelector("[data-avatar-initials]");
        const errEl = avatarUploader.querySelector("[data-avatar-error]");
        const MAX_BYTES = 5 * 1024 * 1024;
        const ALLOWED = ["image/jpeg", "image/png", "image/webp", "image/gif"];

        if (fileInput) {
            fileInput.addEventListener("change", function () {
                if (errEl) { errEl.hidden = true; errEl.textContent = ""; }
                const f = fileInput.files && fileInput.files[0];
                if (!f) return;

                if (f.size > MAX_BYTES) {
                    if (errEl) {
                        errEl.textContent = "Profile picture must not exceed 5 MB.";
                        errEl.hidden = false;
                    }
                    fileInput.value = "";
                    return;
                }
                if (ALLOWED.indexOf(f.type) === -1) {
                    if (errEl) {
                        errEl.textContent = "Profile picture must be a JPG, PNG, WEBP, or GIF image.";
                        errEl.hidden = false;
                    }
                    fileInput.value = "";
                    return;
                }

                if (previewImg) {
                    previewImg.src = URL.createObjectURL(f);
                    previewImg.style.display = "block";
                }
                if (initialsEl) initialsEl.style.display = "none";
            });
        }
    }
})();
