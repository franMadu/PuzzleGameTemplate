using UnityEngine;

// The story, puzzle scores and rewards are stored in the same single save slot.
public static class GameSave
{
    private static string Key(PuzzleCatalog catalog) => catalog.ProgressId + ".SaveSlot";

    public static bool Exists(PuzzleCatalog catalog)
        => PlayerPrefs.HasKey(Key(catalog))
            || StoryProgress.HasSave(catalog)
            || PuzzleProgress.HasSave(catalog)
            || StarEconomy.HasSave(catalog)
            || WallpaperProgress.HasSave(catalog)
            || AyameAppearanceProgress.HasSave(catalog);

    public static void StartNew(PuzzleCatalog catalog)
    {
        StoryProgress.ClearSave(catalog);
        PuzzleProgress.ClearSave(catalog);
        StarEconomy.ClearSave(catalog);
        WallpaperProgress.ClearSave(catalog);
        AyameAppearanceProgress.ClearSave(catalog);
        PlayerPrefs.SetInt(Key(catalog), 1);
        PlayerPrefs.Save();

        PuzzleSession.Chapter = 0;
        PuzzleSession.LibraryChapter = -1;
    }
}
