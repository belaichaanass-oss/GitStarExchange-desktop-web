using System.Drawing;
using System.Windows.Forms;
using GitStarExchange.Contracts.Dtos;

namespace GitStarExchange.Desktop;

internal sealed class LoginForm : Form
{
    private readonly DesktopApiClient _api;
    private readonly TextBox _txtServer;
    private readonly TextBox _txtLoginId;
    private readonly TextBox _txtLoginPwd;
    private readonly TextBox _txtRegUser;
    private readonly TextBox _txtRegDisplay;
    private readonly TextBox _txtRegEmail;
    private readonly TextBox _txtRegPwd;
    private readonly TextBox _txtRegGitHub;
    private readonly Label _lblStatus;

    public DeveloperProfileDto AuthenticatedUser { get; private set; }

    public LoginForm(DesktopApiClient api)
    {
        _api = api;

        Text = "GitStarExchange .NET — Connexion Desktop (C# + VB.NET)";
        Size = new Size(470, 520);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;

        var lblBrand = new Label
        {
            Text = "★ GitStarExchange .NET",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = Theme.Gold,
            Location = new Point(24, 18),
            AutoSize = true
        };

        var lblSub = new Label
        {
            Text = "Client Desktop WinForms connecté à l'API ASP.NET Core & SQL LocalDB",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            Location = new Point(26, 50),
            AutoSize = true
        };

        var lblServer = new Label
        {
            Text = "URL du serveur API :",
            Location = new Point(26, 80),
            AutoSize = true,
            ForeColor = Theme.Muted
        };

        _txtServer = new TextBox
        {
            Text = _api.BaseUrl,
            Location = new Point(26, 100),
            Width = 400,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle
        };

        var tabs = new TabControl
        {
            Location = new Point(24, 138),
            Size = new Size(406, 280)
        };

        // Onglet Connexion
        var tabLogin = new TabPage("Connexion") { BackColor = Theme.Surface, ForeColor = Theme.Text };
        tabLogin.Controls.Add(new Label { Text = "E-mail ou nom d'utilisateur :", Location = new Point(16, 18), AutoSize = true, ForeColor = Theme.Muted });
        _txtLoginId = new TextBox { Location = new Point(16, 38), Width = 362, BackColor = Theme.Bg, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle, Text = "anas@gitstar.local" };
        tabLogin.Controls.Add(_txtLoginId);

        tabLogin.Controls.Add(new Label { Text = "Mot de passe :", Location = new Point(16, 74), AutoSize = true, ForeColor = Theme.Muted });
        _txtLoginPwd = new TextBox { Location = new Point(16, 94), Width = 362, UseSystemPasswordChar = true, BackColor = Theme.Bg, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle, Text = "Admin123!" };
        tabLogin.Controls.Add(_txtLoginPwd);

        var btnLogin = Theme.CreateButton("Se connecter", Theme.Primary, Color.White, 362, 38);
        btnLogin.Location = new Point(16, 134);
        btnLogin.Click += async (_, _) => await DoLoginAsync();
        tabLogin.Controls.Add(btnLogin);

        var lblDemo = new Label { Text = "Comptes démo :", Location = new Point(16, 186), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont };
        tabLogin.Controls.Add(lblDemo);

        var btnAnas = Theme.CreateButton("Anas (Admin)", Theme.Surface2, Theme.Gold, 114, 28);
        btnAnas.Location = new Point(16, 206);
        btnAnas.Click += (_, _) => { _txtLoginId.Text = "anas@gitstar.local"; _txtLoginPwd.Text = "Admin123!"; };
        var btnSara = Theme.CreateButton("Sara (Membre)", Theme.Surface2, Theme.Text, 114, 28);
        btnSara.Location = new Point(140, 206);
        btnSara.Click += (_, _) => { _txtLoginId.Text = "sara@gitstar.local"; _txtLoginPwd.Text = "Demo123!"; };
        var btnKarim = Theme.CreateButton("Karim (Membre)", Theme.Surface2, Theme.Text, 114, 28);
        btnKarim.Location = new Point(264, 206);
        btnKarim.Click += (_, _) => { _txtLoginId.Text = "karim@gitstar.local"; _txtLoginPwd.Text = "Demo123!"; };
        tabLogin.Controls.AddRange(new Control[] { btnAnas, btnSara, btnKarim });

        // Onglet Inscription
        var tabReg = new TabPage("Inscription (+50 cr)") { BackColor = Theme.Surface, ForeColor = Theme.Text };
        _txtRegUser = AddLabeledBox(tabReg, "Nom d'utilisateur :", 14, 14, 174);
        _txtRegDisplay = AddLabeledBox(tabReg, "Nom affiché :", 204, 14, 174);
        _txtRegEmail = AddLabeledBox(tabReg, "Adresse e-mail :", 14, 62, 364);
        _txtRegPwd = AddLabeledBox(tabReg, "Mot de passe (6+ car.) :", 14, 110, 174, true);
        _txtRegGitHub = AddLabeledBox(tabReg, "Pseudo GitHub :", 204, 110, 174);

        var btnReg = Theme.CreateButton("Créer le compte (+50 crédits)", Theme.Green, Color.FromArgb(12, 24, 15), 364, 38);
        btnReg.Location = new Point(14, 174);
        btnReg.Click += async (_, _) => await DoRegisterAsync();
        tabReg.Controls.Add(btnReg);

        tabs.TabPages.Add(tabLogin);
        tabs.TabPages.Add(tabReg);

        _lblStatus = new Label
        {
            Text = "Prêt. Assurez-vous que GitStarExchange.Web tourne sur le port 5080.",
            ForeColor = Theme.Muted,
            Font = Theme.SmallFont,
            Location = new Point(26, 430),
            Size = new Size(402, 36)
        };

        Controls.AddRange(new Control[] { lblBrand, lblSub, lblServer, _txtServer, tabs, _lblStatus });
        AcceptButton = btnLogin;
    }

    private static TextBox AddLabeledBox(Control parent, string label, int x, int y, int width, bool isPassword = false)
    {
        parent.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont });
        var tb = new TextBox
        {
            Location = new Point(x, y + 18),
            Width = width,
            UseSystemPasswordChar = isPassword,
            BackColor = Theme.Bg,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle
        };
        parent.Controls.Add(tb);
        return tb;
    }

    private async Task DoLoginAsync()
    {
        _api.BaseUrl = _txtServer.Text.Trim();
        _lblStatus.ForeColor = Theme.Muted;
        _lblStatus.Text = "Connexion en cours...";

        var res = await _api.LoginAsync(_txtLoginId.Text.Trim(), _txtLoginPwd.Text);
        if (!res.Success)
        {
            _lblStatus.ForeColor = Theme.Red;
            _lblStatus.Text = res.Message;
            return;
        }

        _api.Token = res.Data.Token;
        AuthenticatedUser = res.Data.User;
        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task DoRegisterAsync()
    {
        _api.BaseUrl = _txtServer.Text.Trim();
        _lblStatus.ForeColor = Theme.Muted;
        _lblStatus.Text = "Création du compte...";

        var res = await _api.RegisterAsync(new RegisterRequest
        {
            Username = _txtRegUser.Text.Trim(),
            DisplayName = _txtRegDisplay.Text.Trim(),
            Email = _txtRegEmail.Text.Trim(),
            Password = _txtRegPwd.Text,
            GitHubUsername = _txtRegGitHub.Text.Trim()
        });

        if (!res.Success)
        {
            _lblStatus.ForeColor = Theme.Red;
            _lblStatus.Text = res.Message;
            return;
        }

        _api.Token = res.Data.Token;
        AuthenticatedUser = res.Data.User;
        DialogResult = DialogResult.OK;
        Close();
    }
}
