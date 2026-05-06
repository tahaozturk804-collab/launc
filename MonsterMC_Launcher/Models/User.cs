namespace MonsterMC.Models;

public class User
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty; // hashed
    public string Email { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public int Rank { get; set; } = 0;
    public long PlayTime { get; set; } = 0;
    public DateTime RegisteredAt { get; set; } = DateTime.Now;
    public DateTime LastLogin { get; set; } = DateTime.Now;
    public string SelectedProfile { get; set; } = "default";
}