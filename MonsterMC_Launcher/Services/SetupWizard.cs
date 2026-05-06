using System.IO;

namespace MonsterMC.Services;

public static class SetupWizard
{
    private static readonly string AppDataRoaming =
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    public static string DefaultGameDir =>
        Path.Combine(AppDataRoaming, "MonsterMC");

    private static string SetupFlagFile =>
        Path.Combine(AppDataRoaming, "MonsterMC", ".setup_complete");

    public static bool IsSetupComplete =>
        File.Exists(SetupFlagFile);

    public static void MarkSetupComplete(string chosenDir)
    {
        Directory.CreateDirectory(chosenDir);
        // Gerekli alt klasörler
        Directory.CreateDirectory(Path.Combine(chosenDir, "mods"));
        Directory.CreateDirectory(Path.Combine(chosenDir, "resourcepacks"));
        Directory.CreateDirectory(Path.Combine(chosenDir, "screenshots"));
        Directory.CreateDirectory(Path.Combine(chosenDir, "saves"));

        // Setup tamamlandı flag'i
        string flag = Path.Combine(chosenDir, ".setup_complete");
        File.WriteAllText(flag, DateTime.Now.ToString("o"));
    }
}
