using System.IO;
using System.Security.Cryptography;
using System.Text;
using MonsterMC.Models;
using Newtonsoft.Json;

namespace MonsterMC.Services;

public static class AuthService
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonsterMC");
    private static readonly string UsersFile = Path.Combine(DataDir, "users.txt");
    private static readonly string SessionFile = Path.Combine(DataDir, "session.json");

    public static User? CurrentUser { get; private set; }

    public static void Initialize()
    {
        Directory.CreateDirectory(DataDir);
        if (!File.Exists(UsersFile)) File.WriteAllText(UsersFile, "[]");
        if (!File.Exists(SessionFile)) File.WriteAllText(SessionFile, "{}");
    }

    private static string Hash(string input)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(input + "MonsterMC_SALT_v2");
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLower();
    }

    private static List<User> LoadUsers()
    {
        try
        {
            string json = File.ReadAllText(UsersFile);
            return JsonConvert.DeserializeObject<List<User>>(json) ?? [];
        }
        catch { return []; }
    }

    private static void SaveUsers(List<User> users) =>
        File.WriteAllText(UsersFile, JsonConvert.SerializeObject(users, Formatting.Indented));

    public static (bool Success, string Message) Register(string username, string password, string email)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
            return (false, "Kullanıcı adı en az 3 karakter olmalı.");
        if (password.Length < 6)
            return (false, "Şifre en az 6 karakter olmalı.");

        var users = LoadUsers();
        if (users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            return (false, "Bu kullanıcı adı zaten alınmış.");

        users.Add(new User
        {
            Username = username,
            Password = Hash(password),
            Email = email,
            RegisteredAt = DateTime.Now,
            LastLogin = DateTime.Now
        });
        SaveUsers(users);
        return (true, "Kayıt başarılı!");
    }

    public static (bool Success, string Message) Login(string username, string password, bool rememberMe)
    {
        var users = LoadUsers();
        var user = users.FirstOrDefault(u =>
            u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

        if (user == null) return (false, "Kullanıcı bulunamadı.");
        if (user.Password != Hash(password)) return (false, "Şifre hatalı.");

        user.LastLogin = DateTime.Now;
        SaveUsers(users);
        CurrentUser = user;

        if (rememberMe) SaveSession(username);
        else ClearSession();

        return (true, "Giriş başarılı!");
    }

    private static void SaveSession(string username) =>
        File.WriteAllText(SessionFile,
            JsonConvert.SerializeObject(new { Username = username, SavedAt = DateTime.Now }));

    private static void ClearSession() =>
        File.WriteAllText(SessionFile, "{}");

    public static string? GetSavedSession()
    {
        try
        {
            dynamic? obj = JsonConvert.DeserializeObject(File.ReadAllText(SessionFile));
            return obj?.Username;
        }
        catch { return null; }
    }

    public static void Logout()
    {
        CurrentUser = null;
        ClearSession();
    }

    public static void UpdateUser(User updated)
    {
        var users = LoadUsers();
        int idx = users.FindIndex(u => u.Username == updated.Username);
        if (idx >= 0) { users[idx] = updated; SaveUsers(users); CurrentUser = updated; }
    }
}