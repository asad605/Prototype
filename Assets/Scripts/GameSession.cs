public enum GameMode { None, RaidArena, TowerSiege }

public static class GameSession
{
    public static GameMode SelectedMode = GameMode.None;

    // Chosen before entering Raid Arena. Default = Base tier (2 minutes).
    public static float RaidDuration = 120f;

    // Chosen before entering Tower Siege. Default = Extended (6 minutes).
    public static float SiegeDuration = 360f;
}
