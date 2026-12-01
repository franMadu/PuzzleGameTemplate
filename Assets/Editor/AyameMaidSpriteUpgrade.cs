using UnityEditor;
using UnityEngine;

public static class AyameMaidSpriteUpgrade
{
    public const string ImagePath = "Assets/Art/Ayame/MaidOutfit/Ayame_maid_mediodia.png";

    [MenuItem("Tools/One Hand Puzzle/Import Ayame Maid Sprite")]
    public static void Run()
    {
        AssetDatabase.ImportAsset(ImagePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(ImagePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        // Keep the original canvas coordinates used by the outfit's physics profile.
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ImagePath);
        var character = AssetDatabase.LoadAssetAtPath<DialogueCharacter>("Assets/Data/Characters/Ayame.asset");
        Undo.RecordObject(character, "Add Ayame maid outfit");
        var data = new SerializedObject(character);
        var outfits = data.FindProperty("outfits");
        int index = -1;
        for (int i = 0; i < outfits.arraySize; i++)
            if (outfits.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "maid") { index = i; break; }
        if (index < 0) { index = outfits.arraySize; outfits.arraySize++; }
        var outfit = outfits.GetArrayElementAtIndex(index);
        outfit.FindPropertyRelative("id").stringValue = "maid";
        outfit.FindPropertyRelative("portrait").objectReferenceValue = sprite;
        outfit.FindPropertyRelative("facing").enumValueIndex = 0;
        data.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        AyameOutfitPhysicsUpgrade.Run();
        Debug.Log("AYAME_MAID_SPRITE_IMPORT_PASS: transparent character sprite, dialogue maid outfit and physics prefab linked.");
    }
}
