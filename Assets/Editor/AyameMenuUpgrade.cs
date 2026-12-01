using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using OneHandPuzzle.Prototypes.NewPuzzle;
using Object = UnityEngine.Object;

// Explicit editor authoring: the resulting menu, shop cards and profiles are serialized assets.
public static class AyameMenuUpgrade
{
    [Serializable] private class MotionSettings
    {
        public Vector2 faceCenter;
        public Vector2 faceRadius;
        public PrototypeCharacterJiggle.Region[] regions;
    }

    [MenuItem("Tools/One Hand Puzzle/Author Ayame Menu and Shop")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var prototype = EditorSceneManager.OpenPreviewScene("Assets/Prototypes/NewPuzzle/NewPuzzlePrototype.unity");
        try
        {
            var roots = prototype.GetRootGameObjects();
            var sourceJiggle = roots.SelectMany(root => root.GetComponentsInChildren<PrototypeCharacterJiggle>(true)).Single();
            var sourceSpeech = roots.SelectMany(root => root.GetComponentsInChildren<PrototypeCharacterSpeech>(true)).Single();
            var sourceBubble = roots.SelectMany(root => root.GetComponentsInChildren<PrototypeSpeechBubbleGraphic>(true)).Single();
            var motion = JsonUtility.FromJson<MotionSettings>(JsonUtility.ToJson(sourceJiggle));
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Data/PuzzleCatalog.asset");
            AuthorCatalog(catalog, motion);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
            var menuData = new SerializedObject(menu);
            var main = ((RectTransform)menuData.FindProperty("mainScreen").objectReferenceValue).Find("Content");
            var existing = main.Find("Ayame Companion");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var holder = Node(main, "Ayame Companion");
            Place(holder, 0.02f, 0.115f, 0.53f, 0.875f);
            // Let the portrait extend to the screen edge underneath the menu controls.
            holder.SetAsFirstSibling();

            var portrait = Object.Instantiate(sourceJiggle.gameObject, holder);
            portrait.name = "Ayame";
            Place(portrait.transform, 0, -0.2874f, 1, 0.96f);
            ((RectTransform)portrait.transform).anchoredPosition = new Vector2(-20, 75);
            portrait.transform.localScale = new Vector3(1.1f, 1.1f, 1);
            var jiggle = portrait.GetComponent<PrototypeCharacterJiggle>();
            var mouth = portrait.GetComponentInChildren<PrototypeTalkingMouthGraphic>(true);
            var bubble = Object.Instantiate(sourceBubble.gameObject, holder);
            bubble.name = "Speech Bubble";
            var bubbleRect = (RectTransform)bubble.transform;
            bubbleRect.anchorMin = bubbleRect.anchorMax = new Vector2(0.57f, 0.875f);
            bubbleRect.anchoredPosition = new Vector2(0, 60);
            bubbleRect.sizeDelta = new Vector2(360, 74);
            bubbleRect.localScale = Vector3.zero;
            bubble.SetActive(false);
            var text = bubble.GetComponentInChildren<Text>(true);
            text.fontSize = 22;

            var audio = holder.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            var speech = holder.gameObject.AddComponent<PrototypeCharacterSpeech>();
            EditorUtility.CopySerialized(sourceSpeech, speech);
            var speechData = new SerializedObject(speech);
            Ref(speechData, "bubble", bubbleRect); Ref(speechData, "bubbleText", text);
            Ref(speechData, "voiceSource", audio); Ref(speechData, "talkingMouth", mouth);
            string[] phrases = { "¡Hola! ¿Jugamos un rato?", "Me alegra verte.", "Estoy aquí para acompañarte.",
                "¡Vamos a por otro puzle!", "Tómate tu tiempo, yo te espero." };
            var phraseData = speechData.FindProperty("phrases"); phraseData.arraySize = phrases.Length;
            for (int i = 0; i < phrases.Length; i++) phraseData.GetArrayElementAtIndex(i).stringValue = phrases[i];
            speechData.ApplyModifiedPropertiesWithoutUndo();
            var companion = holder.gameObject.AddComponent<MenuAyame>();
            var companionData = new SerializedObject(companion);
            Ref(companionData, "catalog", catalog); Ref(companionData, "portrait", portrait.GetComponent<Image>());
            Ref(companionData, "jiggle", jiggle); Ref(companionData, "speech", speech);
            Ref(companionData, "mouth", mouth); Ref(companionData, "voice", audio);
            companionData.ApplyModifiedPropertiesWithoutUndo();
            var button = portrait.GetComponent<Button>();
            while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, companion.Interact);
            button.interactable = true;

            var shop = ((RectTransform)menuData.FindProperty("shopScreen").objectReferenceValue).Find("Content");
            var tab = shop.Find("Ayame");
            if (tab == null)
            {
                tab = Object.Instantiate(shop.Find("Puzzles").gameObject, shop).transform;
                tab.name = "Ayame";
            }
            tab.GetComponentInChildren<Text>(true).text = "Ayame";
            Place(shop.Find("Wallpapers"), .025f, .66f, .20f, .83f);
            Place(shop.Find("Puzzles"), .025f, .47f, .20f, .64f);
            Place(tab, .025f, .28f, .20f, .45f);
            for (int i = 0; i < 3; i++)
            {
                var card = shop.Find("Appearance Row " + i);
                if (card == null)
                {
                    card = Object.Instantiate(shop.Find("Row 0").gameObject, shop).transform;
                    card.name = "Appearance Row " + i;
                }
                Place(card, .235f + i * .245f, .20f, .465f + i * .245f, .85f);
                Place(card.Find("Artwork"), .035f, .31f, .965f, .965f);
                Place(card.Find("Title"), .06f, .215f, .94f, .30f);
                Place(card.Find("Price"), .06f, .135f, .94f, .21f);
                Place(card.Find("Buy"), .05f, .025f, .95f, .125f);
                card.gameObject.SetActive(false);
            }
            EditorSceneManager.SaveScene(scene);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("AYAME_MENU_UPGRADE_PASS: production interaction, three appearance profiles, menu companion and shop category authored.");
        }
        finally { EditorSceneManager.ClosePreviewScene(prototype); }
    }

    private static void AuthorCatalog(PuzzleCatalog catalog, MotionSettings motion)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data/AyameAppearances")) AssetDatabase.CreateFolder("Assets/Data", "AyameAppearances");
        string[] ids = { "ayame.base", "ayame.swimsuit", "ayame.swimsuit-torn" };
        string[] titles = { "Ayame · Base", "Ayame · Bañador", "Ayame · Bañador roto" };
        string[] imageNames = { "Ayame_principal_mediodia_v2", "Ayame_banador_azul_grisaceo_mediodia", "Ayame_banador_roto_mediodia" };
        var mouth = FindTexture("Ayame_simpatica_mediodia_v2");
        var data = new SerializedObject(catalog);
        var appearances = data.FindProperty("ayameAppearances");
        int[] prices = { 0, 3, 5 };
        for (int i = 0; i < catalog.AyameAppearanceCount; i++)
        {
            var previous = catalog.AyameAppearanceAt(i);
            int index = Array.IndexOf(ids, previous?.id);
            if (index > 0) prices[index] = previous.starCost;
        }
        appearances.arraySize = Mathf.Max(3, appearances.arraySize);
        for (int i = 0; i < 3; i++)
        {
            string profilePath = "Assets/Data/AyameAppearances/" + ids[i] + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<CharacterInteractionProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CharacterInteractionProfile>();
                profile.regions = motion.regions.Select(region => JsonUtility.FromJson<PrototypeCharacterJiggle.Region>(JsonUtility.ToJson(region))).ToArray();
                profile.faceCenter = motion.faceCenter; profile.faceRadius = motion.faceRadius;
                profile.openMouthTexture = mouth;
                if (i > 0)
                {
                    profile.faceCenter = new Vector2(.555f, .735f);
                    profile.targetRegion = new Rect(387f / 781, 819f / 1254, 100f / 781, 100f / 1254);
                    profile.regions[3].center = new Vector2(.63f, .48f);
                    profile.regions[4].center = new Vector2(.60f, .255f);
                    profile.regions[4].radius = new Vector2(.36f, .21f);
                    profile.regions[5].center = new Vector2(.26f, .59f);
                    profile.regions[6].center = new Vector2(.73f, .59f);
                }
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            var item = appearances.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("id").stringValue = ids[i];
            item.FindPropertyRelative("title").stringValue = titles[i];
            item.FindPropertyRelative("starCost").intValue = prices[i];
            string imagePath = FindTexturePath(imageNames[i]);
            item.FindPropertyRelative("portrait").objectReferenceValue = AssetDatabase.LoadAllAssetsAtPath(imagePath).OfType<Sprite>().First();
            item.FindPropertyRelative("interaction").objectReferenceValue = profile;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static string FindTexturePath(string name) => AssetDatabase.FindAssets(name + " t:Texture2D")
        .Select(AssetDatabase.GUIDToAssetPath).First(path => System.IO.Path.GetFileNameWithoutExtension(path) == name);
    private static Texture2D FindTexture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(FindTexturePath(name));
    private static void Ref(SerializedObject data, string field, Object value) => data.FindProperty(field).objectReferenceValue = value;
    private static RectTransform Node(Transform parent, string name)
    {
        var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
        return (RectTransform)node.transform;
    }
    private static void Place(Transform node, float x0, float y0, float x1, float y1)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}
