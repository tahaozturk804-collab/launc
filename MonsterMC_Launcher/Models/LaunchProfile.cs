namespace MonsterMC.Models;

public class LaunchProfile
{
    public string Name { get; set; } = "Varsayılan";
    public string MinecraftVersion { get; set; } = "1.20.4";
    public string ModLoader { get; set; } = "Fabric"; // Fabric | Forge | Quilt | Vanilla
    public string ModLoaderVersion { get; set; } = "0.15.7";
    public string JavaPath { get; set; } = string.Empty;
    public int RamMin { get; set; } = 2048;
    public int RamMax { get; set; } = 4096;
    public string ExtraJvmArgs { get; set; } = string.Empty;
    public bool IsDefault { get; set; } = false;
    public string IconEmoji { get; set; } = "🎮";
    public DateTime LastPlayed { get; set; } = DateTime.MinValue;
    public long TotalPlaySeconds { get; set; } = 0;
}