using UnityEngine;

// Stars for a finished level and the best result so far. One for winning, one for losing no ally,
// one for winning within the turn limit. The best result per level is kept in PlayerPrefs.
public static class LevelScore
{
    public const int ParTurns = 8;
    public const int MaxStars = 3;

    public static int Stars(bool won, bool lostAlly, int turns)
    {
        if (!won) return 0;
        return 1 + (lostAlly ? 0 : 1) + (turns <= ParTurns ? 1 : 0);
    }

    public static int Best(LevelData level) => level == null ? 0 : PlayerPrefs.GetInt(Key(level), 0);

    public static void Record(LevelData level, int stars)
    {
        if (level == null || stars <= Best(level)) return;
        PlayerPrefs.SetInt(Key(level), stars);
        PlayerPrefs.Save();
    }

    static string Key(LevelData level) => "stars_" + level.name;
}
