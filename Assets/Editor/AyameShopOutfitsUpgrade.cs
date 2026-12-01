using System.Linq;
using OneHandPuzzle.Prototypes.NewPuzzle;
using UnityEditor;
using UnityEngine;

public static class AyameShopOutfitsUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Add Prepared Ayame Shop Outfits")]
    public static void Run()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Data/PuzzleCatalog.asset");
        Undo.RecordObject(catalog, "Add prepared Ayame outfits to shop");
        var data = new SerializedObject(catalog);
        var appearances = data.FindProperty("ayameAppearances");
        Add(appearances, "ayame.towel", "Ayame · Toalla", 3,
            "Assets/Art/Ayame/BathOutfit/Ayame_toalla_mediodia.png");
        Add(appearances, "ayame.maid", "Ayame · Maid", 5, AyameMaidSpriteUpgrade.ImagePath);
        data.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("AYAME_SHOP_OUTFITS_ADDED: towel and maid sprites linked to their interaction profiles; existing entries and prices preserved.");
    }

    private static void Add(SerializedProperty appearances, string id, string title, int cost, string imagePath)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(imagePath).OfType<Sprite>().Single();
        var profile = AssetDatabase.LoadAssetAtPath<CharacterInteractionProfile>("Assets/Data/AyameAppearances/" + id + ".asset");
        if (profile == null) throw new System.InvalidOperationException("Missing outfit physics: " + id);
        int index = -1;
        for (int i = 0; i < appearances.arraySize; i++)
            if (appearances.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) { index = i; break; }
        bool added = index < 0;
        if (added) { index = appearances.arraySize; appearances.arraySize++; }
        var entry = appearances.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("id").stringValue = id;
        entry.FindPropertyRelative("title").stringValue = title;
        if (added) entry.FindPropertyRelative("starCost").intValue = cost;
        entry.FindPropertyRelative("portrait").objectReferenceValue = sprite;
        entry.FindPropertyRelative("interaction").objectReferenceValue = profile;
    }
}
