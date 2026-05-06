namespace MonsterMC.Models;

public enum ModStatus { Enabled, Disabled, Error }

public class Mod
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public ModStatus Status { get; set; } = ModStatus.Enabled;
    public string FileName { get; set; } = string.Empty;
    public string RequiredLoader { get; set; } = string.Empty; // "Fabric" | "Forge" | "Any" | ""
    public string RequiredMcVersion { get; set; } = string.Empty; // "1.20.4" veya boş = hepsi
    public long SizeBytes { get; set; }
    public string Category { get; set; } = "General";
    public string IconGlyph { get; set; } = "📦";

    public string StatusLabel => Status switch
    {
        ModStatus.Enabled => "Aktif",
        ModStatus.Disabled => "Devre Dışı",
        ModStatus.Error => "Hata",
        _ => "Bilinmiyor"
    };
}