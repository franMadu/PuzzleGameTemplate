using System;
using UnityEngine;
using OneHandPuzzle.Prototypes.NewPuzzle;

[Serializable]
public class AyameAppearance
{
    public string id;
    public string title;
    [Min(0)] public int starCost;
    public Sprite portrait;
    public CharacterInteractionProfile interaction;
    public bool IsValid => !string.IsNullOrWhiteSpace(id) && id == id.Trim() && portrait != null && interaction != null;
}

public static class AyameAppearanceProgress
{
    private static string Key(PuzzleCatalog catalog) => catalog.ProgressId + ".Ayame.Selected.v1";
    public static bool HasSave(PuzzleCatalog catalog) => PlayerPrefs.HasKey(Key(catalog));
    public static void ClearSave(PuzzleCatalog catalog) => PlayerPrefs.DeleteKey(Key(catalog));

    public static int SelectedIndex(PuzzleCatalog catalog)
    {
        string selected = PlayerPrefs.GetString(Key(catalog), "");
        for (int i = 0; i < catalog.AyameAppearanceCount; i++)
            if (catalog.AyameAppearanceAt(i)?.id == selected && StarEconomy.OwnsAyameAppearance(catalog, i)) return i;
        for (int i = 0; i < catalog.AyameAppearanceCount; i++)
            if (catalog.AyameAppearanceAt(i)?.starCost == 0 && StarEconomy.OwnsAyameAppearance(catalog, i)) return i;
        return -1;
    }

    public static bool Select(PuzzleCatalog catalog, int index)
    {
        if (!StarEconomy.OwnsAyameAppearance(catalog, index)) return false;
        PlayerPrefs.SetString(Key(catalog), catalog.AyameAppearanceAt(index).id);
        PlayerPrefs.Save();
        return true;
    }
}
