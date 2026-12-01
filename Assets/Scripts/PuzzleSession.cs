using System.Collections.Generic;
using UnityEngine;

public enum PuzzleMenuPage { Main, Story, Library, Shop, Challenges }

// Only selection data crosses scene boundaries; every scene owns its own objects.
public static class PuzzleSession
{
    public const string MenuScene = "MainMenu";
    public const string StoryScene = "Story";
    public static readonly string[] GameScenes = { "PuzzleEasy", "PuzzleNormal", "PuzzleHard" };
    public static int Chapter { get; set; }
    public static int Difficulty { get; set; }
    public static bool StoryMode { get; set; }
    public static bool TitleDismissed { get; set; }
    private static int titleCoverIndex = -1;
    public static PuzzleMenuPage MenuPage { get; set; }
    public static int LibraryChapter { get; set; } = -1;
    public static int ReplayIndex { get; set; } = -1;
    public static int ReplayEnd { get; set; } = -1;
    public static bool IsReplay => ReplayIndex >= 0;
    public static void EndReplay() { ReplayIndex = -1; ReplayEnd = -1; }

    public static int TitleCoverIndex(int count)
    {
        if (titleCoverIndex < 0 || titleCoverIndex >= count)
            titleCoverIndex = Random.Range(0, count);
        return titleCoverIndex;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Chapter = 0;
        Difficulty = 0;
        StoryMode = false;
        TitleDismissed = false;
        titleCoverIndex = -1;
        MenuPage = PuzzleMenuPage.Main;
        LibraryChapter = -1;
        EndReplay();
    }
}

public static class PuzzleProgress
{
    private static IEnumerable<string> SaveKeys(PuzzleCatalog catalog)
    {
        string gameId = catalog.ProgressId;
        string unlockedKey = gameId + ".Unlocked";
        int count = Mathf.Max(catalog.Count, PlayerPrefs.GetInt(unlockedKey, 1));
        yield return unlockedKey;
        for (int chapter = 0; chapter < count; chapter++)
        {
            yield return gameId + ".Completed." + chapter;
            for (int difficulty = 0; difficulty < PuzzleSession.GameScenes.Length; difficulty++)
            {
                yield return gameId + ".BestStars." + chapter + "." + difficulty;
                yield return gameId + ".BestGrade." + chapter + "." + difficulty;
            }
        }
    }

    public static bool HasSave(PuzzleCatalog catalog)
    {
        foreach (string key in SaveKeys(catalog))
            if (PlayerPrefs.HasKey(key)) return true;
        return false;
    }

    public static void ClearSave(PuzzleCatalog catalog)
    {
        foreach (string key in SaveKeys(catalog)) PlayerPrefs.DeleteKey(key);
    }

    public static int Unlocked(int count, string gameId = "OneHandPuzzle") => Mathf.Clamp(PlayerPrefs.GetInt(gameId + ".Unlocked", 1), 1, count);
    public static int CompletedMask(int chapter, string gameId = "OneHandPuzzle") => PlayerPrefs.GetInt(gameId + ".Completed." + chapter, 0);
    public static int BestStars(int chapter, int difficulty, string gameId = "OneHandPuzzle")
    {
        int saved = Mathf.Clamp(PlayerPrefs.GetInt(gameId + ".BestStars." + chapter + "." + difficulty, 0), 0, 3);
        int legacy = PlayerPrefs.GetInt(gameId + ".BestGrade." + chapter + "." + difficulty, 0);
        return Mathf.Max(saved, PuzzleRating.StarsFromLegacyGrade(legacy));
    }
    public static string BestGrade(int chapter, int difficulty, string gameId = "OneHandPuzzle")
    {
        int saved = PlayerPrefs.GetInt(gameId + ".BestGrade." + chapter + "." + difficulty, 0);
        return saved >= 1 && saved <= 5 ? ((PuzzleGrade)(saved - 1)).ToString() : "";
    }

    public static int Complete(int chapter, int difficulty, int count, int moves, int minimum, string gameId = "OneHandPuzzle", bool unlockNext = true)
    {
        int stars = PuzzleRating.StarsFor(moves, minimum);
        int earned = StarEconomy.RecordResult(gameId, chapter, difficulty, stars, count);
        string key = gameId + ".BestStars." + chapter + "." + difficulty;
        PlayerPrefs.SetInt(key, Mathf.Max(BestStars(chapter, difficulty, gameId), stars));
        PlayerPrefs.SetInt(gameId + ".Completed." + chapter, CompletedMask(chapter, gameId) | (1 << difficulty));
        if (unlockNext) PlayerPrefs.SetInt(gameId + ".Unlocked", Mathf.Max(Unlocked(count, gameId), Mathf.Min(chapter + 2, count)));
        PlayerPrefs.Save();
        return earned;
    }
}
