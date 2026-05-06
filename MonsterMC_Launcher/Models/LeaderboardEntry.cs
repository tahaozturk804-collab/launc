namespace MonsterMC.Models;

public class LeaderboardEntry
{
    public int Rank { get; set; }
    public string Username { get; set; } = string.Empty;
    public long PlayTime { get; set; } // saniye
    public int Score { get; set; }
    public string Medal { get; set; } = string.Empty;

    public string AvatarInitial =>
        string.IsNullOrEmpty(Username) ? "?" : Username[..1].ToUpper();

    public string PlayTimeFormatted
    {
        get
        {
            var ts = TimeSpan.FromSeconds(PlayTime);
            return ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours} saat"
                : $"{ts.Minutes} dk";
        }
    }

    public string RankDisplay => Rank switch
    {
        1 => "🥇",
        2 => "🥈",
        3 => "🥉",
        _ => $"#{Rank}"
    };
}