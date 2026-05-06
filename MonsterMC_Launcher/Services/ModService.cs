using MonsterMC.Models;
using Newtonsoft.Json;
using System.IO;

namespace MonsterMC.Services;

public static class ModService
{
    private static readonly string ModsDir = Path.Combine(
        SettingsService.Current.GameDirectory, "mods");
    private static readonly string ModsJson = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MonsterMC", "mods.json");

    private static List<Mod> _mods = [];
    public static IReadOnlyList<Mod> Mods => _mods;

    public static void Initialize()
    {
        Directory.CreateDirectory(ModsDir);
        Load();
        if (_mods.Count == 0) SeedDefaultMods();
    }

    private static void SeedDefaultMods()
    {
        _mods =
        [
            // Fabric
            new Mod { Name="Sodium",               Description="Geliştirilmiş render motoru",      Version="0.5.8",   Author="CaffeineMC",  Status=ModStatus.Enabled,  Category="Performans", IconGlyph="⚡", FileName="sodium-0.5.8.jar",        SizeBytes=1_200_000, RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="Iris Shaders",          Description="Optifine uyumlu shader paketi",    Version="1.7.0",   Author="IrisShaders", Status=ModStatus.Enabled,  Category="Görsel",     IconGlyph="🌈", FileName="iris-1.7.0.jar",          SizeBytes=2_400_000, RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="Lithium",               Description="Oyun fiziği optimizasyonu",         Version="0.12.1",  Author="CaffeineMC",  Status=ModStatus.Enabled,  Category="Performans", IconGlyph="🔋", FileName="lithium-0.12.1.jar",      SizeBytes=890_000,   RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="Phosphor",              Description="Işık motoru iyileştirmesi",         Version="0.8.1",   Author="CaffeineMC",  Status=ModStatus.Disabled, Category="Performans", IconGlyph="💡", FileName="phosphor-0.8.1.jar",      SizeBytes=340_000,   RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="FerriteCore",           Description="RAM kullanımını azaltır",           Version="6.0.1",   Author="malte0811",   Status=ModStatus.Enabled,  Category="Performans", IconGlyph="🧲", FileName="ferritecore-6.0.1.jar",   SizeBytes=210_000,   RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="ModMenu",               Description="Mod listesi arayüzü",               Version="9.2.0",   Author="Prospector",  Status=ModStatus.Enabled,  Category="Arayüz",     IconGlyph="📋", FileName="modmenu-9.2.0.jar",       SizeBytes=580_000,   RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="Roughly Enough Items",  Description="Eşya tarifi görüntüleyici",         Version="14.0.0",  Author="shedaniel",   Status=ModStatus.Enabled,  Category="Yardımcı",   IconGlyph="📖", FileName="rei-14.0.0.jar",          SizeBytes=3_100_000, RequiredLoader="Fabric", RequiredMcVersion="" },
            new Mod { Name="Continuity",            Description="Bağlantılı doku desteği",           Version="3.0.0",   Author="Pepper_Bell", Status=ModStatus.Disabled, Category="Görsel",     IconGlyph="🧩", FileName="continuity-3.0.0.jar",    SizeBytes=450_000,   RequiredLoader="Fabric", RequiredMcVersion="" },
            // Forge
            new Mod { Name="JourneyMap",            Description="Mini harita ve dünya haritası",     Version="5.9.18",  Author="techbrew",    Status=ModStatus.Enabled,  Category="Yardımcı",   IconGlyph="🗺", FileName="journeymap-5.9.18.jar",   SizeBytes=4_200_000, RequiredLoader="Forge",  RequiredMcVersion="" },
            new Mod { Name="JEI",                   Description="Just Enough Items — tarif görücü",  Version="15.3.0",  Author="mezz",        Status=ModStatus.Enabled,  Category="Yardımcı",   IconGlyph="📗", FileName="jei-15.3.0.jar",          SizeBytes=1_800_000, RequiredLoader="Forge",  RequiredMcVersion="" },
            new Mod { Name="BetterFps",             Description="FPS ve performans iyileştirmesi",   Version="2.0.0",   Author="Guichaguri",  Status=ModStatus.Enabled,  Category="Performans", IconGlyph="🚀", FileName="betterfps-2.0.0.jar",     SizeBytes=520_000,   RequiredLoader="Forge",  RequiredMcVersion="" },
            // Any
            new Mod { Name="OptiFine",              Description="Grafik ve shader optimizasyonu",    Version="HD_U_I7", Author="sp614x",      Status=ModStatus.Disabled, Category="Görsel",     IconGlyph="✨", FileName="optifine-hd-u-i7.jar",    SizeBytes=5_100_000, RequiredLoader="Any",    RequiredMcVersion="" },
        ];
        Save();
    }

    private static void Load()
    {
        try
        {
            if (File.Exists(ModsJson))
                _mods = JsonConvert.DeserializeObject<List<Mod>>(File.ReadAllText(ModsJson)) ?? [];
        }
        catch { _mods = []; }
    }

    private static void Save() =>
        File.WriteAllText(ModsJson, JsonConvert.SerializeObject(_mods, Formatting.Indented));

    public static void ToggleMod(Mod mod)
    {
        mod.Status = mod.Status == ModStatus.Enabled ? ModStatus.Disabled : ModStatus.Enabled;
        Save();
    }

    public static void RemoveMod(Mod mod) { _mods.Remove(mod); Save(); }

    // Profile'a göre uyumlu etkin modları döndür
    public static IReadOnlyList<Mod> GetModsForProfile(LaunchProfile profile)
    {
        return _mods
            .Where(m => m.Status == ModStatus.Enabled)
            .Where(m =>
            {
                if (string.IsNullOrEmpty(m.RequiredLoader) || m.RequiredLoader == "Any") return true;
                if (!string.Equals(m.RequiredLoader, profile.ModLoader, StringComparison.OrdinalIgnoreCase)) return false;
                if (!string.IsNullOrEmpty(m.RequiredMcVersion) && m.RequiredMcVersion != profile.MinecraftVersion) return false;
                return true;
            })
            .ToList();
    }

    public static string FormatSize(long bytes) =>
        bytes >= 1_000_000 ? $"{bytes / 1_000_000.0:F1} MB" : $"{bytes / 1000} KB";
}