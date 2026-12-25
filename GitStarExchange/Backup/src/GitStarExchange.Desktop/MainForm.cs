using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GitStarExchange.BusinessEngine;
using GitStarExchange.Contracts;
using GitStarExchange.Contracts.Dtos;

namespace GitStarExchange.Desktop;

internal sealed class MainForm : Form
{
    private readonly DesktopApiClient _api;
    private DeveloperProfileDto _profile;

    // En-tête
    private readonly Label _lblUserInfo;
    private readonly Label _lblCredits;
    private readonly Button _btnDailyBonus;
    private readonly Label _lblStatusBar;

    // Dashboard
    private Label _kpiCredits, _kpiCreditsSub;
    private Label _kpiRep, _kpiRepSub;
    private Label _kpiActions, _kpiActionsSub;
    private Label _kpiPool, _kpiPoolSub;
    private readonly GrowthChartPanel _dashChart = new();
    private readonly DataGridView _gridDashTx = Theme.CreateGrid();

    // Place d'échange
    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterAction = new();
    private readonly CheckBox _chkAvailOnly = new();
    private readonly DataGridView _gridExchange = Theme.CreateGrid();
    private readonly TextBox _txtFeedback = new();
    private readonly CheckBox _chkVerifyGh = new();
    private List<CampaignDto> _exchangeItems = new();

    // Mes dépôts
    private readonly DataGridView _gridRepos = Theme.CreateGrid();
    private readonly GrowthChartPanel _repoChart = new();
    private readonly Label _lblRepoDiag = new();
    private List<RepositoryDto> _myRepos = new();

    // Mes campagnes
    private readonly DataGridView _gridMyCampaigns = Theme.CreateGrid();
    private List<CampaignDto> _myCampaigns = new();

    // Portefeuille & Classement
    private readonly DataGridView _gridWallet = Theme.CreateGrid();
    private readonly DataGridView _gridLeaderboard = Theme.CreateGrid();

    public MainForm(DesktopApiClient api, DeveloperProfileDto initialProfile)
    {
        _api = api;
        _profile = initialProfile;

        Text = "GitStarExchange .NET — Client Desktop WinForms (C# + VB.NET)";
        Size = new Size(1240, 790);
        MinimumSize = new Size(1020, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;

        // Barre d'en-tête
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Theme.Surface,
            Padding = new Padding(16, 10, 16, 10)
        };

        var lblBrand = new Label
        {
            Text = "★ GitStarExchange",
            Font = Theme.TitleFont,
            ForeColor = Theme.Gold,
            AutoSize = true,
            Location = new Point(16, 10)
        };

        _lblUserInfo = new Label
        {
            Text = "",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(18, 37)
        };

        var rightPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnLogout = Theme.CreateButton("Déconnexion", Theme.Surface2, Theme.Red, 110, 34);
        btnLogout.Click += async (_, _) => await LogoutAsync();

        var btnOpenWeb = Theme.CreateButton("Ouvrir Web", Theme.Surface2, Theme.Primary, 100, 34);
        btnOpenWeb.Click += (_, _) => OpenUrl(_api.BaseUrl);

        var btnRefresh = Theme.CreateButton("↻ Actualiser", Theme.Surface2, Theme.Text, 105, 34);
        btnRefresh.Click += async (_, _) => await RefreshAllAsync();

        _btnDailyBonus = Theme.CreateButton("🎁 Bonus du jour", Theme.Gold, Color.FromArgb(20, 20, 20), 145, 34);
        _btnDailyBonus.Click += async (_, _) => await ClaimBonusAsync();

        _lblCredits = new Label
        {
            Text = "★ 0 cr",
            ForeColor = Theme.Gold,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            AutoSize = true,
            Padding = new Padding(10, 7, 10, 0)
        };

        rightPanel.Controls.AddRange(new Control[] { btnLogout, btnOpenWeb, btnRefresh, _btnDailyBonus, _lblCredits });
        header.Controls.AddRange(new Control[] { lblBrand, _lblUserInfo, rightPanel });

        // Barre de statut
        var statusBar = new Panel { Dock = DockStyle.Bottom, Height = 26, BackColor = Theme.Surface };
        _lblStatusBar = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Theme.Muted,
            Font = Theme.SmallFont,
            Padding = new Padding(12, 5, 0, 0),
            Text = "Connecté · Moteur métier VB.NET (Option Strict On) · Persistance SQL Server LocalDB"
        };
        statusBar.Controls.Add(_lblStatusBar);

        // Onglets principaux
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(14, 7),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
        };

        tabs.TabPages.Add(BuildDashboardTab());
        tabs.TabPages.Add(BuildExchangeTab());
        tabs.TabPages.Add(BuildReposTab());
        tabs.TabPages.Add(BuildCampaignsTab());
        tabs.TabPages.Add(BuildWalletAndLeaderboardTab());

        Controls.Add(tabs);
        Controls.Add(header);
        Controls.Add(statusBar);

        UpdateHeaderChrome();
        Shown += async (_, _) => await RefreshAllAsync();
    }

    private TabPage BuildDashboardTab()
    {
        var page = new TabPage("Tableau de bord") { BackColor = Theme.Bg, Padding = new Padding(10) };

        var kpiTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 108,
            ColumnCount = 4,
            RowCount = 1
        };
        for (int i = 0; i < 4; i++) kpiTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        kpiTable.Controls.Add(Theme.CreateKpiCard("Solde de crédits", out _kpiCredits, Theme.Gold, out _kpiCreditsSub), 0, 0);
        kpiTable.Controls.Add(Theme.CreateKpiCard("Réputation & Rang", out _kpiRep, Theme.Primary, out _kpiRepSub), 1, 0);
        kpiTable.Controls.Add(Theme.CreateKpiCard("Actions aujourd'hui", out _kpiActions, Theme.Green, out _kpiActionsSub), 2, 0);
        kpiTable.Controls.Add(Theme.CreateKpiCard("Campagnes actives", out _kpiPool, Theme.Text, out _kpiPoolSub), 3, 0);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 260,
            BackColor = Theme.Bg
        };
        _dashChart.Dock = DockStyle.Fill;
        split.Panel1.Padding = new Padding(6);
        split.Panel1.Controls.Add(_dashChart);

        var lblTx = new Label { Text = "Derniers mouvements de crédits", Dock = DockStyle.Top, Height = 24, Font = Theme.SectionFont, ForeColor = Theme.Text };
        split.Panel2.Padding = new Padding(6);
        split.Panel2.Controls.Add(_gridDashTx);
        split.Panel2.Controls.Add(lblTx);

        page.Controls.Add(split);
        page.Controls.Add(kpiTable);
        return page;
    }

    private TabPage BuildExchangeTab()
    {
        var page = new TabPage("Place d'échange") { BackColor = Theme.Bg, Padding = new Padding(10) };

        var filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(4), BackColor = Theme.Surface };
        _txtSearch.Width = 220;
        _txtSearch.BackColor = Theme.Bg;
        _txtSearch.ForeColor = Theme.Text;
        _txtSearch.PlaceholderText = "Rechercher dépôt, langage...";

        _cboFilterAction.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboFilterAction.Width = 140;
        _cboFilterAction.BackColor = Theme.Bg;
        _cboFilterAction.ForeColor = Theme.Text;
        _cboFilterAction.Items.AddRange(new object[] { "Toutes", "Star", "Watch", "Fork", "Feedback" });
        _cboFilterAction.SelectedIndex = 0;

        _chkAvailOnly.Text = "Disponibles uniquement";
        _chkAvailOnly.Checked = true;
        _chkAvailOnly.AutoSize = true;
        _chkAvailOnly.Padding = new Padding(8, 5, 8, 0);

        var btnFilter = Theme.CreateButton("Filtrer", Theme.Primary, Color.White, 90, 30);
        btnFilter.Click += async (_, _) => await LoadExchangeAsync();

        filterBar.Controls.AddRange(new Control[] { _txtSearch, _cboFilterAction, _chkAvailOnly, btnFilter });

        var actionPanel = new Panel { Dock = DockStyle.Bottom, Height = 128, BackColor = Theme.Surface, Padding = new Padding(12) };
        var lblFb = new Label
        {
            Text = "Commentaire / Review constructif (obligatoire min. 15 car. pour Feedback ; +3 crédits bonus qualité dès 60 car.) :",
            Dock = DockStyle.Top,
            Height = 20,
            ForeColor = Theme.Muted,
            Font = Theme.SmallFont
        };

        _txtFeedback.Multiline = true;
        _txtFeedback.Dock = DockStyle.Fill;
        _txtFeedback.BackColor = Theme.Bg;
        _txtFeedback.ForeColor = Theme.Text;
        _txtFeedback.BorderStyle = BorderStyle.FixedSingle;

        var bottomBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 330, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12, 0, 0, 0) };
        _chkVerifyGh.Text = "Tenter vérif. GitHub (Stars)";
        _chkVerifyGh.AutoSize = true;
        _chkVerifyGh.ForeColor = Theme.Muted;
        var rowBtns = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var btnOpenRepo = Theme.CreateButton("↗ Ouvrir GitHub", Theme.Surface2, Theme.Text, 130, 36);
        btnOpenRepo.Click += (_, _) =>
        {
            var c = SelectedCampaign(_gridExchange, _exchangeItems);
            if (c != null) OpenUrl(c.RepositoryUrl);
        };
        var btnComplete = Theme.CreateButton("★ Valider & gagner", Theme.Green, Color.FromArgb(12, 24, 15), 160, 36);
        btnComplete.Click += async (_, _) => await CompleteSelectedCampaignAsync();
        rowBtns.Controls.AddRange(new Control[] { btnOpenRepo, btnComplete });
        bottomBtns.Controls.AddRange(new Control[] { _chkVerifyGh, rowBtns });

        actionPanel.Controls.Add(_txtFeedback);
        actionPanel.Controls.Add(bottomBtns);
        actionPanel.Controls.Add(lblFb);

        page.Controls.Add(_gridExchange);
        page.Controls.Add(actionPanel);
        page.Controls.Add(filterBar);
        return page;
    }

    private TabPage BuildReposTab()
    {
        var page = new TabPage("Mes dépôts") { BackColor = Theme.Bg, Padding = new Padding(10) };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.Surface, Padding = new Padding(6) };
        var btnAdd = Theme.CreateButton("+ Ajouter un dépôt", Theme.Primary, Color.White, 150, 32);
        btnAdd.Click += async (_, _) => await ShowAddRepoDialogAsync();
        var btnSync = Theme.CreateButton("↻ Sync GitHub", Theme.Surface2, Theme.Text, 130, 32);
        btnSync.Click += async (_, _) => await SyncSelectedRepoAsync();
        var btnDel = Theme.CreateButton("Supprimer", Theme.Surface2, Theme.Red, 105, 32);
        btnDel.Click += async (_, _) => await DeleteSelectedRepoAsync();
        toolbar.Controls.AddRange(new Control[] { btnAdd, btnSync, btnDel });

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 260 };
        _gridRepos.SelectionChanged += (_, _) => UpdateSelectedRepoChart();
        split.Panel1.Controls.Add(_gridRepos);

        _lblRepoDiag.Dock = DockStyle.Bottom;
        _lblRepoDiag.Height = 36;
        _lblRepoDiag.BackColor = Theme.Surface2;
        _lblRepoDiag.ForeColor = Theme.Text;
        _lblRepoDiag.Padding = new Padding(10, 9, 10, 0);
        _lblRepoDiag.Text = "Sélectionnez un dépôt pour afficher son analyse de croissance VB.NET.";
        _repoChart.Dock = DockStyle.Fill;
        split.Panel2.Controls.Add(_repoChart);
        split.Panel2.Controls.Add(_lblRepoDiag);

        page.Controls.Add(split);
        page.Controls.Add(toolbar);
        return page;
    }

    private TabPage BuildCampaignsTab()
    {
        var page = new TabPage("Mes campagnes") { BackColor = Theme.Bg, Padding = new Padding(10) };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.Surface, Padding = new Padding(6) };
        var btnNew = Theme.CreateButton("+ Nouvelle campagne", Theme.Primary, Color.White, 165, 32);
        btnNew.Click += async (_, _) => await ShowNewCampaignDialogAsync();
        var btnPause = Theme.CreateButton("⏸ Pause / ▶ Reprendre", Theme.Surface2, Theme.Gold, 165, 32);
        btnPause.Click += async (_, _) => await ToggleSelectedCampaignPauseAsync();
        var btnCancel = Theme.CreateButton("Annuler (+remb.)", Theme.Surface2, Theme.Red, 135, 32);
        btnCancel.Click += async (_, _) => await CancelSelectedCampaignAsync();
        toolbar.Controls.AddRange(new Control[] { btnNew, btnPause, btnCancel });

        page.Controls.Add(_gridMyCampaigns);
        page.Controls.Add(toolbar);
        return page;
    }

    private TabPage BuildWalletAndLeaderboardTab()
    {
        var page = new TabPage("Portefeuille & Classement") { BackColor = Theme.Bg, Padding = new Padding(10) };

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 580 };
        var lblW = new Label { Text = "Grand livre de mes crédits", Dock = DockStyle.Top, Height = 26, Font = Theme.SectionFont };
        split.Panel1.Padding = new Padding(4);
        split.Panel1.Controls.Add(_gridWallet);
        split.Panel1.Controls.Add(lblW);

        var lblL = new Label { Text = "Classement communautaire (ReputationCalculator.vb)", Dock = DockStyle.Top, Height = 26, Font = Theme.SectionFont };
        split.Panel2.Padding = new Padding(4);
        split.Panel2.Controls.Add(_gridLeaderboard);
        split.Panel2.Controls.Add(lblL);

        page.Controls.Add(split);
        return page;
    }

    // ==================== CHARGEMENT DES DONNÉES ====================

    private async Task RefreshAllAsync()
    {
        SetStatus("Synchronisation avec l'API ASP.NET Core / SQL LocalDB...");
        await Task.WhenAll(
            LoadDashboardAsync(),
            LoadExchangeAsync(),
            LoadMyReposAsync(),
            LoadMyCampaignsAsync(),
            LoadWalletAsync(),
            LoadLeaderboardAsync()
        );
        SetStatus($"Données actualisées à {DateTime.Now:HH:mm:ss} · Moteur VB.NET actif");
    }

    private void UpdateHeaderChrome()
    {
        if (_profile == null) return;
        _lblUserInfo.Text = $"{_profile.DisplayName} (@{_profile.Username}) · {_profile.RankTitle} · {_profile.ReputationScore} rep · Série {_profile.DailyStreak}j";
        _lblCredits.Text = $"★ {_profile.Credits} cr";
        _btnDailyBonus.Visible = _profile.CanClaimDailyBonus;
        _btnDailyBonus.Text = $"🎁 Bonus (+{_profile.NextDailyBonusAmount})";
    }

    private async Task LoadDashboardAsync()
    {
        var res = await _api.GetDashboardAsync();
        if (!res.Success) { SetStatus(res.Message, true); return; }

        var d = res.Data;
        _profile = d.Profile;
        UpdateHeaderChrome();

        _kpiCredits.Text = $"★ {d.Profile.Credits}";
        _kpiCreditsSub.Text = $"Gagnés: {d.Profile.TotalCreditsEarned} | Dépensés: {d.Profile.TotalCreditsSpent}";
        _kpiRep.Text = d.Profile.ReputationScore.ToString();
        _kpiRepSub.Text = d.Profile.RankTitle;
        _kpiActions.Text = $"{d.ActionsTodayCount} / {d.DailyActionLimit}";
        _kpiActionsSub.Text = "Quota anti-abus quotidien (VB.NET)";
        _kpiPool.Text = d.ActiveCampaignsInPool.ToString();
        _kpiPoolSub.Text = $"{d.MyRepositoriesCount} dépôt(s) | {d.CommunityTotalExchanges} échanges";

        _dashChart.SetData("Évolution des étoiles (14 jours)", d.PortfolioGrowthChart);
        _gridDashTx.DataSource = d.RecentTransactions.Select(t => new
        {
            Date = t.CreatedAt.ToLocalTime().ToString("dd/MM HH:mm"),
            Type = t.TypeLabel,
            Description = t.Description,
            Montant = (t.Amount >= 0 ? "+" : "") + t.Amount,
            Solde = t.BalanceAfter
        }).ToList();
    }

    private async Task LoadExchangeAsync()
    {
        var actionFilter = _cboFilterAction.SelectedIndex > 0 ? _cboFilterAction.SelectedItem?.ToString() ?? "" : "";
        var res = await _api.GetCampaignsAsync("", actionFilter, _txtSearch.Text.Trim(), _chkAvailOnly.Checked);
        if (!res.Success) { SetStatus(res.Message, true); return; }

        _exchangeItems = res.Data ?? new List<CampaignDto>();
        _gridExchange.DataSource = _exchangeItems.Select(c => new
        {
            Id = c.Id,
            Action = c.ActionTypeLabel,
            Dépôt = c.RepositoryFullName,
            Titre = c.Title,
            Langage = c.PrimaryLanguage,
            Récompense = $"+{c.RewardCredits} cr",
            Avancement = $"{c.CompletedActions}/{c.TargetActions} ({c.ProgressPercent}%)",
            Statut = c.IsOwnedByMe ? "À moi" : (c.AlreadyCompletedByMe ? "Complétée" : "Disponible")
        }).ToList();
    }

    private async Task LoadMyReposAsync()
    {
        var res = await _api.GetMyRepositoriesAsync();
        if (!res.Success) { SetStatus(res.Message, true); return; }

        _myRepos = res.Data ?? new List<RepositoryDto>();
        _gridRepos.DataSource = _myRepos.Select(r => new
        {
            Id = r.Id,
            Dépôt = r.FullName,
            Catégorie = r.CategoryLabel,
            Langage = r.PrimaryLanguage,
            StarsGH = r.GitHubStars,
            StarsInternes = r.InternalStars,
            Avis = r.InternalFeedbackCount,
            Anomalie = r.GrowthAnalysis != null ? $"{r.GrowthAnalysis.RiskLabel} ({r.GrowthAnalysis.AnomalyScore})" : "—"
        }).ToList();
        UpdateSelectedRepoChart();
    }

    private void UpdateSelectedRepoChart()
    {
        if (_gridRepos.CurrentRow == null || _gridRepos.CurrentRow.Index < 0 || _gridRepos.CurrentRow.Index >= _myRepos.Count)
        {
            return;
        }
        var repo = _myRepos[_gridRepos.CurrentRow.Index];
        _repoChart.SetData($"Croissance — {repo.FullName}", repo.History);
        if (repo.GrowthAnalysis != null)
        {
            _lblRepoDiag.Text = $"[{repo.GrowthAnalysis.RiskLabel} · {repo.GrowthAnalysis.AnomalyScore}/100] Vélocité {repo.GrowthAnalysis.DailyVelocity}/j · Part interne {repo.GrowthAnalysis.InternalRatioPercent}% — {repo.GrowthAnalysis.DiagnosticMessage}";
            _lblRepoDiag.ForeColor = repo.GrowthAnalysis.RiskLevel == AnomalyRiskLevel.High ? Theme.Red
                : repo.GrowthAnalysis.RiskLevel == AnomalyRiskLevel.Moderate ? Theme.Gold
                : Theme.Green;
        }
    }

    private async Task LoadMyCampaignsAsync()
    {
        var res = await _api.GetMyCampaignsAsync();
        if (!res.Success) { SetStatus(res.Message, true); return; }

        _myCampaigns = res.Data ?? new List<CampaignDto>();
        _gridMyCampaigns.DataSource = _myCampaigns.Select(c => new
        {
            Id = c.Id,
            Titre = c.Title,
            Dépôt = c.RepositoryFullName,
            Action = c.ActionTypeLabel,
            Récompense = $"{c.RewardCredits} cr",
            Progression = $"{c.CompletedActions}/{c.TargetActions}",
            Budget = $"{c.SpentCredits}/{c.BudgetCredits} cr",
            Remboursable = $"{c.RefundableCredits} cr",
            Statut = c.StatusLabel
        }).ToList();
    }

    private async Task LoadWalletAsync()
    {
        var res = await _api.GetTransactionsAsync();
        if (!res.Success) return;
        _gridWallet.DataSource = (res.Data ?? new List<CreditTransactionDto>()).Select(t => new
        {
            Date = t.CreatedAt.ToLocalTime().ToString("dd/MM/yy HH:mm"),
            Type = t.TypeLabel,
            Description = t.Description,
            Montant = (t.Amount >= 0 ? "+" : "") + t.Amount,
            Solde = t.BalanceAfter
        }).ToList();
    }

    private async Task LoadLeaderboardAsync()
    {
        var res = await _api.GetLeaderboardAsync();
        if (!res.Success) return;
        _gridLeaderboard.DataSource = (res.Data ?? new List<LeaderboardEntryDto>()).Select(e => new
        {
            Rang = $"#{e.Rank}",
            Membre = $"{e.DisplayName} (@{e.Username})",
            Titre = e.RankTitle,
            Rép = e.ReputationScore,
            Actions = e.ActionsCompleted,
            Avis = e.FeedbacksGiven
        }).ToList();
    }

    // ==================== ACTIONS UTILISATEUR ====================

    private async Task ClaimBonusAsync()
    {
        var res = await _api.ClaimDailyBonusAsync();
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Bonus quotidien", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        MessageBox.Show(res.Data.Message, "Bonus quotidien", MessageBoxButtons.OK, MessageBoxIcon.Information);
        await RefreshAllAsync();
    }

    private async Task CompleteSelectedCampaignAsync()
    {
        var c = SelectedCampaign(_gridExchange, _exchangeItems);
        if (c == null)
        {
            MessageBox.Show("Sélectionnez une campagne dans la liste.", "Place d'échange");
            return;
        }

        var res = await _api.CompleteActionAsync(c.Id, _txtFeedback.Text.Trim(), _chkVerifyGh.Checked);
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Validation refusée (règle VB.NET)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _txtFeedback.Clear();
        MessageBox.Show(res.Data.Message, "Crédits attribués", MessageBoxButtons.OK, MessageBoxIcon.Information);
        await RefreshAllAsync();
    }

    private async Task ShowAddRepoDialogAsync()
    {
        using var dlg = new Form
        {
            Text = "Ajouter un dépôt GitHub",
            Size = new Size(460, 380),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text
        };

        var txtUrl = new TextBox { Location = new Point(20, 38), Width = 404, BackColor = Theme.Bg, ForeColor = Theme.Text, PlaceholderText = "https://github.com/owner/repo" };
        var lblUrlPreview = new Label { Location = new Point(20, 64), Width = 404, Height = 20, ForeColor = Theme.Muted, Font = Theme.SmallFont, Text = "Validation instantanée par GitHubUrlParser.vb" };
        txtUrl.TextChanged += (_, _) =>
        {
            var parsed = GitHubUrlParser.Parse(txtUrl.Text);
            lblUrlPreview.Text = parsed.IsValid ? $"✓ Dépôt détecté : {parsed.FullName}" : parsed.ErrorMessage;
            lblUrlPreview.ForeColor = parsed.IsValid ? Theme.Green : Theme.Red;
        };

        var txtDesc = new TextBox { Location = new Point(20, 110), Width = 404, Height = 64, Multiline = true, BackColor = Theme.Bg, ForeColor = Theme.Text };
        var txtLang = new TextBox { Location = new Point(20, 204), Width = 190, Text = "C#", BackColor = Theme.Bg, ForeColor = Theme.Text };
        var cboCat = new ComboBox { Location = new Point(234, 204), Width = 190, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.Bg, ForeColor = Theme.Text };
        cboCat.DataSource = Enum.GetValues<RepoCategory>();
        var chkSync = new CheckBox { Location = new Point(20, 244), AutoSize = true, Checked = true, Text = "Synchroniser avec l'API publique GitHub", ForeColor = Theme.Text };
        var btnSave = Theme.CreateButton("Ajouter le dépôt", Theme.Primary, Color.White, 404, 36);
        btnSave.Location = new Point(20, 282);
        btnSave.Click += (_, _) =>
        {
            var parsed = GitHubUrlParser.Parse(txtUrl.Text);
            if (!parsed.IsValid)
            {
                MessageBox.Show(parsed.ErrorMessage, "URL invalide (VB.NET)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            dlg.DialogResult = DialogResult.OK;
        };

        dlg.Controls.AddRange(new Control[]
        {
            new Label { Text = "URL GitHub ou owner/repo :", Location = new Point(20, 18), AutoSize = true, ForeColor = Theme.Muted },
            txtUrl, lblUrlPreview,
            new Label { Text = "Description :", Location = new Point(20, 90), AutoSize = true, ForeColor = Theme.Muted },
            txtDesc,
            new Label { Text = "Langage principal :", Location = new Point(20, 184), AutoSize = true, ForeColor = Theme.Muted },
            txtLang,
            new Label { Text = "Catégorie :", Location = new Point(234, 184), AutoSize = true, ForeColor = Theme.Muted },
            cboCat, chkSync, btnSave
        });

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var res = await _api.AddRepositoryAsync(new CreateRepositoryRequest
        {
            Url = txtUrl.Text.Trim(),
            Description = txtDesc.Text.Trim(),
            PrimaryLanguage = txtLang.Text.Trim(),
            Category = (RepoCategory)cboCat.SelectedItem!,
            SyncFromGitHub = chkSync.Checked
        });
        MessageBox.Show(res.Message, res.Success ? "Succès" : "Erreur", MessageBoxButtons.OK,
            res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        if (res.Success) await RefreshAllAsync();
    }

    private async Task SyncSelectedRepoAsync()
    {
        if (_gridRepos.CurrentRow == null || _gridRepos.CurrentRow.Index >= _myRepos.Count) return;
        var repo = _myRepos[_gridRepos.CurrentRow.Index];
        var res = await _api.SyncRepositoryAsync(repo.Id);
        MessageBox.Show(res.Message, res.Success ? "Synchronisation GitHub" : "Info", MessageBoxButtons.OK,
            res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        if (res.Success) await LoadMyReposAsync();
    }

    private async Task DeleteSelectedRepoAsync()
    {
        if (_gridRepos.CurrentRow == null || _gridRepos.CurrentRow.Index >= _myRepos.Count) return;
        var repo = _myRepos[_gridRepos.CurrentRow.Index];
        if (MessageBox.Show($"Supprimer le dépôt {repo.FullName} ?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var res = await _api.DeleteRepositoryAsync(repo.Id);
        MessageBox.Show(res.Message, res.Success ? "Supprimé" : "Erreur");
        if (res.Success) await RefreshAllAsync();
    }

    private async Task ShowNewCampaignDialogAsync()
    {
        if (_myRepos.Count == 0)
        {
            MessageBox.Show("Ajoutez d'abord un dépôt dans l'onglet « Mes dépôts ».", "Campagne");
            return;
        }

        using var dlg = new Form
        {
            Text = "Nouvelle campagne (calcul devis VB.NET)",
            Size = new Size(470, 410),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text
        };

        var cboRepo = new ComboBox { Location = new Point(20, 38), Width = 414, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.Bg, ForeColor = Theme.Text };
        cboRepo.DisplayMember = nameof(RepositoryDto.FullName);
        cboRepo.DataSource = _myRepos;

        var txtTitle = new TextBox { Location = new Point(20, 92), Width = 414, BackColor = Theme.Bg, ForeColor = Theme.Text };
        var txtInstr = new TextBox { Location = new Point(20, 144), Width = 414, Height = 58, Multiline = true, BackColor = Theme.Bg, ForeColor = Theme.Text };

        var cboType = new ComboBox { Location = new Point(20, 232), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.Bg, ForeColor = Theme.Text };
        cboType.DataSource = Enum.GetValues<ExchangeActionType>();
        var numReward = new NumericUpDown { Location = new Point(178, 232), Width = 120, Minimum = 3, Maximum = 40, Value = 5, BackColor = Theme.Bg, ForeColor = Theme.Text };
        var numTarget = new NumericUpDown { Location = new Point(314, 232), Width = 120, Minimum = 1, Maximum = 200, Value = 5, BackColor = Theme.Bg, ForeColor = Theme.Text };

        var lblQuote = new Label { Location = new Point(20, 272), Size = new Size(414, 34), BackColor = Theme.Bg, ForeColor = Theme.Green, Padding = new Padding(8, 8, 0, 0) };

        void UpdateQuote()
        {
            var type = (ExchangeActionType)cboType.SelectedItem!;
            var quote = CreditEngine.CalculateCampaignQuote(type, (int)numReward.Value, (int)numTarget.Value, _profile.Credits);
            lblQuote.Text = $"{quote.Summary} · Reste : {quote.ProjectedRemainingBalance} cr";
            lblQuote.ForeColor = quote.HasSufficientBalance ? Theme.Green : Theme.Red;
        }

        cboType.SelectedIndexChanged += (_, _) =>
        {
            var type = (ExchangeActionType)cboType.SelectedItem!;
            numReward.Minimum = CreditRules.GetMinReward(type);
            numReward.Maximum = CreditRules.GetMaxReward(type);
            numReward.Value = CreditRules.GetRecommendedReward(type);
            UpdateQuote();
        };
        numReward.ValueChanged += (_, _) => UpdateQuote();
        numTarget.ValueChanged += (_, _) => UpdateQuote();
        UpdateQuote();

        var btnCreate = Theme.CreateButton("Réserver & lancer la campagne", Theme.Primary, Color.White, 414, 38);
        btnCreate.Location = new Point(20, 318);
        btnCreate.Click += (_, _) => dlg.DialogResult = DialogResult.OK;

        dlg.Controls.AddRange(new Control[]
        {
            new Label { Text = "Dépôt cible :", Location = new Point(20, 18), AutoSize = true, ForeColor = Theme.Muted },
            cboRepo,
            new Label { Text = "Titre de la campagne :", Location = new Point(20, 72), AutoSize = true, ForeColor = Theme.Muted },
            txtTitle,
            new Label { Text = "Instructions :", Location = new Point(20, 124), AutoSize = true, ForeColor = Theme.Muted },
            txtInstr,
            new Label { Text = "Action :", Location = new Point(20, 212), AutoSize = true, ForeColor = Theme.Muted },
            cboType,
            new Label { Text = "Récompense :", Location = new Point(178, 212), AutoSize = true, ForeColor = Theme.Muted },
            numReward,
            new Label { Text = "Objectif :", Location = new Point(314, 212), AutoSize = true, ForeColor = Theme.Muted },
            numTarget,
            lblQuote, btnCreate
        });

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var res = await _api.CreateCampaignAsync(new CreateCampaignRequest
        {
            RepositoryId = ((RepositoryDto)cboRepo.SelectedItem!).Id,
            Title = txtTitle.Text.Trim(),
            Instructions = txtInstr.Text.Trim(),
            ActionType = (ExchangeActionType)cboType.SelectedItem!,
            RewardCredits = (int)numReward.Value,
            TargetActions = (int)numTarget.Value
        });
        MessageBox.Show(res.Message, res.Success ? "Campagne lancée" : "Refusé", MessageBoxButtons.OK,
            res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        if (res.Success) await RefreshAllAsync();
    }

    private async Task ToggleSelectedCampaignPauseAsync()
    {
        var c = SelectedCampaign(_gridMyCampaigns, _myCampaigns);
        if (c == null) return;
        var next = c.Status == CampaignStatus.Active ? CampaignStatus.Paused : CampaignStatus.Active;
        var res = await _api.UpdateCampaignStatusAsync(c.Id, next);
        MessageBox.Show(res.Message, res.Success ? "Statut mis à jour" : "Erreur");
        if (res.Success) await RefreshAllAsync();
    }

    private async Task CancelSelectedCampaignAsync()
    {
        var c = SelectedCampaign(_gridMyCampaigns, _myCampaigns);
        if (c == null) return;
        if (MessageBox.Show($"Annuler « {c.Title} » et rembourser {c.RefundableCredits} cr ?", "Confirmation", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        var res = await _api.UpdateCampaignStatusAsync(c.Id, CampaignStatus.Cancelled);
        MessageBox.Show(res.Message, res.Success ? "Annulée" : "Erreur");
        if (res.Success) await RefreshAllAsync();
    }

    private async Task LogoutAsync()
    {
        await _api.LogoutAsync();
        _api.Token = string.Empty;
        Close();
    }

    private static CampaignDto SelectedCampaign(DataGridView grid, List<CampaignDto> source)
    {
        if (grid.CurrentRow == null || grid.CurrentRow.Index < 0 || grid.CurrentRow.Index >= source.Count) return null;
        return source[grid.CurrentRow.Index];
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible d'ouvrir le lien : {ex.Message}");
        }
    }

    private void SetStatus(string text, bool isError = false)
    {
        _lblStatusBar.Text = text;
        _lblStatusBar.ForeColor = isError ? Theme.Red : Theme.Muted;
    }
}
