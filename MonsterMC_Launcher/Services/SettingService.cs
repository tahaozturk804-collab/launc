using System.IO;
using MonsterMC.Models;
using Newtonsoft.Json;

namespace MonsterMC.Services;

public class LauncherSettings
{
    public string JavaPath { get; set; } = string.Empty;
    public string GameDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
    public int DefaultRamMb { get; set; } = 4096;
    public bool KeepLauncherOpen { get; set; } = false;
    public bool AutoUpdate { get; set; } = true;
    public string Language { get; set; } = "tr";
    public string Theme { get; set; } = "dark";
    public bool DiscordRpc { get; set; } = true;
    public string SelectedProfile { get; set; } = "Varsayılan";

    public List<LaunchProfile> Profiles { get; set; } =
    [
        new LaunchProfile
        {
            Name = "MonsterMC",
            MinecraftVersion = "1.21.4",
            ModLoader = "Fabric",
            ModLoaderVersion = "0.16.5",
            IconEmoji = "🐉",
            IsDefault = true,
            RamMin = RamHelper.GetDefaultMinRam(),
            RamMax = RamHelper.GetDefaultMaxRam()
        }
    ];
}

/// <summary>
/// PC'nin fiziksel RAM'ine bakarak uygun min/max değerler hesaplar.
/// </summary>
public static class RamHelper
{
    private static readonly long TotalRamMb;

    static RamHelper()
    {
        try
        {
            var info = GC.GetGCMemoryInfo();
            long bytes = info.TotalAvailableMemoryBytes;
            TotalRamMb = bytes > 1024L * 1024 * 512 // > 512 MB ise güvenilir
                ? bytes / 1024 / 1024
                : GetRamFromComputerInfo();
        }
        catch
        {
            TotalRamMb = 8192;
        }
    }

    private static long GetRamFromComputerInfo()
    {
        try
        {
            // Environment ile fiziksel RAM tahmini (64-bit process)
            // .NET 9+ için: GC.GetGCMemoryInfo().TotalAvailableMemoryBytes daha doğru
            var info = GC.GetGCMemoryInfo();
            if (info.TotalAvailableMemoryBytes > 1024L * 1024 * 1024) // > 1 GB ise güvenilir
                return info.TotalAvailableMemoryBytes / 1024 / 1024;

            // Son çare: 8 GB varsay
            return 8192;
        }
        catch { return 8192; }
    }

    /// <summary>PC RAM'inin ~25'i, en az 512 MB, en fazla 4096 MB.</summary>
    public static int GetDefaultMinRam()
    {
        long ram = TotalRamMb;
        int min = (int)(ram / 4);
        min = Math.Max(min, 512);
        min = Math.Min(min, 4096);
        // 512'nin katına yuvarla
        return (min / 512) * 512;
    }

    /// <summary>PC RAM'inin ~50'si, en az 2048 MB, en fazla 8192 MB.</summary>
    public static int GetDefaultMaxRam()
    {
        long ram = TotalRamMb;
        int max = (int)(ram / 2);
        max = Math.Max(max, 2048);
        max = Math.Min(max, 8192);
        return (max / 512) * 512;
    }

    /// <summary>Slider maksimumu için toplam RAM'in %80'i (ya da 16384 üst sınır).</summary>
    public static int GetSliderMaxRam()
    {
        long max = (long)(TotalRamMb * 0.8);
        max = Math.Max(max, 4096);
        max = Math.Min(max, 16384);
        return (int)((max / 512) * 512);
    }

    public static long TotalRamMegabytes => TotalRamMb;
}

public static class SettingsService
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonsterMC");
    private static readonly string SettingsFile = Path.Combine(DataDir, "settings.json");

    public static LauncherSettings Current { get; private set; } = new();

    public static void Initialize()
    {
        Directory.CreateDirectory(DataDir);
        Load();
    }

    public static void Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var loaded = JsonConvert.DeserializeObject<LauncherSettings>(
                    File.ReadAllText(SettingsFile));
                if (loaded != null) Current = loaded;
            }
        }
        catch { Current = new LauncherSettings(); }
    }

    public static void Save() =>
        File.WriteAllText(SettingsFile,
            JsonConvert.SerializeObject(Current, Formatting.Indented));
}
