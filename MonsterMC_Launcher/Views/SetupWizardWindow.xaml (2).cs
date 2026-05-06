using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using MonsterMC.Models;
using MonsterMC.Services;

namespace MonsterMC.Views;

public class StepItem
{
    public string Title { get; set; } = "";
    public string NumText { get; set; } = "";
    public string NumBg { get; set; } = "#1A1D26";
    public string NumFg { get; set; } = "#888";
    public string TitleColor { get; set; } = "#888888";
    public string TitleWeight { get; set; } = "Normal";
    public string BgColor { get; set; } = "Transparent";
}

public partial class SetupWizardWindow : Window
{
    private int _currentStep = 1;
    private const int TotalSteps = 6;

    public string ChosenDir { get; private set; } = SetupWizard.DefaultGameDir;
    public bool SetupCompleted { get; private set; } = false;

    private static readonly string[] McVersions =
    [
        "1.21.4", "1.21.3", "1.21.1", "1.21",
        "1.20.6", "1.20.4", "1.20.2", "1.20.1",
        "1.19.4", "1.19.2", "1.18.2", "1.17.1", "1.16.5"
    ];

    public SetupWizardWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        CmbMcVersion.ItemsSource = McVersions;
        CmbMcVersion.SelectedIndex = 0;
        TxtInstallDir.Text = SetupWizard.DefaultGameDir;
        UpdateDiskInfo(SetupWizard.DefaultGameDir);
        RefreshSteps();
        RefreshNav();
    }

    // ── Adım navigasyon ────────────────────────────────────────────────
    private void RefreshSteps()
    {
        var steps = new List<StepItem>();
        string[] titles = ["Hos Geldiniz", "Minecraft Surumu", "Yukleyici Secimi",
                           "Kurulum Konumu", "Ozet", "Kurulum"];

        for (int i = 1; i <= TotalSteps; i++)
        {
            bool isCurrent = i == _currentStep;
            bool isDone = i < _currentStep;
            steps.Add(new StepItem
            {
                Title = titles[i - 1],
                NumText = isDone ? "v" : i.ToString(),
                NumBg = isCurrent ? "#7B2FBE" : isDone ? "#2A4A2A" : "#1A1D26",
                NumFg = isCurrent || isDone ? "White" : "#666",
                TitleColor = isCurrent ? "White" : isDone ? "#88CC88" : "#666666",
                TitleWeight = isCurrent ? "SemiBold" : "Normal",
                BgColor = isCurrent ? "#14172000" : "Transparent"
            });
        }
        StepList.ItemsSource = steps;
        TxtStepCounter.Text = _currentStep < TotalSteps ? $"{_currentStep} / {TotalSteps}" : "";
    }

    private void RefreshNav()
    {
        BtnBack.Visibility = _currentStep > 1 && _currentStep < 6 ? Visibility.Visible : Visibility.Collapsed;

        if (_currentStep == 5)
            BtnNext.Content = "Kurulumu Basla";
        else if (_currentStep == 6)
            BtnNext.Visibility = Visibility.Collapsed;
        else
            BtnNext.Content = "Ileri";

        BtnNext.Visibility = _currentStep == 6 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ShowPage(int step)
    {
        Page1.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Page2.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        Page3.Visibility = step == 3 ? Visibility.Visible : Visibility.Collapsed;
        Page4.Visibility = step == 4 ? Visibility.Visible : Visibility.Collapsed;
        Page5.Visibility = step == 5 ? Visibility.Visible : Visibility.Collapsed;
        Page6.Visibility = step == 6 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NextBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentStep == 5)
        {
            StartInstall();
            return;
        }
        _currentStep++;
        if (_currentStep == 5)
        {
            SummaryMcVersion.Text = CmbMcVersion.SelectedItem as string ?? "";
            SummaryDir.Text = TxtInstallDir.Text;
        }
        ShowPage(_currentStep);
        RefreshSteps();
        RefreshNav();
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        _currentStep--;
        ShowPage(_currentStep);
        RefreshSteps();
        RefreshNav();
    }

    // ── Kurulum ────────────────────────────────────────────────────────
    private async void StartInstall()
    {
        _currentStep = 6;
        ShowPage(6);
        RefreshSteps();
        RefreshNav();

        string dir = TxtInstallDir.Text.Trim();
        if (string.IsNullOrWhiteSpace(dir)) dir = SetupWizard.DefaultGameDir;
        ChosenDir = dir;

        await RunInstallAsync(dir);
    }

    private async Task RunInstallAsync(string dir)
    {
        var steps = new (string msg, int pct, Action action)[]
        {
            ("Klasorler olusturuluyor...", 20, () =>
            {
                Directory.CreateDirectory(dir);
                Directory.CreateDirectory(Path.Combine(dir, "mods"));
                Directory.CreateDirectory(Path.Combine(dir, "resourcepacks"));
                Directory.CreateDirectory(Path.Combine(dir, "screenshots"));
                Directory.CreateDirectory(Path.Combine(dir, "saves"));
                Directory.CreateDirectory(Path.Combine(dir, "config"));
            }),
            ("Ayarlar yapılandırılıyor...", 50, () =>
            {
                SettingsService.Initialize();
                var s = SettingsService.Current;
                s.GameDirectory = dir;

                // Secilen MC surumu ile profil olustur
                string mcVer = "";
                Dispatcher.Invoke(() => mcVer = CmbMcVersion.SelectedItem as string ?? "1.21.4");

                s.Profiles.RemoveAll(p => p.ModLoader == "Fabric");
                s.Profiles.Add(new LaunchProfile
                {
                    Name = "MonsterMC",
                    MinecraftVersion = mcVer,
                    ModLoader = "Fabric",
                    ModLoaderVersion = "0.16.5",
                    IconEmoji = "dragon",
                    IsDefault = true,
                    RamMin = RamHelper.GetDefaultMinRam(),
                    RamMax = RamHelper.GetDefaultMaxRam()
                });
                SettingsService.Save();
            }),
            ("Masaustu kisayolu olusturuluyor...", 75, () =>
            {
                CreateDesktopShortcut();
            }),
            ("Kurulum tamamlanıyor...", 95, () =>
            {
                SetupWizard.MarkSetupComplete(dir);
            }),
        };

        foreach (var (msg, pct, action) in steps)
        {
            Dispatcher.Invoke(() =>
            {
                TxtInstallStatus.Text = msg;
                PbInstall.Value = pct;
                TxtProgressPct.Text = $"{pct}%";
            });
            await Task.Run(action);
            await Task.Delay(400);
        }

        Dispatcher.Invoke(() =>
        {
            PbInstall.Value = 100;
            TxtProgressPct.Text = "100%";
            TxtInstallStatus.Text = "Tamamlandi!";
        });

        await Task.Delay(300);

        Dispatcher.Invoke(() =>
        {
            PanelInstalling.Visibility = Visibility.Collapsed;
            PanelDone.Visibility = Visibility.Visible;
            RefreshSteps();
            SetupCompleted = true;
        });
    }

    private static void CreateDesktopShortcut()
    {
        try
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string shortcut = Path.Combine(desktop, "MonsterMC Launcher.lnk");
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            if (string.IsNullOrEmpty(exePath)) return;

            // PowerShell ile kısayol oluştur
            string ps = $@"
$WS = New-Object -ComObject WScript.Shell
$S = $WS.CreateShortcut('{shortcut.Replace("'", "''")}')
$S.TargetPath = '{exePath.Replace("'", "''")}'
$S.WorkingDirectory = '{Path.GetDirectoryName(exePath)?.Replace("'", "''")}'
$S.Description = 'MonsterMC Launcher'
$S.Save()
";
            var psi = new ProcessStartInfo("powershell", $"-NoProfile -NonInteractive -Command \"{ps}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
            var p = Process.Start(psi);
            p?.WaitForExit(5000);
        }
        catch { /* kisayol olusturulamazsa devam et */ }
    }

    // ── Tamamlandı butonları ───────────────────────────────────────────
    private void OpenLauncherBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void OpenFolderBtn_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start("explorer.exe", ChosenDir); } catch { }
    }

    // ── Disk bilgisi ───────────────────────────────────────────────────
    private void TxtInstallDir_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(TxtInstallDir?.Text))
            UpdateDiskInfo(TxtInstallDir.Text);
    }

    private void UpdateDiskInfo(string path)
    {
        try
        {
            string root = Path.GetPathRoot(path) ?? path;
            var drive = new DriveInfo(root);
            long required = 2L * 1024 * 1024 * 1024; // 2 GB
            long free = drive.AvailableFreeSpace;
            if (TxtDiskInfo != null)
                TxtDiskInfo.Text = $"Gerekli bos alan: 2.1 GB";
            if (TxtDiskAvail != null)
                TxtDiskAvail.Text = $"Kullanilabilir alan: {free / 1024.0 / 1024 / 1024:F1} GB";
        }
        catch
        {
            if (TxtDiskInfo != null) TxtDiskInfo.Text = "";
            if (TxtDiskAvail != null) TxtDiskAvail.Text = "";
        }
    }

    private void BrowseDir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "MonsterMC kurulum klasorunu sec",
            InitialDirectory = TxtInstallDir.Text
        };
        if (dlg.ShowDialog() == true)
        {
            TxtInstallDir.Text = dlg.FolderName;
            UpdateDiskInfo(dlg.FolderName);
        }
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}
