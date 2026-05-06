using System.Windows;
using MonsterMC.Services;
using MonsterMC.Views;

namespace MonsterMC;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AuthService.Initialize();
        SettingsService.Initialize();

        if (!SetupWizard.IsSetupComplete)
        {
            var wizard = new SetupWizardWindow();
            wizard.ShowDialog();

            if (!wizard.SetupCompleted)
            {
                Shutdown();
                return;
            }
        }

        // StartupUri (LoginWindow) otomatik acilacak
    }
}
