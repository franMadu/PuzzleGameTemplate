using System;
using System.Linq;
using OneHandPuzzle.Prototypes.NewPuzzle;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AyameOutfitPhysicsUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Prepare Dress and Towel Physics")]
    public static void Run()
    {
        EnsureFolder("Assets/Prefabs"); EnsureFolder("Assets/Prefabs/Ayame");
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu.unity");
        try
        {
            var source = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MenuAyame>(true)).Single()
                .GetComponentsInChildren<PrototypeCharacterJiggle>(true).Single();
            Author(source, "ayame.maid", "Ayame Maid", "Assets/Art/Ayame/MaidOutfit/Ayame_maid_mediodia.png", false);
            Author(source, "ayame.towel", "Ayame Towel", "Assets/Art/Ayame/BathOutfit/Ayame_toalla_mediodia.png", true);
            AssetDatabase.SaveAssets();
            Debug.Log("AYAME_OUTFIT_PHYSICS_AUTHORED: dress and towel profiles and reusable clickable portrait prefabs.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Author(PrototypeCharacterJiggle source, string id, string name, string imagePath, bool towel)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(imagePath).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(imagePath);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
        }
        string path = "Assets/Data/AyameAppearances/" + id + ".asset";
        var profile = AssetDatabase.LoadAssetAtPath<CharacterInteractionProfile>(path);
        // Preserve hand-tuning when the authoring command is run again.
        if (profile == null)
        {
            profile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CharacterInteractionProfile>("Assets/Data/AyameAppearances/ayame.base.asset"));
            profile.name = id;
            if (towel) ConfigureTowelFromBase(profile);
            else ConfigureMaidFromBase(profile);
            profile.regions[4].name = towel ? "Towel - lower hem" : "Dress - skirt hem";
            profile.regions[9].name = towel ? "Towel - left fold" : "Dress - left skirt";
            profile.regions[10].name = towel ? "Towel - right fold" : "Dress - right skirt";
            AssetDatabase.CreateAsset(profile, path);
        }
        var portrait = Object.Instantiate(source.gameObject);
        try
        {
            portrait.name = name;
            var rect = (RectTransform)portrait.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = Vector2.zero; rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(800, 800);
            var image = portrait.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true;
            var jiggle = portrait.GetComponent<PrototypeCharacterJiggle>();
            var mouth = portrait.GetComponentInChildren<PrototypeTalkingMouthGraphic>(true);
            profile.Apply(jiggle, mouth);
            var binding = portrait.AddComponent<CharacterInteractionPortrait>();
            var data = new SerializedObject(binding);
            data.FindProperty("profile").objectReferenceValue = profile;
            data.FindProperty("jiggle").objectReferenceValue = jiggle;
            data.FindProperty("mouth").objectReferenceValue = mouth;
            data.ApplyModifiedPropertiesWithoutUndo();
            var button = portrait.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(button.onClick, binding.Interact);
            portrait.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(portrait, "Assets/Prefabs/Ayame/" + name.Replace(' ', '-') + ".prefab");
        }
        finally { Object.DestroyImmediate(portrait); }
    }
    public static void ConfigureMaidFromBase(CharacterInteractionProfile profile)
        => ConfigureFromBase(profile, "ayame.maid", "Dress - skirt hem");

    public static void ConfigureTowelFromBase(CharacterInteractionProfile profile)
        => ConfigureFromBase(profile, "ayame.towel", "Towel - lower hem");

    private static void ConfigureFromBase(CharacterInteractionProfile profile, string id, string hem)
    {
        var baseline = AssetDatabase.LoadAssetAtPath<CharacterInteractionProfile>("Assets/Data/AyameAppearances/ayame.base.asset");
        EditorUtility.CopySerialized(baseline, profile);
        profile.name = id;
        var sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Ayame/PrincipalExpressions/Ayame_principal_mediodia_v2.png").OfType<Sprite>().Single();
        // The base sprite uses a cropped rect; the clothing edit retains its full transparent canvas.
        var scale = V(sprite.rect.width / sprite.texture.width, sprite.rect.height / sprite.texture.height);
        var origin = V(sprite.rect.x / sprite.texture.width, sprite.rect.y / sprite.texture.height);
        profile.faceCenter = origin + Vector2.Scale(profile.faceCenter, scale);
        profile.faceRadius = Vector2.Scale(profile.faceRadius, scale);
        foreach (var region in profile.regions)
        {
            region.center = origin + Vector2.Scale(region.center, scale);
            region.radius = Vector2.Scale(region.radius, scale);
            var direction = Vector2.Scale(region.direction, scale);
            region.maxDisplacement *= direction.magnitude / region.direction.magnitude;
            region.direction = direction;
        }
        var target = profile.targetRegion;
        profile.targetRegion = new Rect(origin + Vector2.Scale(target.position, scale), Vector2.Scale(target.size, scale));
        profile.regions[4].name = hem;
        EditorUtility.SetDirty(profile);
    }
    private static Vector2 V(float x, float y) => new Vector2(x,y);
    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'), System.IO.Path.GetFileName(path));
    }
}
