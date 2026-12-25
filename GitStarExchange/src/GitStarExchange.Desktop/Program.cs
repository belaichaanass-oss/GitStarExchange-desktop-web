using System.Windows.Forms;

namespace GitStarExchange.Desktop;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var api = new DesktopApiClient();
        while (true)
        {
            using var loginForm = new LoginForm(api);
            if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
            {
                break;
            }

            using var mainForm = new MainForm(api, loginForm.AuthenticatedUser);
            Application.Run(mainForm);

            if (!string.IsNullOrEmpty(api.Token))
            {
                // L'utilisateur a fermé la fenêtre principale sans se déconnecter
                break;
            }
        }
    }
}
