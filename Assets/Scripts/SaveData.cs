using UnityEngine;

// Saves unlocked levels and stars. Also remembers which level was picked in the menu.
public static class SaveData
{
    public const int TotalLevels = 15;
    public static int SelectedLevel = 1;   // pressing Play in the Game scene directly starts Level 1

    public static int Unlocked
    {
        get => PlayerPrefs.GetInt("sky_unlocked", 1);
        set => PlayerPrefs.SetInt("sky_unlocked", value);
    }

    public static int GetStars(int level) => PlayerPrefs.GetInt("sky_stars_" + level, 0);

    public static void SetStars(int level, int stars)
    {
        if (stars > GetStars(level)) PlayerPrefs.SetInt("sky_stars_" + level, stars);
    }

    public static void Save() => PlayerPrefs.Save();
}
