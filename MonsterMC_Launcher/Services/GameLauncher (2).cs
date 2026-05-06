using System.Diagnostics;
using System.IO;
using System.Text;
using MonsterMC.Models;

namespace MonsterMC.Services;

public class LaunchProgressEventArgs(string message, int progress) : EventArgs
{
    public string Message { get; } = message;
    public int Progress { get; } = progress;
}

public static class GameLauncher
{
    public static event EventHandler<LaunchProgressEventArgs>? ProgressChanged;
    public static event EventHandler<bool>? LaunchCompleted;

    private static Process? _gameProcess;
    public static bool IsRunning => _gameProcess is { HasExited: false };

    private const string ServerHost = "play.monstermc.net";
    private const int ServerPort = 25565;

    public static async Task LaunchAsync(LaunchProfile profile, User user)
    {
        try
        {
            _loginSent = false;

            Report("Launcher ayarları kontrol ediliyor...", 5);
            await Task.Delay(300);

            string gameDir = SettingsService.Current.GameDirectory;
            string modsDir = Path.Combine(gameDir, "mods");
            Directory.CreateDirectory(gameDir);
            Directory.CreateDirectory(modsDir);

            // Mod sync
            Report("Modlar hazırlanıyor...", 15);
            await Task.Delay(200);
            await SyncModsForProfileAsync(profile, modsDir);

            // Java
            Report("Java ortamı kontrol ediliyor...", 40);
            await Task.Delay(300);
            string javaPath = ResolveJava(SettingsService.Current.JavaPath);

            Report("Oyun dosyaları kontrol ediliyor...", 55);
            await Task.Delay(400);

            // Fabric için gerekli dosyaları doğrula ve indir
            bool filesOk = await EnsureFabricFilesAsync(profile, gameDir);
            if (!filesOk)
            {
                Report("Hata: Fabric/Minecraft dosyaları bulunamadı. Lütfen önce vanilla launcher ile oynayın.", 0);
                LaunchCompleted?.Invoke(null, false);
                return;
            }

            Report($"play.monstermc.net sunucusuna bağlanılıyor...", 70);
            await Task.Delay(300);

            Report($"MonsterMC {profile.MinecraftVersion} (Fabric {profile.ModLoaderVersion}) başlatılıyor...", 85);
            await Task.Delay(200);

            string args = BuildFabricArgs(profile, user, gameDir);

            var psi = new ProcessStartInfo
            {
                FileName = javaPath,
                Arguments = args,
                WorkingDirectory = gameDir,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            _gameProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _gameProcess.Exited += (_, _) => LaunchCompleted?.Invoke(null, _gameProcess.ExitCode == 0);
            _gameProcess.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null) HandleGameOutput(e.Data, user);
            };
            _gameProcess.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null) HandleGameOutput(e.Data, user);
            };

            _gameProcess.Start();
            _gameProcess.BeginOutputReadLine();
            _gameProcess.BeginErrorReadLine();

            Report("Oyun başlatıldı! İyi oyunlar 🎮", 100);
            // LaunchCompleted, process.Exited event'i tarafından tetiklenecek
        }
        catch (Exception ex)
        {
            Report($"Hata: {ex.Message}", 0);
            LaunchCompleted?.Invoke(null, false);
        }
    }

    // ── Fabric dosyaları mevcut mu? ─────────────────────────────────────
    // Fabric Launcher, .minecraft klasörü yapısını kullanır.
    // Kullanıcının sistemi: %appdata%\.minecraft  (vanilla launcher oluşturur)
    // Biz sadece mevcut kurulumu kullanarak oyunu açıyoruz.
    private static Task<bool> EnsureFabricFilesAsync(LaunchProfile profile, string gameDir)
    {
        // Fabric profile JSON'ı kontrol et
        string versionId = $"fabric-loader-{profile.ModLoaderVersion}-{profile.MinecraftVersion}";
        string versionDir = Path.Combine(gameDir, "versions", versionId);
        string versionJson = Path.Combine(versionDir, $"{versionId}.json");

        // Alternatif: standart .minecraft yapısını ara
        string mcAppData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            ".minecraft");

        // gameDir zaten .minecraft ise veya .minecraft varsa kullan
        if (!Directory.Exists(Path.Combine(gameDir, "versions")) &&
            Directory.Exists(Path.Combine(mcAppData, "versions")))
        {
            // GameDir'i .minecraft olarak güncelle
            SettingsService.Current.GameDirectory = mcAppData;
            SettingsService.Save();
            gameDir = mcAppData;
            versionDir = Path.Combine(gameDir, "versions", versionId);
            versionJson = Path.Combine(versionDir, $"{versionId}.json");
        }

        // Version JSON var mı? (Fabric Launcher Profiler tarafından oluşturulur)
        if (File.Exists(versionJson))
            return Task.FromResult(true);

        // JSON yoksa — kullanıcı Fabric yüklemiş mi kontrol et
        // Herhangi bir fabric versiyonu var mı?
        string versionsDir = Path.Combine(gameDir, "versions");
        if (Directory.Exists(versionsDir))
        {
            var fabricDirs = Directory.GetDirectories(versionsDir)
                .Where(d => Path.GetFileName(d).StartsWith("fabric-loader"))
                .ToArray();

            if (fabricDirs.Length > 0)
                return Task.FromResult(true); // Fabric mevcut
        }

        // Dosyalar yok — false döndür
        return Task.FromResult(false);
    }

    // ── Gerçek Fabric JVM argümanları ───────────────────────────────────
    // Fabric Loader, version JSON'ındaki mainClass ve kütüphaneleri kullanır.
    // Biz de aynı yöntemi izliyoruz: version JSON'ı parse edip doğru classpath kuruyoruz.
    private static string BuildFabricArgs(LaunchProfile profile, User user, string gameDir)
    {
        string versionId = $"fabric-loader-{profile.ModLoaderVersion}-{profile.MinecraftVersion}";
        string versionDir = Path.Combine(gameDir, "versions", versionId);
        string versionJson = Path.Combine(versionDir, $"{versionId}.json");

        // JSON varsa parse et
        if (File.Exists(versionJson))
        {
            return BuildFromVersionJson(versionJson, profile, user, gameDir, versionId);
        }

        // JSON yoksa, varsa herhangi bir fabric versiyonu bul ve onu kullan
        string versionsDir = Path.Combine(gameDir, "versions");
        if (Directory.Exists(versionsDir))
        {
            var fabricDir = Directory.GetDirectories(versionsDir)
                .Where(d => Path.GetFileName(d).Contains(profile.MinecraftVersion) &&
                            Path.GetFileName(d).StartsWith("fabric-loader"))
                .OrderByDescending(d => d)
                .FirstOrDefault();

            if (fabricDir != null)
            {
                string altId = Path.GetFileName(fabricDir);
                string altJson = Path.Combine(fabricDir, $"{altId}.json");
                if (File.Exists(altJson))
                    return BuildFromVersionJson(altJson, profile, user, gameDir, altId);
            }

            // MC versiyonuna bakılmaksızın herhangi bir fabric
            var anyFabric = Directory.GetDirectories(versionsDir)
                .Where(d => Path.GetFileName(d).StartsWith("fabric-loader"))
                .OrderByDescending(d => d)
                .FirstOrDefault();

            if (anyFabric != null)
            {
                string altId = Path.GetFileName(anyFabric);
                string altJson = Path.Combine(anyFabric, $"{altId}.json");
                if (File.Exists(altJson))
                    return BuildFromVersionJson(altJson, profile, user, gameDir, altId);
            }
        }

        // Fallback: Manuel Fabric argümanları
        return BuildFabricArgsFallback(profile, user, gameDir, versionId);
    }

    private static string BuildFromVersionJson(
        string jsonPath, LaunchProfile profile, User user, string gameDir, string versionId)
    {
        try
        {
            var json = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(
                File.ReadAllText(jsonPath))!;

            string mainClass = (string)json.mainClass ?? "net.fabricmc.loader.impl.launch.knot.KnotClient";

            // Libraries -> classpath
            var libs = new List<string>();

            // Version jar
            string versionJar = Path.Combine(gameDir, "versions", versionId, $"{versionId}.jar");
            if (!File.Exists(versionJar))
            {
                // Inherit edilen MC jar'ı kullan
                string? inheritsFrom = (string?)json.inheritsFrom;
                if (inheritsFrom != null)
                {
                    string inheritJar = Path.Combine(gameDir, "versions", inheritsFrom, $"{inheritsFrom}.jar");
                    if (File.Exists(inheritJar)) libs.Add(inheritJar);
                }
            }
            else
            {
                libs.Add(versionJar);
            }

            // Kütüphaneler
            if (json.libraries != null)
            {
                foreach (var lib in json.libraries)
                {
                    try
                    {
                        string? name = (string?)lib.name;
                        if (name == null) continue;

                        string? path = null;

                        // downloads.artifact.path varsa kullan
                        if (lib.downloads?.artifact?.path != null)
                        {
                            path = (string)lib.downloads.artifact.path;
                        }
                        else
                        {
                            // Maven koordinatını yola çevir
                            path = MavenToPath(name);
                        }

                        if (path != null)
                        {
                            string fullPath = Path.Combine(gameDir, "libraries", path);
                            if (File.Exists(fullPath))
                                libs.Add(fullPath);
                        }
                    }
                    catch { }
                }
            }

            string cpSep = OperatingSystem.IsWindows() ? ";" : ":";
            string classpath = string.Join(cpSep, libs.Where(l => !string.IsNullOrEmpty(l)));

            return BuildJvmArgString(profile, user, gameDir, mainClass, classpath,
                                     (string?)json.inheritsFrom ?? profile.MinecraftVersion);
        }
        catch
        {
            return BuildFabricArgsFallback(profile, user, gameDir, versionId);
        }
    }

    private static string MavenToPath(string maven)
    {
        // group:artifact:version -> group/artifact/version/artifact-version.jar
        var parts = maven.Split(':');
        if (parts.Length < 3) return "";
        string group = parts[0].Replace('.', '/');
        string artifact = parts[1];
        string version = parts[2];
        string classifier = parts.Length > 3 ? $"-{parts[3]}" : "";
        return $"{group}/{artifact}/{version}/{artifact}-{version}{classifier}.jar";
    }

    private static string BuildJvmArgString(LaunchProfile profile, User user, string gameDir,
        string mainClass, string classpath, string mcVersion)
    {
        var sb = new StringBuilder();

        // RAM
        sb.Append($"-Xms{profile.RamMin}m ");
        sb.Append($"-Xmx{profile.RamMax}m ");

        // GC
        sb.Append("-XX:+UseG1GC -XX:+ParallelRefProcEnabled -XX:MaxGCPauseMillis=200 ");
        sb.Append("-XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC ");
        sb.Append("-XX:G1NewSizePercent=20 -XX:G1ReservePercent=20 -XX:MaxGCPauseMillis=50 ");
        sb.Append("-XX:G1HeapRegionSize=32M ");

        // Extra args
        if (!string.IsNullOrWhiteSpace(profile.ExtraJvmArgs))
            sb.Append(profile.ExtraJvmArgs.Trim() + " ");

        // Natives
        string nativesDir = Path.Combine(gameDir, "versions", mcVersion, "natives");
        sb.Append($"-Djava.library.path=\"{nativesDir}\" ");
        sb.Append("-Dminecraft.launcher.brand=MonsterMC ");
        sb.Append("-Dminecraft.launcher.version=2.0.0 ");

        // MC jar'ını classpath'e ekle (Fabric KnotClient bunu arar)
        string mcJarPath = Path.Combine(gameDir, "versions", mcVersion, $"{mcVersion}.jar");
        string fullClasspath = classpath;
        string cpSep2 = OperatingSystem.IsWindows() ? ";" : ":";
        if (File.Exists(mcJarPath) && !fullClasspath.Contains(mcJarPath))
            fullClasspath = mcJarPath + cpSep2 + fullClasspath;

        // Classpath + main
        if (!string.IsNullOrEmpty(fullClasspath))
            sb.Append($"-cp \"{fullClasspath}\" ");
        sb.Append(mainClass + " ");

        // Game args
        sb.Append($"--username \"{user.Username}\" ");
        sb.Append($"--uuid \"{Guid.NewGuid()}\" ");
        sb.Append("--accessToken 0 ");
        sb.Append($"--gameDir \"{gameDir}\" ");
        sb.Append($"--assetsDir \"{Path.Combine(gameDir, "assets")}\" ");
        sb.Append($"--version {mcVersion} ");
        sb.Append("--userType legacy ");

        // Direkt sunucuya bağlan
        sb.Append($"--server {ServerHost} ");
        sb.Append($"--port {ServerPort} ");

        return sb.ToString();
    }

    // Fallback: JSON yoksa elle Fabric loader çağır
    private static string BuildFabricArgsFallback(LaunchProfile profile, User user, string gameDir, string versionId)
    {
        var sb = new StringBuilder();

        sb.Append($"-Xms{profile.RamMin}m ");
        sb.Append($"-Xmx{profile.RamMax}m ");
        sb.Append("-XX:+UseG1GC -XX:+ParallelRefProcEnabled -XX:MaxGCPauseMillis=200 ");
        sb.Append("-XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC ");

        if (!string.IsNullOrWhiteSpace(profile.ExtraJvmArgs))
            sb.Append(profile.ExtraJvmArgs.Trim() + " ");

        string nativesDir = Path.Combine(gameDir, "versions", profile.MinecraftVersion, "natives");
        sb.Append($"-Djava.library.path=\"{nativesDir}\" ");
        sb.Append("-Dminecraft.launcher.brand=MonsterMC ");
        sb.Append("-Dminecraft.launcher.version=2.0.0 ");

        // Classpath: Fabric loader jar'ları + MC jar
        var cpEntries = new List<string>();

        // MC vanilla jar
        string mcJar = Path.Combine(gameDir, "versions", profile.MinecraftVersion, $"{profile.MinecraftVersion}.jar");
        if (File.Exists(mcJar)) cpEntries.Add(mcJar);

        // Fabric loader jar'larını libraries klasöründen topla
        string librariesDir = Path.Combine(gameDir, "libraries");
        if (Directory.Exists(librariesDir))
        {
            var fabricJars = Directory.GetFiles(librariesDir, "*.jar", SearchOption.AllDirectories)
                .Where(f => f.Contains("fabric") || f.Contains("mixin") || f.Contains("asm") || f.Contains("sponge"))
                .ToList();
            cpEntries.AddRange(fabricJars);
        }

        // Tüm libraries
        if (Directory.Exists(librariesDir))
        {
            var allJars = Directory.GetFiles(librariesDir, "*.jar", SearchOption.AllDirectories)
                .Where(f => !cpEntries.Contains(f));
            cpEntries.AddRange(allJars);
        }

        string cpSep = OperatingSystem.IsWindows() ? ";" : ":";
        if (cpEntries.Count > 0)
            sb.Append($"-cp \"{string.Join(cpSep, cpEntries)}\" ");

        // Fabric main class
        sb.Append("net.fabricmc.loader.impl.launch.knot.KnotClient ");

        sb.Append($"--username \"{user.Username}\" ");
        sb.Append($"--uuid \"{Guid.NewGuid()}\" ");
        sb.Append("--accessToken 0 ");
        sb.Append($"--gameDir \"{gameDir}\" ");
        sb.Append($"--assetsDir \"{Path.Combine(gameDir, "assets")}\" ");
        sb.Append($"--version {profile.MinecraftVersion} ");
        sb.Append("--userType legacy ");
        sb.Append($"--server {ServerHost} ");
        sb.Append($"--port {ServerPort} ");

        return sb.ToString();
    }

    // ── Mod senkronizasyonu ─────────────────────────────────────────────
    private static async Task SyncModsForProfileAsync(LaunchProfile profile, string modsDir)
    {
        var enabledMods = ModService.Mods
            .Where(m => m.Status == ModStatus.Enabled)
            .ToList();

        if (enabledMods.Count == 0) { Report("Mod yok, devam ediliyor...", 30); return; }

        Report($"{enabledMods.Count} mod hazırlanıyor...", 20);
        await Task.Delay(200);

        int i = 0;
        foreach (var mod in enabledMods)
        {
            i++;
            Report($"Mod: {mod.Name}...", 20 + i * 10 / Math.Max(enabledMods.Count, 1));
            await Task.Delay(50);

            string src = Path.Combine(SettingsService.Current.GameDirectory, "mods_repo", mod.FileName);
            string dst = Path.Combine(modsDir, mod.FileName);
            if (File.Exists(src) && !File.Exists(dst))
                File.Copy(src, dst, overwrite: true);
        }

        Report("Modlar hazır ✓", 35);
        await Task.Delay(150);
    }

    // ── Otomatik /login ─────────────────────────────────────────────────
    private static bool _loginSent = false;

    private static void HandleGameOutput(string line, User user)
    {
        if (_loginSent) return;

        bool joinDetected =
            line.Contains("Joining") ||
            line.Contains("Connected to") ||
            line.Contains("[CHAT]") ||
            line.Contains("Please login") ||
            line.Contains("/login") ||
            line.Contains("Giriş yapmanız") ||
            line.Contains("Bu sunucuya giriş") ||
            line.Contains("Setting user");

        if (joinDetected)
        {
            _loginSent = true;
            Task.Delay(2000).ContinueWith(_ => SendChatCommand($"/login {user.Password}"));
        }
    }

    private static void SendChatCommand(string command)
    {
        try
        {
            if (_gameProcess is { HasExited: false })
            {
                _gameProcess.StandardInput.WriteLine(command);
                _gameProcess.StandardInput.Flush();
            }
        }
        catch { }
    }

    public static void Kill()
    {
        _loginSent = false;
        if (IsRunning) _gameProcess?.Kill(entireProcessTree: true);
    }

    private static string ResolveJava(string configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured)) return configured;

        // Java 21 (Minecraft 1.20.5+ gereksinim)
        string[] candidates =
        [
            @"C:\Program Files\Eclipse Adoptium\jdk-21.0.5.11-hotspot\bin\java.exe",
            @"C:\Program Files\Eclipse Adoptium\jdk-21.0.4.7-hotspot\bin\java.exe",
            @"C:\Program Files\Eclipse Adoptium\jdk-21.0.2.13-hotspot\bin\java.exe",
            @"C:\Program Files\Java\jdk-21\bin\java.exe",
            @"C:\Program Files\Microsoft\jdk-21.0.1.12-hotspot\bin\java.exe",
            @"C:\Program Files\Eclipse Adoptium\jdk-17.0.11.9-hotspot\bin\java.exe",
            @"C:\Program Files\Java\jdk-17\bin\java.exe",
        ];
        foreach (var c in candidates) if (File.Exists(c)) return c;

        // PATH'ten bul
        return "java";
    }

    private static void Report(string message, int progress) =>
        ProgressChanged?.Invoke(null, new LaunchProgressEventArgs(message, progress));
}
