(() => {
  "use strict";

  const state = {
    user: null,
    rules: null,
    token: localStorage.getItem("gse_token") || "",
    activeView: "dashboard",
    myRepos: [],
    exchangeFilters: { search: "", category: "", actionType: "", availableOnly: true },
    walletFilter: ""
  };

  const viewTitles = {
    dashboard: ["Tableau de bord", "Vue d'ensemble de vos crédits, dépôts et échanges communautaires."],
    exchange: ["Place d'échange", "Découvrez les projets de la communauté et gagnez des crédits via stars, watch, forks et reviews."],
    repos: ["Mes dépôts GitHub", "Référencez vos projets, synchronisez via l'API GitHub et surveillez la courbe de croissance."],
    campaigns: ["Mes campagnes", "Lancez et pilotez vos campagnes de visibilité avec calcul de budget VB.NET en temps réel."],
    wallet: ["Portefeuille & historique", "Grand livre audité de chaque crédit gagné, réservé ou remboursé."],
    leaderboard: ["Classement communautaire", "Les développeurs les plus actifs et les meilleurs reviewers de GitStarExchange."],
    admin: ["Administration", "Supervision SQL Server LocalDB, moteur VB.NET, anomalies de stars et ajustements."]
  };

  function esc(val) {
    return String(val ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function fmtDate(iso) {
    if (!iso) return "—";
    const d = new Date(iso);
    return d.toLocaleDateString("fr-FR", { day: "2-digit", month: "short", year: "numeric" });
  }

  function fmtShortDate(iso) {
    const d = new Date(iso);
    return d.toLocaleDateString("fr-FR", { day: "2-digit", month: "2-digit" });
  }

  function toast(message, kind = "info") {
    const box = document.getElementById("toast-container");
    const el = document.createElement("div");
    el.className = `toast ${kind}`;
    el.textContent = message;
    box.appendChild(el);
    setTimeout(() => el.remove(), 4200);
  }

  async function api(url, options = {}) {
    const headers = { "Content-Type": "application/json", ...(options.headers || {}) };
    if (state.token) headers["Authorization"] = `Bearer ${state.token}`;

    const res = await fetch(url, { ...options, headers, credentials: "include" });
    if (res.status === 401 && !url.includes("/api/auth/login")) {
      state.token = "";
      localStorage.removeItem("gse_token");
      showAuth();
      throw new Error("Session expirée. Veuillez vous reconnecter.");
    }
    if (res.status === 403) {
      throw new Error("Accès réservé aux administrateurs.");
    }
    const payload = await res.json().catch(() => null);
    if (!res.ok || (payload && payload.success === false)) {
      throw new Error((payload && payload.message) || `Erreur HTTP ${res.status}`);
    }
    return payload ? payload.data : null;
  }

  function showAuth() {
    document.getElementById("auth-screen").classList.remove("hidden");
    document.getElementById("app-shell").classList.add("hidden");
  }

  function showApp() {
    document.getElementById("auth-screen").classList.add("hidden");
    document.getElementById("app-shell").classList.remove("hidden");
    updateChrome();
  }

  function updateChrome() {
    if (!state.user) return;
    document.getElementById("sidebar-avatar").textContent = (state.user.displayName || state.user.username || "U")[0].toUpperCase();
    document.getElementById("sidebar-name").textContent = state.user.displayName || state.user.username;
    document.getElementById("sidebar-rank").textContent = `${state.user.rankTitle} · ${state.user.reputationScore} rep`;
    document.getElementById("header-credits").textContent = state.user.credits;

    const bonusBtn = document.getElementById("btn-daily-bonus");
    if (state.user.canClaimDailyBonus) {
      bonusBtn.classList.remove("hidden");
      bonusBtn.textContent = `🎁 Bonus du jour (+${state.user.nextDailyBonusAmount})`;
    } else {
      bonusBtn.classList.add("hidden");
    }

    const adminNav = document.getElementById("nav-admin");
    if (state.user.role === "Admin") {
      adminNav.classList.remove("hidden");
    } else {
      adminNav.classList.add("hidden");
    }
  }

  function openModal(title, htmlContent) {
    document.getElementById("modal-title").textContent = title;
    document.getElementById("modal-body").innerHTML = htmlContent;
    document.getElementById("modal-overlay").classList.remove("hidden");
  }

  function closeModal() {
    document.getElementById("modal-overlay").classList.add("hidden");
    document.getElementById("modal-body").innerHTML = "";
  }

  function buildGrowthSvg(points) {
    if (!points || points.length < 2) {
      return `<div class="empty-state">Pas encore assez d'historique pour tracer la courbe.</div>`;
    }
    const width = 620, height = 210, padL = 38, padR = 16, padT = 18, padB = 30;
    const maxVal = Math.max(5, ...points.map(p => Math.max(p.totalStars, p.gitHubStars, p.internalStars)));
    const xStep = (width - padL - padR) / Math.max(1, points.length - 1);

    const toX = i => padL + i * xStep;
    const toY = v => padT + (height - padT - padB) * (1 - v / maxVal);

    const totalLine = points.map((p, i) => `${toX(i).toFixed(1)},${toY(p.totalStars).toFixed(1)}`).join(" ");
    const totalArea = `${toX(0).toFixed(1)},${height - padB} ${totalLine} ${toX(points.length - 1).toFixed(1)},${height - padB}`;
    const ghLine = points.map((p, i) => `${toX(i).toFixed(1)},${toY(p.gitHubStars).toFixed(1)}`).join(" ");
    const intLine = points.map((p, i) => `${toX(i).toFixed(1)},${toY(p.internalStars).toFixed(1)}`).join(" ");

    let gridSvg = "";
    for (let g = 0; g <= 4; g++) {
      const val = Math.round((maxVal * g) / 4);
      const y = toY(val).toFixed(1);
      gridSvg += `<line x1="${padL}" y1="${y}" x2="${width - padR}" y2="${y}" stroke="#263142" stroke-dasharray="3,4" />`;
      gridSvg += `<text x="${padL - 8}" y="${Number(y) + 4}" text-anchor="end" fill="#8b98a9" font-size="10">${val}</text>`;
    }

    let xLabels = "";
    points.forEach((p, i) => {
      if (i === 0 || i === points.length - 1 || i % Math.ceil(points.length / 5) === 0) {
        xLabels += `<text x="${toX(i).toFixed(1)}" y="${height - 10}" text-anchor="middle" fill="#8b98a9" font-size="10">${esc(fmtShortDate(p.recordedAt))}</text>`;
      }
    });

    const dots = points.map((p, i) =>
      `<circle cx="${toX(i).toFixed(1)}" cy="${toY(p.totalStars).toFixed(1)}" r="3.2" fill="#4f8cff"><title>${fmtShortDate(p.recordedAt)} : ${p.totalStars} stars total (${p.gitHubStars} GitHub, ${p.internalStars} internes)</title></circle>`
    ).join("");

    return `
      <svg viewBox="0 0 ${width} ${height}" class="chart-box" role="img" aria-label="Courbe de croissance des étoiles">
        <defs>
          <linearGradient id="areaGrad" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stop-color="#4f8cff" stop-opacity="0.32" />
            <stop offset="100%" stop-color="#4f8cff" stop-opacity="0.02" />
          </linearGradient>
        </defs>
        ${gridSvg}
        <polygon points="${totalArea}" fill="url(#areaGrad)" />
        <polyline points="${totalLine}" fill="none" stroke="#4f8cff" stroke-width="2.5" stroke-linejoin="round" />
        <polyline points="${ghLine}" fill="none" stroke="#3fb950" stroke-width="1.8" stroke-dasharray="5,4" />
        <polyline points="${intLine}" fill="none" stroke="#f5b841" stroke-width="2" />
        ${dots}
        ${xLabels}
      </svg>
      <div class="chart-legend">
        <span><i class="legend-swatch" style="background:#4f8cff"></i>Total stars</span>
        <span><i class="legend-swatch" style="background:#3fb950"></i>Stars GitHub</span>
        <span><i class="legend-swatch" style="background:#f5b841"></i>Stars internes</span>
      </div>`;
  }

  function actionBadge(type, label) {
    const map = {
      Star: "badge-gold",
      Watch: "badge-blue",
      Fork: "badge-purple",
      Feedback: "badge-green"
    };
    return `<span class="badge ${map[type] || ""}">${esc(label)}</span>`;
  }

  function riskBadge(level, label, score) {
    const map = { Low: "badge-green", Moderate: "badge-gold", High: "badge-red" };
    return `<span class="badge ${map[level] || ""}">${esc(label)} (${score}/100)</span>`;
  }

  function campaignCardHtml(c, mode = "exchange") {
    const progress = Math.min(100, Math.max(0, c.progressPercent || 0));
    let buttons = `<a class="btn btn-secondary btn-sm" href="${esc(c.repositoryUrl)}" target="_blank" rel="noopener">↗ Ouvrir GitHub</a>`;

    if (mode === "exchange") {
      if (c.isOwnedByMe) {
        buttons += `<span class="badge">Votre campagne</span>`;
      } else if (c.alreadyCompletedByMe) {
        buttons += `<span class="badge badge-green">✓ Déjà validée</span>`;
      } else {
        buttons += `<button class="btn btn-primary btn-sm" data-complete-campaign="${c.id}" data-title="${esc(c.title)}" data-action="${esc(c.actionType)}" data-repo="${esc(c.repositoryFullName)}" data-reward="${c.rewardCredits}">★ Valider (+${c.rewardCredits} cr)</button>`;
      }
    } else if (mode === "mine") {
      if (c.status === "Active") {
        buttons += `<button class="btn btn-secondary btn-sm" data-campaign-status="Paused" data-id="${c.id}">⏸ Pause</button>`;
        buttons += `<button class="btn btn-danger btn-sm" data-campaign-status="Cancelled" data-id="${c.id}" data-refund="${c.refundableCredits}">Annuler (+${c.refundableCredits} cr)</button>`;
      } else if (c.status === "Paused") {
        buttons += `<button class="btn btn-success btn-sm" data-campaign-status="Active" data-id="${c.id}">▶ Reprendre</button>`;
        buttons += `<button class="btn btn-danger btn-sm" data-campaign-status="Cancelled" data-id="${c.id}" data-refund="${c.refundableCredits}">Annuler (+${c.refundableCredits} cr)</button>`;
      }
    }

    const statusBadgeClass = c.status === "Active" ? "badge-green" : c.status === "Paused" ? "badge-gold" : c.status === "Cancelled" ? "badge-red" : "badge-blue";

    return `
      <article class="campaign-card">
        <div class="card-header" style="margin-bottom:0">
          <div class="badges-wrap">
            ${actionBadge(c.actionType, c.actionTypeLabel)}
            <span class="badge">${esc(c.categoryLabel)}</span>
            ${mode === "mine" ? `<span class="badge ${statusBadgeClass}">${esc(c.statusLabel)}</span>` : ""}
          </div>
          <span class="badge badge-gold">★ +${c.rewardCredits} cr</span>
        </div>
        <div>
          <h4 class="campaign-title">${esc(c.title)}</h4>
          <a class="repo-fullname" href="${esc(c.repositoryUrl)}" target="_blank" rel="noopener">${esc(c.repositoryFullName)}</a>
        </div>
        <p class="repo-desc">${esc(c.instructions || c.repositoryDescription || "Aucune instruction supplémentaire.")}</p>
        <div class="stats-row">
          <span>Langage : <strong>${esc(c.primaryLanguage)}</strong></span>
          <span>Par <strong>@${esc(c.ownerUsername)}</strong></span>
          <span>Progression : <strong>${c.completedActions}/${c.targetActions}</strong></span>
        </div>
        <div class="progress-track"><div class="progress-fill" style="width:${progress}%"></div></div>
        <div class="card-actions">${buttons}</div>
      </article>`;
  }

  async function navigate(view) {
    state.activeView = view;
    document.querySelectorAll(".nav-item").forEach(btn => {
      btn.classList.toggle("active", btn.dataset.view === view);
    });
    document.querySelectorAll(".view").forEach(sec => {
      sec.classList.toggle("hidden", sec.id !== `view-${view}`);
    });
    const [title, sub] = viewTitles[view] || ["GitStarExchange", ""];
    document.getElementById("page-title").textContent = title;
    document.getElementById("page-subtitle").textContent = sub;

    await renderCurrentView();
  }

  async function refreshUserAndView() {
    try {
      state.user = await api("/api/auth/me");
      updateChrome();
      await renderCurrentView();
    } catch (err) {
      toast(err.message, "error");
    }
  }

  async function renderCurrentView() {
    try {
      switch (state.activeView) {
        case "dashboard": await renderDashboard(); break;
        case "exchange": await renderExchange(); break;
        case "repos": await renderRepos(); break;
        case "campaigns": await renderCampaigns(); break;
        case "wallet": await renderWallet(); break;
        case "leaderboard": await renderLeaderboard(); break;
        case "admin": await renderAdmin(); break;
      }
    } catch (err) {
      toast(err.message, "error");
    }
  }

  // ==================== DASHBOARD ====================
  async function renderDashboard() {
    const data = await api("/api/dashboard");
    state.user = data.profile;
    updateChrome();

    const p = data.profile;
    const container = document.getElementById("view-dashboard");
    container.innerHTML = `
      <div class="section-gap">
        <div class="grid-4">
          <div class="kpi-card">
            <span class="kpi-label">Solde de crédits</span>
            <span class="kpi-value" style="color:var(--gold)">★ ${p.credits}</span>
            <span class="kpi-sub">Gagnés : ${p.totalCreditsEarned} · Dépensés : ${p.totalCreditsSpent}</span>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Réputation &amp; Rang</span>
            <span class="kpi-value" style="color:var(--primary)">${p.reputationScore}</span>
            <span class="kpi-sub">${esc(p.rankTitle)} · Série ${p.dailyStreak}j</span>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Actions aujourd'hui</span>
            <span class="kpi-value" style="color:var(--green)">${data.actionsTodayCount} / ${data.dailyActionLimit}</span>
            <span class="kpi-sub">Quota anti-abus VB.NET</span>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Écosystème actif</span>
            <span class="kpi-value">${data.activeCampaignsInPool}</span>
            <span class="kpi-sub">${data.myRepositoriesCount} dépôt(s) · ${data.communityTotalExchanges} échanges totaux</span>
          </div>
        </div>

        <div class="split-layout">
          <div class="card">
            <div class="card-header">
              <h3>Évolution des étoiles (14 derniers jours)</h3>
              <span class="badge badge-blue">SQL Server LocalDB</span>
            </div>
            ${buildGrowthSvg(data.portfolioGrowthChart)}
          </div>

          <div class="card">
            <div class="card-header">
              <h3>Mes badges &amp; profil</h3>
              <span class="badge badge-purple">${esc(p.role)}</span>
            </div>
            <p class="repo-desc" style="margin-bottom:12px">${esc(p.bio || "Aucune bio renseignée.")}</p>
            <div class="badges-wrap" style="margin-bottom:16px">
              ${(p.badges || []).map(b => `<span class="badge badge-gold">🏅 ${esc(b)}</span>`).join("")}
            </div>
            <h4 style="margin:0 0 8px;font-size:0.9rem;color:var(--muted)">Derniers feedbacks communautaires</h4>
            <div>
              ${data.recentFeedbacks.length === 0 ? `<div class="muted">Aucun feedback récent.</div>` :
                data.recentFeedbacks.slice(0, 4).map(f => `
                  <div class="feedback-item">
                    <div class="feedback-meta">
                      <span><strong>@${esc(f.actorUsername)}</strong> sur <strong>${esc(f.repositoryFullName)}</strong></span>
                      <span>+${f.creditsAwarded} cr</span>
                    </div>
                    <div>${esc(f.feedbackComment)}</div>
                  </div>`).join("")}
            </div>
          </div>
        </div>

        <div class="card">
          <div class="card-header">
            <h3>Campagnes recommandées pour vous</h3>
            <button class="btn btn-secondary btn-sm" id="dash-go-exchange">Voir toute la place d'échange →</button>
          </div>
          ${data.topRecommendedCampaigns.length === 0
            ? `<div class="empty-state">Toutes les campagnes disponibles ont déjà été complétées !</div>`
            : `<div class="campaign-grid">${data.topRecommendedCampaigns.map(c => campaignCardHtml(c, "exchange")).join("")}</div>`}
        </div>

        <div class="card">
          <div class="card-header">
            <h3>Derniers mouvements de crédits</h3>
            <button class="btn btn-secondary btn-sm" id="dash-go-wallet">Ouvrir le portefeuille →</button>
          </div>
          <div class="table-wrap">
            <table>
              <thead><tr><th>Date</th><th>Type</th><th>Description</th><th>Montant</th><th>Solde après</th></tr></thead>
              <tbody>
                ${data.recentTransactions.map(t => `
                  <tr>
                    <td>${fmtDate(t.createdAt)}</td>
                    <td><span class="badge">${esc(t.typeLabel)}</span></td>
                    <td>${esc(t.description)}</td>
                    <td class="${t.amount >= 0 ? "amount-pos" : "amount-neg"}">${t.amount >= 0 ? "+" : ""}${t.amount}</td>
                    <td>${t.balanceAfter}</td>
                  </tr>`).join("")}
              </tbody>
            </table>
          </div>
        </div>
      </div>`;

    document.getElementById("dash-go-exchange")?.addEventListener("click", () => navigate("exchange"));
    document.getElementById("dash-go-wallet")?.addEventListener("click", () => navigate("wallet"));
    bindCampaignButtons(container);
  }

  // ==================== PLACE D'ÉCHANGE ====================
  async function renderExchange() {
    const f = state.exchangeFilters;
    const params = new URLSearchParams();
    if (f.search) params.set("search", f.search);
    if (f.category) params.set("category", f.category);
    if (f.actionType) params.set("actionType", f.actionType);
    if (f.availableOnly) params.set("availableOnly", "true");

    const campaigns = await api(`/api/campaigns?${params.toString()}`);
    const container = document.getElementById("view-exchange");
    container.innerHTML = `
      <div class="card">
        <div class="filter-bar">
          <input type="text" id="ex-search" placeholder="Rechercher un dépôt, langage, tag..." value="${esc(f.search)}" />
          <select id="ex-category">
            <option value="">Toutes catégories</option>
            <option value="Web" ${f.category === "Web" ? "selected" : ""}>Web &amp; API</option>
            <option value="Desktop" ${f.category === "Desktop" ? "selected" : ""}>Desktop (.NET)</option>
            <option value="AI" ${f.category === "AI" ? "selected" : ""}>IA &amp; Data</option>
            <option value="DevTools" ${f.category === "DevTools" ? "selected" : ""}>Outils Dev &amp; CLI</option>
            <option value="Mobile" ${f.category === "Mobile" ? "selected" : ""}>Mobile</option>
            <option value="Library" ${f.category === "Library" ? "selected" : ""}>Bibliothèque</option>
            <option value="Other" ${f.category === "Other" ? "selected" : ""}>Autre</option>
          </select>
          <select id="ex-action">
            <option value="">Toutes actions</option>
            <option value="Star" ${f.actionType === "Star" ? "selected" : ""}>Star GitHub</option>
            <option value="Watch" ${f.actionType === "Watch" ? "selected" : ""}>Watch</option>
            <option value="Fork" ${f.actionType === "Fork" ? "selected" : ""}>Fork</option>
            <option value="Feedback" ${f.actionType === "Feedback" ? "selected" : ""}>Feedback &amp; Review</option>
          </select>
          <label style="flex-direction:row;align-items:center;gap:6px;white-space:nowrap">
            <input type="checkbox" id="ex-avail" ${f.availableOnly ? "checked" : ""} /> Disponibles uniquement
          </label>
          <button class="btn btn-primary" id="ex-apply">Filtrer</button>
        </div>
        ${campaigns.length === 0
          ? `<div class="empty-state">Aucune campagne ne correspond à vos filtres.</div>`
          : `<div class="campaign-grid">${campaigns.map(c => campaignCardHtml(c, "exchange")).join("")}</div>`}
      </div>`;

    document.getElementById("ex-apply").addEventListener("click", () => {
      state.exchangeFilters = {
        search: document.getElementById("ex-search").value.trim(),
        category: document.getElementById("ex-category").value,
        actionType: document.getElementById("ex-action").value,
        availableOnly: document.getElementById("ex-avail").checked
      };
      renderExchange();
    });
    document.getElementById("ex-search").addEventListener("keydown", e => {
      if (e.key === "Enter") document.getElementById("ex-apply").click();
    });
    bindCampaignButtons(container);
  }

  function bindCampaignButtons(root) {
    root.querySelectorAll("[data-complete-campaign]").forEach(btn => {
      btn.addEventListener("click", () => {
        const id = Number(btn.dataset.completeCampaign);
        const title = btn.dataset.title;
        const action = btn.dataset.action;
        const repo = btn.dataset.repo;
        const reward = btn.dataset.reward;
        const isFeedback = action === "Feedback";

        openModal("Valider une action d'échange", `
          <form id="complete-form" class="form-stack">
            <div class="quote-box ok">
              <span><strong>${esc(repo)}</strong> — ${esc(title)}</span>
              <strong>+${esc(reward)} cr</strong>
            </div>
            <label>${isFeedback ? "Votre review / feedback constructif (min. 15 caractères, bonus +3 si ≥ 60 car.)" : "Commentaire optionnel (+3 crédits bonus si ≥ 60 caractères)"}
              <textarea id="cf-comment" placeholder="Partagez un avis utile sur l'architecture, le README ou l'UX..." ${isFeedback ? "required minlength='15'" : ""}></textarea>
            </label>
            ${action === "Star" ? `
              <label style="flex-direction:row;align-items:center;gap:8px">
                <input type="checkbox" id="cf-verify" />
                Tenter la vérification via l'API publique GitHub (si votre pseudo GitHub est renseigné)
              </label>` : ""}
            <div class="muted" id="cf-char-count">0 caractère(s) — Bonus qualité +3 cr dès 60 caractères.</div>
            <button type="submit" class="btn btn-success btn-block">Confirmer &amp; recevoir mes crédits</button>
          </form>`);

        const commentInput = document.getElementById("cf-comment");
        commentInput.addEventListener("input", () => {
          const len = commentInput.value.trim().length;
          document.getElementById("cf-char-count").textContent = len >= 60
            ? `${len} caractères — Bonus qualité (+3 crédits) débloqué !`
            : `${len} caractère(s) — Bonus qualité +3 cr dès 60 caractères.`;
        });

        document.getElementById("complete-form").addEventListener("submit", async e => {
          e.preventDefault();
          try {
            const res = await api(`/api/campaigns/${id}/complete`, {
              method: "POST",
              body: JSON.stringify({
                feedbackComment: commentInput.value.trim(),
                attemptGitHubVerification: document.getElementById("cf-verify")?.checked || false
              })
            });
            closeModal();
            toast(res.message, "success");
            await refreshUserAndView();
          } catch (err) {
            toast(err.message, "error");
          }
        });
      });
    });

    root.querySelectorAll("[data-campaign-status]").forEach(btn => {
      btn.addEventListener("click", async () => {
        const id = Number(btn.dataset.id);
        const status = btn.dataset.campaignStatus;
        if (status === "Cancelled" && !confirm(`Annuler cette campagne et récupérer ${btn.dataset.refund} crédit(s) non utilisés ?`)) {
          return;
        }
        try {
          await api(`/api/campaigns/${id}/status?status=${encodeURIComponent(status)}`, { method: "POST" });
          toast(status === "Cancelled" ? "Campagne annulée et budget restant remboursé." : "Statut de la campagne mis à jour.", "success");
          await refreshUserAndView();
        } catch (err) {
          toast(err.message, "error");
        }
      });
    });
  }

  // ==================== MES DÉPÔTS ====================
  async function renderRepos() {
    const repos = await api("/api/repositories?mine=true");
    state.myRepos = repos;
    const container = document.getElementById("view-repos");
    container.innerHTML = `
      <div class="section-gap">
        <div class="card">
          <div class="card-header">
            <div>
              <h3>Mes dépôts référencés (${repos.length})</h3>
              <p class="muted">Chaque dépôt est analysé par le détecteur d'anomalies VB.NET (score 0–100).</p>
            </div>
            <button class="btn btn-primary" id="btn-add-repo">+ Ajouter un dépôt GitHub</button>
          </div>
          ${repos.length === 0
            ? `<div class="empty-state">Aucun dépôt pour le moment. Ajoutez votre premier projet GitHub !</div>`
            : `<div class="repo-grid">${repos.map(r => `
                <article class="repo-card">
                  <div class="card-header" style="margin-bottom:0">
                    <span class="badge">${esc(r.categoryLabel)}</span>
                    ${r.growthAnalysis ? riskBadge(r.growthAnalysis.riskLevel, r.growthAnalysis.riskLabel, r.growthAnalysis.anomalyScore) : ""}
                  </div>
                  <div>
                    <a class="repo-fullname" style="font-size:1rem" href="${esc(r.url)}" target="_blank" rel="noopener">${esc(r.fullName)}</a>
                    <div class="muted">${esc(r.primaryLanguage)} ${r.isVerified ? "· ✓ Vérifié GitHub" : "· Mode local"}</div>
                  </div>
                  <p class="repo-desc">${esc(r.description || "Aucune description.")}</p>
                  <div class="stats-row">
                    <span>★ <strong>${r.gitHubStars}</strong> GitHub</span>
                    <span>✦ <strong>+${r.internalStars}</strong> internes</span>
                    <span>⑂ <strong>${r.gitHubForks}</strong> forks</span>
                    <span>💬 <strong>${r.internalFeedbackCount}</strong> avis</span>
                  </div>
                  ${r.growthAnalysis ? `<div class="muted" style="font-size:0.79rem">${esc(r.growthAnalysis.diagnosticMessage)}</div>` : ""}
                  <div class="card-actions">
                    <button class="btn btn-secondary btn-sm" data-repo-chart="${r.id}">📈 Courbe</button>
                    <button class="btn btn-secondary btn-sm" data-repo-sync="${r.id}">↻ Sync GitHub</button>
                    <button class="btn btn-danger btn-sm" data-repo-del="${r.id}">Supprimer</button>
                  </div>
                </article>`).join("")}</div>`}
        </div>
      </div>`;

    document.getElementById("btn-add-repo").addEventListener("click", () => {
      openModal("Ajouter un dépôt GitHub", `
        <form id="add-repo-form" class="form-stack">
          <label>URL GitHub ou owner/repo
            <input type="text" id="ar-url" placeholder="https://github.com/dotnet/aspnetcore" required />
          </label>
          <label>Description (optionnelle si sync GitHub)
            <textarea id="ar-desc" placeholder="Décrivez votre projet en 1 ou 2 phrases..."></textarea>
          </label>
          <div class="grid-2">
            <label>Langage principal
              <input type="text" id="ar-lang" value="C#" />
            </label>
            <label>Catégorie
              <select id="ar-cat">
                <option value="Web">Web &amp; API</option>
                <option value="Desktop">Desktop (.NET)</option>
                <option value="AI">IA &amp; Data</option>
                <option value="DevTools">Outils Dev &amp; CLI</option>
                <option value="Mobile">Mobile</option>
                <option value="Library">Bibliothèque</option>
                <option value="Other">Autre</option>
              </select>
            </label>
          </div>
          <label>Tags (séparés par des virgules)
            <input type="text" id="ar-tags" placeholder="dotnet,csharp,vbnet,open-source" />
          </label>
          <label style="flex-direction:row;align-items:center;gap:8px">
            <input type="checkbox" id="ar-sync" checked /> Synchroniser les métadonnées réelles depuis l'API publique GitHub
          </label>
          <button type="submit" class="btn btn-primary btn-block">Ajouter le dépôt</button>
        </form>`);

      document.getElementById("add-repo-form").addEventListener("submit", async e => {
        e.preventDefault();
        try {
          await api("/api/repositories", {
            method: "POST",
            body: JSON.stringify({
              url: document.getElementById("ar-url").value.trim(),
              description: document.getElementById("ar-desc").value.trim(),
              primaryLanguage: document.getElementById("ar-lang").value.trim(),
              category: document.getElementById("ar-cat").value,
              tags: document.getElementById("ar-tags").value.trim(),
              syncFromGitHub: document.getElementById("ar-sync").checked
            })
          });
          closeModal();
          toast("Dépôt ajouté à votre espace.", "success");
          await refreshUserAndView();
        } catch (err) {
          toast(err.message, "error");
        }
      });
    });

    container.querySelectorAll("[data-repo-chart]").forEach(btn => {
      btn.addEventListener("click", () => {
        const repo = state.myRepos.find(r => r.id === Number(btn.dataset.repoChart));
        if (!repo) return;
        const g = repo.growthAnalysis;
        openModal(`Croissance — ${repo.fullName}`, `
          <div class="section-gap">
            ${buildGrowthSvg(repo.history)}
            <div class="grid-3">
              <div class="kpi-card"><span class="kpi-label">Vélocité</span><span class="kpi-value" style="font-size:1.25rem">${g.dailyVelocity}/j</span></div>
              <div class="kpi-card"><span class="kpi-label">Part interne</span><span class="kpi-value" style="font-size:1.25rem">${g.internalRatioPercent}%</span></div>
              <div class="kpi-card"><span class="kpi-label">Facteur pic</span><span class="kpi-value" style="font-size:1.25rem">${g.spikeFactor}×</span></div>
            </div>
            <div class="quote-box ${g.riskLevel === "Low" ? "ok" : "warn"}">
              <span>${esc(g.diagnosticMessage)}</span>
              ${riskBadge(g.riskLevel, g.riskLabel, g.anomalyScore)}
            </div>
          </div>`);
      });
    });

    container.querySelectorAll("[data-repo-sync]").forEach(btn => {
      btn.addEventListener("click", async () => {
        try {
          await api(`/api/repositories/${btn.dataset.repoSync}/sync`, { method: "POST" });
          toast("Métriques GitHub synchronisées.", "success");
          await renderRepos();
        } catch (err) {
          toast(err.message, "error");
        }
      });
    });

    container.querySelectorAll("[data-repo-del]").forEach(btn => {
      btn.addEventListener("click", async () => {
        if (!confirm("Supprimer ce dépôt et ses campagnes terminées ?")) return;
        try {
          await api(`/api/repositories/${btn.dataset.repoDel}`, { method: "DELETE" });
          toast("Dépôt supprimé.", "success");
          await renderRepos();
        } catch (err) {
          toast(err.message, "error");
        }
      });
    });
  }

  // ==================== MES CAMPAGNES ====================
  async function renderCampaigns() {
    const [campaigns, repos] = await Promise.all([
      api("/api/campaigns/mine"),
      api("/api/repositories?mine=true")
    ]);
    state.myRepos = repos;

    const container = document.getElementById("view-campaigns");
    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <h3>Mes campagnes (${campaigns.length})</h3>
            <p class="muted">Le budget non dépensé est automatiquement remboursé en cas d'annulation.</p>
          </div>
          <button class="btn btn-primary" id="btn-new-campaign">+ Nouvelle campagne</button>
        </div>
        ${campaigns.length === 0
          ? `<div class="empty-state">Aucune campagne créée. Lancez votre première campagne de visibilité ou de feedback !</div>`
          : `<div class="campaign-grid">${campaigns.map(c => campaignCardHtml(c, "mine")).join("")}</div>`}
      </div>`;

    document.getElementById("btn-new-campaign").addEventListener("click", () => {
      if (state.myRepos.length === 0) {
        toast("Ajoutez d'abord un dépôt GitHub dans l'onglet « Mes dépôts ».", "error");
        return;
      }

      openModal("Lancer une campagne (devis VB.NET)", `
        <form id="new-camp-form" class="form-stack">
          <label>Dépôt cible
            <select id="nc-repo" required>
              ${state.myRepos.map(r => `<option value="${r.id}">${esc(r.fullName)}</option>`).join("")}
            </select>
          </label>
          <label>Titre de la campagne
            <input type="text" id="nc-title" placeholder="ex: Review UX et étoiles pour mon outil CLI" required minlength="5" />
          </label>
          <label>Instructions pour les membres
            <textarea id="nc-instr" placeholder="Expliquez quoi tester ou regarder dans votre dépôt..."></textarea>
          </label>
          <div class="grid-3">
            <label>Type d'action
              <select id="nc-type">
                <option value="Star">Star (3–15 cr)</option>
                <option value="Watch">Watch (4–18 cr)</option>
                <option value="Fork">Fork (6–25 cr)</option>
                <option value="Feedback">Feedback (8–40 cr)</option>
              </select>
            </label>
            <label>Récompense / action
              <input type="number" id="nc-reward" value="5" min="3" max="40" required />
            </label>
            <label>Objectif (actions)
              <input type="number" id="nc-target" value="5" min="1" max="200" required />
            </label>
          </div>
          <div id="nc-quote" class="quote-box ok">Calcul du devis en cours...</div>
          <button type="submit" id="nc-submit" class="btn btn-primary btn-block">Réserver les crédits &amp; lancer</button>
        </form>`);

      async function updateQuote() {
        const type = document.getElementById("nc-type").value;
        const reward = Number(document.getElementById("nc-reward").value || 0);
        const target = Number(document.getElementById("nc-target").value || 0);
        try {
          const q = await api(`/api/rules/quote?actionType=${encodeURIComponent(type)}&rewardCredits=${reward}&targetActions=${target}`);
          const box = document.getElementById("nc-quote");
          box.className = `quote-box ${q.hasSufficientBalance ? "ok" : "warn"}`;
          box.innerHTML = `<span>${esc(q.summary)}</span><span>Reste : <strong>${q.projectedRemainingBalance} cr</strong></span>`;
        } catch {
          // Ignoré lors de la frappe rapide
        }
      }

      document.getElementById("nc-type").addEventListener("change", () => {
        const rule = state.rules?.actionRules?.find(r => r.actionType === document.getElementById("nc-type").value);
        if (rule) {
          document.getElementById("nc-reward").value = rule.recommendedReward;
          document.getElementById("nc-reward").min = rule.minReward;
          document.getElementById("nc-reward").max = rule.maxReward;
        }
        updateQuote();
      });
      document.getElementById("nc-reward").addEventListener("input", updateQuote);
      document.getElementById("nc-target").addEventListener("input", updateQuote);
      updateQuote();

      document.getElementById("new-camp-form").addEventListener("submit", async e => {
        e.preventDefault();
        try {
          await api("/api/campaigns", {
            method: "POST",
            body: JSON.stringify({
              repositoryId: Number(document.getElementById("nc-repo").value),
              title: document.getElementById("nc-title").value.trim(),
              instructions: document.getElementById("nc-instr").value.trim(),
              actionType: document.getElementById("nc-type").value,
              rewardCredits: Number(document.getElementById("nc-reward").value),
              targetActions: Number(document.getElementById("nc-target").value)
            })
          });
          closeModal();
          toast("Campagne publiée ! Crédits réservés.", "success");
          await refreshUserAndView();
        } catch (err) {
          toast(err.message, "error");
        }
      });
    });

    bindCampaignButtons(container);
  }

  // ==================== PORTEFEUILLE ====================
  async function renderWallet() {
    const query = state.walletFilter ? `?type=${encodeURIComponent(state.walletFilter)}` : "";
    const txs = await api(`/api/wallet/transactions${query}`);
    const p = state.user;

    const container = document.getElementById("view-wallet");
    container.innerHTML = `
      <div class="section-gap">
        <div class="grid-3">
          <div class="kpi-card"><span class="kpi-label">Solde disponible</span><span class="kpi-value" style="color:var(--gold)">★ ${p.credits}</span></div>
          <div class="kpi-card"><span class="kpi-label">Total gagné</span><span class="kpi-value" style="color:var(--green)">+${p.totalCreditsEarned}</span></div>
          <div class="kpi-card"><span class="kpi-label">Total investi</span><span class="kpi-value" style="color:#ff938c">-${p.totalCreditsSpent}</span></div>
        </div>
        <div class="card">
          <div class="card-header">
            <h3>Grand livre des transactions</h3>
            <select id="wf-select">
              <option value="">Tous les types</option>
              <option value="SignupBonus" ${state.walletFilter === "SignupBonus" ? "selected" : ""}>Bonus d'inscription</option>
              <option value="DailyBonus" ${state.walletFilter === "DailyBonus" ? "selected" : ""}>Bonus quotidien</option>
              <option value="EarnedAction" ${state.walletFilter === "EarnedAction" ? "selected" : ""}>Action d'échange</option>
              <option value="CampaignSpend" ${state.walletFilter === "CampaignSpend" ? "selected" : ""}>Budget campagne</option>
              <option value="Refund" ${state.walletFilter === "Refund" ? "selected" : ""}>Remboursement</option>
              <option value="ManualAdjustment" ${state.walletFilter === "ManualAdjustment" ? "selected" : ""}>Ajustement admin</option>
            </select>
          </div>
          <div class="table-wrap">
            <table>
              <thead><tr><th>Date</th><th>Référence</th><th>Type</th><th>Description</th><th>Montant</th><th>Solde</th></tr></thead>
              <tbody>
                ${txs.length === 0 ? `<tr><td colspan="6" class="empty-state">Aucune transaction.</td></tr>` :
                  txs.map(t => `
                    <tr>
                      <td>${fmtDate(t.createdAt)}</td>
                      <td class="muted">${esc(t.referenceId || "—")}</td>
                      <td><span class="badge">${esc(t.typeLabel)}</span></td>
                      <td>${esc(t.description)}</td>
                      <td class="${t.amount >= 0 ? "amount-pos" : "amount-neg"}">${t.amount >= 0 ? "+" : ""}${t.amount}</td>
                      <td><strong>${t.balanceAfter}</strong></td>
                    </tr>`).join("")}
              </tbody>
            </table>
          </div>
        </div>
      </div>`;

    document.getElementById("wf-select").addEventListener("change", e => {
      state.walletFilter = e.target.value;
      renderWallet();
    });
  }

  // ==================== CLASSEMENT ====================
  async function renderLeaderboard() {
    const board = await api("/api/leaderboard");
    const container = document.getElementById("view-leaderboard");
    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <h3>Classement des membres actifs</h3>
          <span class="badge badge-gold">Calculé par ReputationCalculator.vb</span>
        </div>
        <div class="table-wrap">
          <table>
            <thead><tr><th>#</th><th>Développeur</th><th>Rang</th><th>Réputation</th><th>Actions</th><th>Avis</th><th>Dépôts</th><th>Badges</th></tr></thead>
            <tbody>
              ${board.map(e => `
                <tr>
                  <td><strong>${e.rank === 1 ? "🥇" : e.rank === 2 ? "🥈" : e.rank === 3 ? "🥉" : `#${e.rank}`}</strong></td>
                  <td><strong>${esc(e.displayName)}</strong><div class="muted">@${esc(e.username)}${e.gitHubUsername ? ` · gh:${esc(e.gitHubUsername)}` : ""}</div></td>
                  <td><span class="badge badge-blue">${esc(e.rankTitle)}</span></td>
                  <td><strong style="color:var(--gold)">${e.reputationScore}</strong></td>
                  <td>${e.actionsCompleted}</td>
                  <td>${e.feedbacksGiven}</td>
                  <td>${e.repositoriesCount}</td>
                  <td><div class="badges-wrap">${(e.badges || []).slice(0, 3).map(b => `<span class="badge">${esc(b)}</span>`).join("")}</div></td>
                </tr>`).join("")}
            </tbody>
          </table>
        </div>
      </div>`;
  }

  // ==================== ADMIN ====================
  async function renderAdmin() {
    const ov = await api("/api/admin/overview");
    const container = document.getElementById("view-admin");
    container.innerHTML = `
      <div class="section-gap">
        <div class="grid-4">
          <div class="kpi-card"><span class="kpi-label">Développeurs</span><span class="kpi-value">${ov.totalDevelopers}</span><span class="kpi-sub">${esc(ov.databaseProvider)}</span></div>
          <div class="kpi-card"><span class="kpi-label">Dépôts référencés</span><span class="kpi-value">${ov.totalRepositories}</span><span class="kpi-sub">${ov.flaggedRepositories.length} alerte(s) anomalie</span></div>
          <div class="kpi-card"><span class="kpi-label">Campagnes / Actions</span><span class="kpi-value">${ov.totalCampaigns} / ${ov.totalActions}</span><span class="kpi-sub">${esc(ov.engineLanguage)}</span></div>
          <div class="kpi-card"><span class="kpi-label">Crédits en circulation</span><span class="kpi-value" style="color:var(--gold)">★ ${ov.totalCreditsInCirculation}</span><span class="kpi-sub">${esc(ov.apiLanguage)}</span></div>
        </div>

        <div class="card">
          <div class="card-header"><h3>Dépôts signalés par le détecteur d'anomalies (VB.NET)</h3></div>
          ${ov.flaggedRepositories.length === 0
            ? `<div class="empty-state">Aucune anomalie détectée.</div>`
            : `<div class="table-wrap"><table>
                <thead><tr><th>Dépôt</th><th>Propriétaire</th><th>Part interne</th><th>Facteur pic</th><th>Score</th><th>Diagnostic</th></tr></thead>
                <tbody>
                  ${ov.flaggedRepositories.map(r => `
                    <tr>
                      <td><a class="repo-fullname" href="${esc(r.url)}" target="_blank">${esc(r.fullName)}</a></td>
                      <td>@${esc(r.ownerUsername)}</td>
                      <td>${r.growthAnalysis.internalRatioPercent}%</td>
                      <td>${r.growthAnalysis.spikeFactor}×</td>
                      <td>${riskBadge(r.growthAnalysis.riskLevel, r.growthAnalysis.riskLabel, r.growthAnalysis.anomalyScore)}</td>
                      <td class="muted">${esc(r.growthAnalysis.diagnosticMessage)}</td>
                    </tr>`).join("")}
                </tbody>
              </table></div>`}
        </div>

        <div class="card">
          <div class="card-header"><h3>Gestion des comptes &amp; ajustements de crédits</h3></div>
          <div class="table-wrap">
            <table>
              <thead><tr><th>Utilisateur</th><th>Rôle</th><th>Crédits</th><th>Réputation</th><th>Action</th></tr></thead>
              <tbody>
                ${ov.developers.map(d => `
                  <tr>
                    <td><strong>${esc(d.displayName)}</strong><div class="muted">${esc(d.email)}</div></td>
                    <td><span class="badge">${esc(d.role)}</span></td>
                    <td><strong style="color:var(--gold)">★ ${d.credits}</strong></td>
                    <td>${d.reputationScore}</td>
                    <td><button class="btn btn-secondary btn-sm" data-adj-user="${d.id}" data-adj-name="${esc(d.displayName)}">Ajuster crédits</button></td>
                  </tr>`).join("")}
              </tbody>
            </table>
          </div>
        </div>
      </div>`;

    container.querySelectorAll("[data-adj-user]").forEach(btn => {
      btn.addEventListener("click", () => {
        const id = Number(btn.dataset.adjUser);
        openModal(`Ajuster les crédits — ${btn.dataset.adjName}`, `
          <form id="adj-form" class="form-stack">
            <label>Montant (positif pour créditer, négatif pour débiter)
              <input type="number" id="adj-amount" value="20" required />
            </label>
            <label>Motif audité dans le grand livre
              <input type="text" id="adj-reason" placeholder="Récompense événement open source" required />
            </label>
            <button type="submit" class="btn btn-primary btn-block">Appliquer l'ajustement</button>
          </form>`);
        document.getElementById("adj-form").addEventListener("submit", async e => {
          e.preventDefault();
          try {
            await api("/api/admin/adjust-credits", {
              method: "POST",
              body: JSON.stringify({
                developerId: id,
                amount: Number(document.getElementById("adj-amount").value),
                reason: document.getElementById("adj-reason").value.trim()
              })
            });
            closeModal();
            toast("Ajustement appliqué et tracé.", "success");
            await refreshUserAndView();
          } catch (err) {
            toast(err.message, "error");
          }
        });
      });
    });
  }

  // ==================== INITIALISATION ====================
  function bindEvents() {
    document.querySelectorAll(".auth-tab").forEach(tab => {
      tab.addEventListener("click", () => {
        document.querySelectorAll(".auth-tab").forEach(t => t.classList.remove("active"));
        tab.classList.add("active");
        const mode = tab.dataset.authTab;
        document.getElementById("login-form").classList.toggle("hidden", mode !== "login");
        document.getElementById("register-form").classList.toggle("hidden", mode !== "register");
      });
    });

    document.querySelectorAll(".demo-pill").forEach(pill => {
      pill.addEventListener("click", () => {
        document.querySelector('[data-auth-tab="login"]').click();
        document.getElementById("login-identifier").value = pill.dataset.demo;
        document.getElementById("login-password").value = pill.dataset.pass;
      });
    });

    document.getElementById("login-form").addEventListener("submit", async e => {
      e.preventDefault();
      try {
        const res = await api("/api/auth/login", {
          method: "POST",
          body: JSON.stringify({
            emailOrUsername: document.getElementById("login-identifier").value.trim(),
            password: document.getElementById("login-password").value
          })
        });
        state.token = res.token;
        state.user = res.user;
        localStorage.setItem("gse_token", res.token);
        showApp();
        await navigate("dashboard");
        toast(`Bienvenue ${res.user.displayName} !`, "success");
      } catch (err) {
        toast(err.message, "error");
      }
    });

    document.getElementById("register-form").addEventListener("submit", async e => {
      e.preventDefault();
      try {
        const res = await api("/api/auth/register", {
          method: "POST",
          body: JSON.stringify({
            username: document.getElementById("reg-username").value.trim(),
            displayName: document.getElementById("reg-display").value.trim(),
            email: document.getElementById("reg-email").value.trim(),
            password: document.getElementById("reg-password").value,
            gitHubUsername: document.getElementById("reg-github").value.trim(),
            bio: document.getElementById("reg-bio").value.trim()
          })
        });
        state.token = res.token;
        state.user = res.user;
        localStorage.setItem("gse_token", res.token);
        showApp();
        await navigate("dashboard");
        toast("Compte créé avec +50 crédits de bienvenue !", "success");
      } catch (err) {
        toast(err.message, "error");
      }
    });

    document.querySelectorAll(".nav-item").forEach(btn => {
      btn.addEventListener("click", () => navigate(btn.dataset.view));
    });

    document.getElementById("btn-refresh").addEventListener("click", refreshUserAndView);

    document.getElementById("btn-daily-bonus").addEventListener("click", async () => {
      try {
        const res = await api("/api/auth/daily-bonus", { method: "POST" });
        toast(res.message, "success");
        await refreshUserAndView();
      } catch (err) {
        toast(err.message, "error");
      }
    });

    document.getElementById("btn-logout").addEventListener("click", async () => {
      try { await api("/api/auth/logout", { method: "POST" }); } catch {}
      state.token = "";
      state.user = null;
      localStorage.removeItem("gse_token");
      showAuth();
    });

    document.getElementById("modal-close").addEventListener("click", closeModal);
    document.getElementById("modal-overlay").addEventListener("click", e => {
      if (e.target.id === "modal-overlay") closeModal();
    });
  }

  async function boot() {
    bindEvents();
    try {
      state.rules = await api("/api/rules");
    } catch {}
    try {
      state.user = await api("/api/auth/me");
      showApp();
      await navigate("dashboard");
    } catch {
      showAuth();
    }
  }

  boot();
})();
