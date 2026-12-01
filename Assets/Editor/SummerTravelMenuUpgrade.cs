using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SummerTravelMenuUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Apply Summer Travel Menu")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        Apply(menu);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Apply(PuzzleMenu menu)
    {
        foreach (var navigation in menu.GetComponentsInChildren<RectTransform>(true).Where(rect => rect.name == "Navigation").ToArray())
        {
            navigation.anchorMin = Vector2.zero; navigation.anchorMax = Vector2.right;
            navigation.pivot = new Vector2(.5f, 0);
            navigation.sizeDelta = new Vector2(0, 104); navigation.anchoredPosition = Vector2.zero;
            Remove<SummerPanelEffect>(navigation); Remove<Shadow>(navigation);
            var barImage = navigation.GetComponent<Image>();
            barImage.enabled = true; barImage.color = Color.white; barImage.raycastTarget = false;
            var bar = navigation.GetComponent<SummerNavigationEffect>() ?? navigation.gameObject.AddComponent<SummerNavigationEffect>();
            bar.NavigationBar = true;
            string[] names = { "Home", "Chapters", "Gallery", "Challenges", "Shop" };
            for (int i = 0; i < names.Length; i++)
            {
                var button = navigation.Find(names[i]);
                Place(button, i / 5f + .006f, 0, (i + 1) / 5f - .006f, 1);
                button.localScale = Vector3.one;
                Remove<SummerPanelEffect>(button); Remove<Shadow>(button);
                var image = button.GetComponent<Image>(); image.color = Color.white; image.sprite = null; image.raycastTarget = true;
                var tab = button.GetComponent<SummerNavigationEffect>() ?? button.gameObject.AddComponent<SummerNavigationEffect>();
                tab.Configure((MenuIcon)i); tab.SetSelected(i == Section(navigation.parent.parent.name));
                var icon = (RectTransform)button.Find("Icon");
                icon.anchorMin = icon.anchorMax = new Vector2(.5f, .79f);
                icon.sizeDelta = new Vector2(72, 72); icon.anchoredPosition = Vector2.zero;
                var symbol = icon.GetComponent<MenuIconGraphic>();
                symbol.Illustrated = true;
                symbol.color = Color.white; symbol.raycastTarget = false;
                Place(button.Find("Label"), .04f, .11f, .96f, .39f);
                var text = button.Find("Label").GetComponent<Text>();
                text.fontSize = 23; text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = 23;
                var colors = button.GetComponent<Button>().colors;
                colors.normalColor = colors.selectedColor = Color.white;
                colors.highlightedColor = new Color(1, .99f, .96f);
                colors.pressedColor = new Color(.91f, .92f, .88f);
                colors.disabledColor = new Color(.72f, .72f, .72f, .55f);
                colors.fadeDuration = .12f;
                button.GetComponent<Button>().colors = colors;
            }
        }

        var data = new SerializedObject(menu);
        var main = ((RectTransform)data.FindProperty("mainScreen").objectReferenceValue).Find("Content");
        StoryPostcardUpgrade.Apply(main);
        Place(main.Find("Story Card"), .56f, .39f, .98f, .75f);
        Place(main.Find("Story"), .56f, .39f, .98f, .75f);
        var heading = main.Find("Story Card/Category").GetComponent<Text>();
        heading.text = "UN VERANO PARA RECORDAR"; heading.fontSize = 15;
        Place(main.Find("Wallet"), .79f, .918f, .91f, .978f);
        Place(main.Find("Settings"), .935f, .918f, .985f, .978f);
        // Keep the welcome message on the postcard instead of overlaying the scenery.
        foreach (string name in new[] { "Summer Welcome", "Summer Invitation" })
        {
            var label = main.Find(name);
            Remove<Outline>(label);
            label.gameObject.SetActive(false);
        }
        TravelPostcardsUpgrade.Apply(menu);
        TravelUtilitiesUpgrade.Apply(main);
    }
    private static int Section(string screen)
    {
        if (screen.Contains("Gallery")) return 2;
        if (screen.Contains("Challenge")) return 3;
        if (screen.Contains("Shop")) return 4;
        if (screen.Contains("Chapter") || screen.Contains("Selection")) return 1;
        return 0;
    }
    private static void Remove<T>(Transform node) where T : Component
    {
        foreach (var effect in node.GetComponents<T>()) Object.DestroyImmediate(effect);
    }
    private static void Place(Transform node, float x0, float y0, float x1, float y1)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
