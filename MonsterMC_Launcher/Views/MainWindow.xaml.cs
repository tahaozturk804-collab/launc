using System.Windows;
using System.Windows.Input;
using MonsterMC.Models;
using MonsterMC.Services;

namespace MonsterMC.Views;

public partial class MainWindow : Window
{
    private LaunchProfile _activeProfile = new();

    public MainWindow()
    {
        InitializeComponent();
        ModService.Initialize();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadUserData();
        LoadProfile();
        LoadSidebarMods();
        LoadLeaderboard();
        SetLaunchStatus("Başlatmaya hazır.");
    }

    private void LoadUserData()
    {
        var user = AuthService.CurrentUser!;
        TxtWelcome.Text = "Hoş geldin,";
        TxtUsername.Text = user.Username;
        TxtAvatarInitial.Text = user.Username[..1].ToUpper();
        TxtSidebarUsername.Text = user.Username;
    }

    private void LoadProfile()
    {
        _activeProfile = SettingsService.Current.Profiles
                             .FirstOrDefault(p => p.IsDefault)
                         ?? SettingsService.Current.Profiles.First();

        TxtLoaderName.Text = $"{_activeProfile.ModLoader}-{_activeProfile.ModLoaderVersion}";
        TxtMcVersion.Text = _activeProfile.MinecraftVersion;
    }

    private void LoadSidebarMods()
    {
        // Seçili profile uyumlu aktif modları göster
        var profileMods = ModService.GetModsForProfile(_activeProfile).Take(8).ToList();
        SidebarModList.ItemsSource = profileMods;
        TxtModCount.Text = profileMods.Count.ToString();
    }

    private void LoadLeaderboard() =>
        LeaderboardList.ItemsSource = LeaderboardService.GetTop10();

    private async void PlayButton_Click(object sender, RoutedEventArgs e)
    {
        if (GameLauncher.IsRunning) { SetLaunchStatus("Oyun zaten çalışıyor."); return; }

        BtnPlay.IsEnabled = false;
        ProgressTrack.Visibility = Visibility.Visible;
        ProgressFill.Width = 0;

        GameLauncher.ProgressChanged += OnLaunchProgress;
        GameLauncher.LaunchCompleted += OnLaunchCompleted;

        await GameLauncher.LaunchAsync(_activeProfile, AuthService.CurrentUser!);
    }

    private void OnLaunchProgress(object? sender, LaunchProgressEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            SetLaunchStatus(e.Message);
            ProgressFill.Width = ProgressTrack.ActualWidth * e.Progress / 100.0;
        });
    }

    private void OnLaunchCompleted(object? sender, bool success)
    {
        Dispatcher.Invoke(() =>
        {
            GameLauncher.ProgressChanged -= OnLaunchProgress;
            GameLauncher.LaunchCompleted -= OnLaunchCompleted;
            BtnPlay.IsEnabled = true;
            ProgressFill.Width = 0;

            if (!success)
            {
                SetLaunchStatus("Oyun kapandı veya hata oluştu. Tekrar oyna butonuna bas.");
            }
            else
            {
                // Oyun normal kapandı
                SetLaunchStatus("Başlatmaya hazır.");
            }
        });
    }

    private void SetLaunchStatus(string message) => TxtLaunchStatus.Text = message;

    private void NavBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: "settings" })
        {
            new SettingsWindow().ShowDialog();
            LoadProfile();
            LoadSidebarMods();
        }
    }

    private void NavModsBtn_Click(object sender, RoutedEventArgs e)
    {
        new ModManagerWindow().ShowDialog();
        LoadSidebarMods();
    }

    private void AddModBtn_Click(object sender, RoutedEventArgs e)
    {
        new ModManagerWindow().ShowDialog();
        LoadSidebarMods();
    }

    private void ChangeProfileBtn_Click(object sender, RoutedEventArgs e)
    {
        new SettingsWindow().ShowDialog();
        LoadProfile();
        LoadSidebarMods(); // profil değişince modlar da güncellenir
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}