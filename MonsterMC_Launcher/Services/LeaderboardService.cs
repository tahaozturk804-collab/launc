using MonsterMC.Models;

namespace MonsterMC.Services;

public static class LeaderboardService
{
    public static List<LeaderboardEntry> GetTop10() =>
    [
        new() { Rank = 1,  Username = "DragonSlayer99", PlayTime = 720_000, Score = 98_450 },
        new() { Rank = 2,  Username = "NightWolf_TR",   PlayTime = 612_000, Score = 87_230 },
        new() { Rank = 3,  Username = "PixelKnight",    PlayTime = 580_000, Score = 76_800 },
        new() { Rank = 4,  Username = "SkyForge",       PlayTime = 510_000, Score = 65_100 },
        new() { Rank = 5,  Username = "CrystalMage",    PlayTime = 480_000, Score = 58_900 },
        new() { Rank = 6,  Username = "IronHammer",     PlayTime = 420_000, Score = 51_300 },
        new() { Rank = 7,  Username = "StormBringer",   PlayTime = 390_000, Score = 47_700 },
        new() { Rank = 8,  Username = "VoidWalker",     PlayTime = 350_000, Score = 43_100 },
        new() { Rank = 9,  Username = "RedDragon_TR",   PlayTime = 310_000, Score = 38_600 },
        new() { Rank = 10, Username = "LavaBoss",       PlayTime = 290_000, Score = 35_000 },
    ];

    public static int GetUserRank(string username)
    {
        var entry = GetTop10().FirstOrDefault(e =>
            e.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        return entry?.Rank ?? 999;
    }
}