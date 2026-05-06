using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using MonsterMC.Models;
using MonsterMC.Services;

namespace MonsterMC.Views;

public partial class SettingsWindow : Window
{
    // Sadece Fabric — başka loader yok
    private static readonly string[] McVersions =
    [
        "1.21.4", "1.21.3", "1.21.1", "1.21",
        "1.20.6", "1.20.4", "1.20.2", "1.20.1",
        "1.19.4", "1.19.2",
        "1.18.2", "1.17.1", "1.16.5"
    ];

    private static readonly string[] FabricVersions =
    [
        "0.16.5", "0.16.4", "0.16.3", "0.15.11", "0.15.7", "0.15.3", "0.14.25"
    ];

    private LaunchProfile? _editingProfile;
    private bool _loading = true;

    public SettingsWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
        _loading = true;
        SettingsService.Initialize();
        var s = SettingsService.Current;

        // PC RAM bilgisini göster
        long totalRam = RamHelper.TotalRamMegabytes;
        TxtRamInfo.Text = $"Toplam RAM: {totalRam} MB ({totalRam / 1024.0:F1} GB)";

        // Slider maks = PC RAM'inin %80'i
        int sliderMax = RamHelper.GetSliderMaxRam();
        SldRamMin.Maximum = sliderMax;
        SldRamMax.Maximum = sliderMax;
        SldRamMin.Minimum = 512;
        SldRamMax.Minimum = 1024;

        // Profiller — sadece Fabric profilleri göster, yoksa oluştur
        EnsureFabricProfile();
        var fabricProfiles = s.Profiles.Where(p => p.ModLoader == "Fabric").ToList();
        CmbProfile.ItemsSource = fabricProfiles.Select(p => p.Name).ToList();
        var defIdx = fabricProfiles.FindIndex(p => p.IsDefault);
        CmbProfile.SelectedIndex = defIdx >= 0 ? defIdx : 0;

        // MC sürümleri
        CmbMcVersion.ItemsSource = McVersions;

        // Fabric loader sürümleri
        CmbLoaderVersion.ItemsSource = FabricVersions;

        // Genel ayarlar
        TxtJavaPath.Text = s.JavaPath;
        TxtGameDir.Text  = s.GameDirectory;
        ChkKeepOpen.IsChecked   = !s.KeepLauncherOpen;
        ChkAutoUpdate.IsChecked = s.AutoUpdate;
        ChkDiscordRpc.IsChecked = s.DiscordRpc;

        _loading = false;
        LoadProfileDetails();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Ayarlar yüklenirken hata oluştu:\n{ex.Message}",
                "Hata", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private static void EnsureFabricProfile()
    {
        var s = SettingsService.Current;
        if (!s.Profiles.Any(p => p.ModLoader == "Fabric"))
        {
            s.Profiles.Add(new LaunchProfile
            {
                Name = "MonsterMC",
                MinecraftVersion = "1.21.4",
                ModLoader = "Fabric",
                ModLoaderVersion = "0.16.5",
                IconEmoji = "🐉",
                IsDefault = true,
                RamMin = RamHelper.GetDefaultMinRam(),
                RamMax = RamHelper.GetDefaultMaxRam()
            });
        }
        // Tüm non-Fabric profilleri kaldır
        s.Profiles.RemoveAll(p => p.ModLoader != "Fabric");
    }

    private void LoadProfileDetails()
    {
        if (_loading || CmbProfile.SelectedIndex < 0) return;

        var fabricProfiles = SettingsService.Current.Profiles.Where(p => p.ModLoader == "Fabric").ToList();
        if (CmbProfile.SelectedIndex >= fabricProfiles.Count) return;

        _editingProfile = fabricProfiles[CmbProfile.SelectedIndex];

        CmbMcVersion.SelectedItem = _editingProfile.MinecraftVersion;
        if (CmbMcVersion.SelectedIndex < 0) CmbMcVersion.SelectedIndex = 0;

        CmbLoaderVersion.SelectedItem = _editingProfile.ModLoaderVersion;
        if (CmbLoaderVersion.SelectedIndex < 0) CmbLoaderVersion.SelectedIndex = 0;

        // RAM slider'larını PC değerlerine göre ayarla
        // Profile'da kayıtlı değer yoksa (0 veya çok küçük) otomatik hesapla
        int ramMin = _editingProfile.RamMin > 0 ? _editingProfile.RamMin : RamHelper.GetDefaultMinRam();
        int ramMax = _editingProfile.RamMax > 0 ? _editingProfile.RamMax : RamHelper.GetDefaultMaxRam();

        // Slider maks'ını aşmaması için klamp
        ramMin = Math.Min(ramMin, (int)SldRamMin.Maximum);
        ramMax = Math.Min(ramMax, (int)SldRamMax.Maximum);

        SldRamMin.Value = ramMin;
        SldRamMax.Value = ramMax;
        TxtExtraJvm.Text = _editingProfile.ExtraJvmArgs;
    }

    private void CmbProfile_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        => LoadProfileDetails();

    private void SldRamMin_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (RunRamMin == null) return;
        int val = (int)(Math.Round(e.NewValue / 512.0) * 512);
        RunRamMin.Text = FormatRam(val);
        // Min max'ı geçemesin
        if (SldRamMax != null && val >= SldRamMax.Value)
            SldRamMax.Value = Math.Min(val + 512, SldRamMax.Maximum);
    }

    private void SldRamMax_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (RunRamMax == null) return;
        int val = (int)(Math.Round(e.NewValue / 512.0) * 512);
        RunRamMax.Text = FormatRam(val);
    }

    private static string FormatRam(int mb)
    {
        if (mb >= 1024 && mb % 1024 == 0)
            return $"{mb / 1024} GB ({mb} MB)";
        return $"{mb} MB";
    }

    private void BrowseJava_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Java Executable|java.exe;java|All Files|*.*",
            Title = "Java Seç"
        };
        if (dlg.ShowDialog() == true) TxtJavaPath.Text = dlg.FileName;
    }

    private void BrowseGameDir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "MonsterMC oyun dizinini sec",
            InitialDirectory = string.IsNullOrEmpty(TxtGameDir.Text)
                ? SetupWizard.DefaultGameDir
                : TxtGameDir.Text
        };
        if (dlg.ShowDialog() == true)
            TxtGameDir.Text = dlg.FolderName;
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        int count = SettingsService.Current.Profiles.Count(p => p.ModLoader == "Fabric") + 1;
        string name = $"Fabric Profil {count}";

        SettingsService.Current.Profiles.Add(new LaunchProfile
        {
            Name = name,
            ModLoader = "Fabric",
            MinecraftVersion = "1.21.4",
            ModLoaderVersion = "0.16.5",
            RamMin = RamHelper.GetDefaultMinRam(),
            RamMax = RamHelper.GetDefaultMaxRam()
        });
        var fabricProfiles = SettingsService.Current.Profiles.Where(p => p.ModLoader == "Fabric").ToList();
        CmbProfile.ItemsSource = fabricProfiles.Select(p => p.Name).ToList();
        CmbProfile.SelectedIndex = fabricProfiles.Count - 1;
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var s = SettingsService.Current;

        s.JavaPath       = TxtJavaPath.Text.Trim();
        s.GameDirectory  = TxtGameDir.Text.Trim();
        s.KeepLauncherOpen = !(ChkKeepOpen.IsChecked ?? false);
        s.AutoUpdate     = ChkAutoUpdate.IsChecked ?? true;
        s.DiscordRpc     = ChkDiscordRpc.IsChecked ?? true;

        if (_editingProfile != null)
        {
            // Bu profili default yap
            foreach (var p in s.Profiles) p.IsDefault = false;
            _editingProfile.IsDefault = true;

            _editingProfile.MinecraftVersion = CmbMcVersion.SelectedItem as string ?? _editingProfile.MinecraftVersion;
            _editingProfile.ModLoaderVersion = CmbLoaderVersion.SelectedItem as string ?? _editingProfile.ModLoaderVersion;
            _editingProfile.ModLoader        = "Fabric"; // her zaman Fabric
            _editingProfile.RamMin           = (int)(Math.Round(SldRamMin.Value / 512.0) * 512);
            _editingProfile.RamMax           = (int)(Math.Round(SldRamMax.Value / 512.0) * 512);
            _editingProfile.ExtraJvmArgs     = TxtExtraJvm.Text.Trim();
            _editingProfile.JavaPath         = TxtJavaPath.Text.Trim();
        }

        SettingsService.Save();

        TxtSaveStatus.Text = "✓ Ayarlar kaydedildi";
        TxtSaveStatus.Visibility = Visibility.Visible;

        var timer = new System.Windows.Threading.DispatcherTimer
            { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => { TxtSaveStatus.Visibility = Visibility.Collapsed; timer.Stop(); };
        timer.Start();
    }

    private void AutoRamBtn_Click(object sender, RoutedEventArgs e)
    {
        SldRamMin.Value = RamHelper.GetDefaultMinRam();
        SldRamMax.Value = RamHelper.GetDefaultMaxRam();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
