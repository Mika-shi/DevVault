(() => {
  const htmlEl = document.documentElement;
  const savedTheme = localStorage.getItem("devvault-theme") || "dark";
  htmlEl.setAttribute("data-theme", savedTheme);

  const themeBtn = document.getElementById("themeToggleBtn");
  themeBtn?.addEventListener("click", () => {
    const next = htmlEl.getAttribute("data-theme") === "dark" ? "light" : "dark";
    htmlEl.setAttribute("data-theme", next);
    localStorage.setItem("devvault-theme", next);
  });

  // Toast helper
  const toastEl = document.getElementById("toast");
  let toastTimer = null;
  function showToast(msg) {
    if (!toastEl || !msg) return;
    toastEl.textContent = msg;
    toastEl.classList.remove("hidden");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toastEl.classList.add("hidden"), 2600);
  }

  const serverToast = document.querySelector(".server-toast");
  if (serverToast?.dataset.toastMessage) {
    showToast(serverToast.dataset.toastMessage);
  }

  // Import modal
  const importModal = document.getElementById("importModal");
  document.getElementById("openImportModalBtn")?.addEventListener("click", () => importModal?.classList.remove("hidden"));
  document.getElementById("closeImportModalBtn")?.addEventListener("click", () => importModal?.classList.add("hidden"));
  document.getElementById("cancelImportBtn")?.addEventListener("click", () => importModal?.classList.add("hidden"));
  importModal?.addEventListener("click", (e) => {
    if (e.target === importModal) importModal.classList.add("hidden");
  });

  // Debounce helper
  function debounce(fn, delay = 220) {
    let timer;
    return (...args) => {
      clearTimeout(timer);
      timer = setTimeout(() => fn(...args), delay);
    };
  }

  // Lightweight single-pass syntax highlighter (zero regex collisions on HTML tags)
  function escapeHtml(str) {
    return str
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;");
  }

  function highlightCodeBlocks(root = document) {
    const keywords = "public|private|protected|static|async|await|return|record|class|interface|var|const|let|function|new|if|else|foreach|using|namespace|this|SELECT|FROM|LEFT|JOIN|GROUP|BY|HAVING|ORDER|DESC|LIMIT|AS|WHERE|WORKDIR|COPY|RUN|EXPOSE|ENTRYPOINT|git";

    root.querySelectorAll("code.js-highlight").forEach((el) => {
      if (el.dataset.highlighted === "1") return;
      const raw = el.textContent || "";
      const lang = el.dataset.lang || "";
      const commentPattern = (lang === "docker" || lang === "git")
        ? "(?:\\/\\/[^\\n]*|--[^\\n]*|#[^\\n]*)"
        : "(?:\\/\\/[^\\n]*|--[^\\n]*)";
      const tokenRegex = new RegExp(
        `(${commentPattern})|("(?:\\\\.|[^"\\\\])*"|'(?:\\\\.|[^'\\\\])*')|\\b(${keywords})\\b`,
        "g"
      );

      let out = "";
      let lastIdx = 0;
      for (const match of raw.matchAll(tokenRegex)) {
        const idx = match.index ?? 0;
        if (idx > lastIdx) {
          out += escapeHtml(raw.slice(lastIdx, idx));
        }
        const [full, commentTok, strTok, kwTok] = match;
        if (commentTok) {
          out += `<span class="tok-cm">${escapeHtml(commentTok)}</span>`;
        } else if (strTok) {
          out += `<span class="tok-str">${escapeHtml(strTok)}</span>`;
        } else if (kwTok) {
          out += `<span class="tok-kw">${escapeHtml(kwTok)}</span>`;
        } else {
          out += escapeHtml(full);
        }
        lastIdx = idx + full.length;
      }
      if (lastIdx < raw.length) {
        out += escapeHtml(raw.slice(lastIdx));
      }

      el.innerHTML = out;
      el.dataset.highlighted = "1";
    });
  }

  highlightCodeBlocks();

  // Snippets live filtering
  const snippetForm = document.getElementById("snippetFilterForm");
  const snippetContainer = document.getElementById("snippetGridContainer");
  async function refreshSnippets() {
    if (!snippetForm || !snippetContainer) return;
    const params = new URLSearchParams(new FormData(snippetForm));
    const res = await fetch(`/Snippets/FilterPartial?${params.toString()}`);
    if (!res.ok) return;
    snippetContainer.innerHTML = await res.text();
    highlightCodeBlocks(snippetContainer);
  }

  if (snippetForm) {
    document.getElementById("snippetSearchInput")?.addEventListener("input", debounce(refreshSnippets));
    document.getElementById("snippetLanguageSelect")?.addEventListener("change", refreshSnippets);
    document.getElementById("snippetTagSelect")?.addEventListener("change", refreshSnippets);
    document.getElementById("snippetPinnedCheckbox")?.addEventListener("change", refreshSnippets);
  }

  // Interview live filtering
  const interviewForm = document.getElementById("interviewFilterForm");
  const interviewContainer = document.getElementById("interviewListContainer");
  async function refreshInterviewCards() {
    if (!interviewForm || !interviewContainer) return;
    const params = new URLSearchParams(new FormData(interviewForm));
    const res = await fetch(`/Interview/FilterPartial?${params.toString()}`);
    if (!res.ok) return;
    interviewContainer.innerHTML = await res.text();
  }

  if (interviewForm) {
    document.getElementById("interviewSearchInput")?.addEventListener("input", debounce(refreshInterviewCards));
    document.getElementById("interviewTopicSelect")?.addEventListener("change", refreshInterviewCards);
    document.getElementById("interviewDifficultySelect")?.addEventListener("change", refreshInterviewCards);
    document.getElementById("interviewStatusSelect")?.addEventListener("change", refreshInterviewCards);
  }

  const labels = {
    showAnswer: document.body.dataset.labelShowAnswer || "Show Answer",
    hideAnswer: document.body.dataset.labelHideAnswer || "Hide Answer",
    copy: document.body.dataset.labelCopy || "Copy",
    copied: document.body.dataset.labelCopied || "Copied",
    statuses: {
      ToReview: document.body.dataset.statusToreview || "To Review",
      Learning: document.body.dataset.statusLearning || "Learning",
      Mastered: document.body.dataset.statusMastered || "Mastered"
    }
  };

  // Event delegation for Copy, Pin, Tag click, Answer toggle, Per-Card EN/RU toggle, Status cycle
  document.addEventListener("click", async (e) => {
    const copyBtn = e.target.closest(".js-copy-code");
    if (copyBtn) {
      const card = copyBtn.closest(".snippet-card");
      const codeEl = card?.querySelector("pre code");
      if (!codeEl) return;
      try {
        await navigator.clipboard.writeText(codeEl.textContent || "");
        copyBtn.textContent = "✓";
        setTimeout(() => (copyBtn.textContent = labels.copy), 1500);
        showToast("Copied!");

        const id = copyBtn.dataset.id;
        const res = await fetch(`/Snippets/TrackCopy/${id}`, { method: "POST" });
        if (res.ok) {
          const data = await res.json();
          const counter = card.querySelector(`[data-copy-counter="${id}"]`);
          if (counter) counter.textContent = `${labels.copied} ${data.copyCount}×`;
          const totalStat = document.getElementById("totalCopiesStat");
          if (totalStat) totalStat.textContent = String(Number(totalStat.textContent || "0") + 1);
        }
      } catch {
        showToast("Clipboard permission unavailable.");
      }
      return;
    }

    const pinBtn = e.target.closest(".js-toggle-pin");
    if (pinBtn) {
      const id = pinBtn.dataset.id;
      const res = await fetch(`/Snippets/TogglePin/${id}`, { method: "POST" });
      if (res.ok) {
        const data = await res.json();
        const pinnedStat = document.getElementById("pinnedSnippetsStat");
        if (pinnedStat && typeof data.pinnedCount === "number") {
          pinnedStat.textContent = String(data.pinnedCount);
        }
        await refreshSnippets();
        showToast(data.isPinned ? "★ Pinned" : "☆ Unpinned");
      }
      return;
    }

    const tagBtn = e.target.closest(".js-tag-filter");
    if (tagBtn) {
      const tagSelect = document.getElementById("snippetTagSelect");
      if (tagSelect) {
        tagSelect.value = tagBtn.dataset.tag || "";
        await refreshSnippets();
      }
      return;
    }

    const flipBtn = e.target.closest(".js-flip-card-lang");
    if (flipBtn) {
      const card = flipBtn.closest(".interview-card");
      if (!card) return;
      const nextLang = card.dataset.cardLang === "ru" ? "en" : "ru";
      card.dataset.cardLang = nextLang;
      const topicEl = card.querySelector(".js-card-topic");
      const qEl = card.querySelector(".js-card-question");
      const aEl = card.querySelector(".js-card-answer");
      if (topicEl) topicEl.textContent = nextLang === "ru" ? (card.dataset.topicRu || "") : (card.dataset.topicEn || "");
      if (qEl) qEl.textContent = nextLang === "ru" ? (card.dataset.qRu || "") : (card.dataset.qEn || "");
      if (aEl) aEl.textContent = nextLang === "ru" ? (card.dataset.aRu || "") : (card.dataset.aEn || "");
      flipBtn.textContent = nextLang === "ru" ? "RU → EN" : "EN → RU";
      return;
    }

    const answerBtn = e.target.closest(".js-toggle-answer");
    if (answerBtn) {
      const card = answerBtn.closest(".interview-card");
      const panel = card?.querySelector(".answer-panel");
      if (!panel) return;
      const isHidden = panel.classList.toggle("hidden");
      answerBtn.textContent = isHidden ? labels.showAnswer : labels.hideAnswer;
      return;
    }

    const statusBtn = e.target.closest(".js-cycle-status");
    if (statusBtn) {
      const id = statusBtn.dataset.id;
      const res = await fetch(`/Interview/CycleStatus/${id}`, { method: "POST" });
      if (res.ok) {
        const data = await res.json();
        const masteredEl = document.getElementById("masteredCountStat");
        const toReviewEl = document.getElementById("toReviewCountStat");
        if (masteredEl && typeof data.masteredCount === "number") masteredEl.textContent = String(data.masteredCount);
        if (toReviewEl && typeof data.toReviewCount === "number") toReviewEl.textContent = String(data.toReviewCount);

        const nextLabel = labels.statuses[data.status] || data.status;
        statusBtn.classList.remove("status-toreview", "status-learning", "status-mastered");
        statusBtn.classList.add(`status-${String(data.status).toLowerCase()}`);
        statusBtn.textContent = `↻ ${nextLabel}`;
        showToast(nextLabel);

        const statusFilter = document.getElementById("interviewStatusSelect");
        if (statusFilter && statusFilter.value !== "") {
          await refreshInterviewCards();
        }
      }
    }
  });
})();
