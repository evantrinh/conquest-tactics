// The menu sets these before loading the Battle scene.
// When you press Play inside Battle directly they stay null, and the
// GridManager keeps the level assigned in its Inspector.
public static class GameSession
{
    public static CampaignData selectedCampaign;
    public static LevelData selectedLevel;
    public static bool openLevelSelect;   // set when leaving a battle to pick another level
    public static bool skipIntro;         // set on restart, so the intro is not repeated
}
