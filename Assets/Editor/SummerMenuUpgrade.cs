using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit scene authoring: the game only updates existing controls at runtime.
public static class SummerMenuUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Apply Summer Menu Theme")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        var data = new SerializedObject(menu);
        foreach (string field in new[] { "titleScreen", "mainScreen", "galleryScreen", "imageScreen", "selectionScreen",
                     "settingsScreen", "chaptersScreen", "subchaptersScreen", "difficultyScreen", "shopScreen", "challengesScreen" })
            ApplyScreen((RectTransform)data.FindProperty(field).objectReferenceValue, field);
        var content = ((RectTransform)data.FindProperty("mainScreen").objectReferenceValue).Find("Content");
        var font = content.Find("Game Title").GetComponent<Text>().font;
        Label(content, "Summer Welcome", "Un verano para recordar", font, 36, .56f, .73f, .98f, .80f, true);
        Label(content, "Summer Invitation", "Historias, puzles y momentos para disfrutar.", font, 20, .56f, .675f, .98f, .73f, false);
        var welcome = content.Find("Summer Welcome Panel");
        if (welcome == null)
        {
            welcome = new GameObject("Summer Welcome Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SummerPanelEffect)).transform;
            welcome.SetParent(content, false);
        }
        Place(welcome, .56f, .66f, .98f, .81f);
        welcome.GetComponent<Image>().color = PuzzleUI.Panel;
        welcome.GetComponent<Image>().raycastTarget = false;
        welcome.SetSiblingIndex(content.Find("Summer Welcome").GetSiblingIndex());
        Place(content.Find("Summer Welcome"), .58f, .73f, .96f, .80f);
        Place(content.Find("Summer Invitation"), .58f, .675f, .96f, .73f);
        content.Find("Game Title").GetComponent<Text>().color = PuzzleUI.Ink;
        content.Find("Game Title").gameObject.SetActive(false);
        content.Find("Header").GetComponent<Image>().enabled = false;
        content.Find("Navigation").GetComponent<Image>().enabled = false;
        var category = content.Find("Story Card/Category").GetComponent<Text>();
        category.color = PuzzleUI.Coral; category.fontStyle = FontStyle.Bold;
        var shop = ((RectTransform)data.FindProperty("shopScreen").objectReferenceValue).Find("Content");
        Color[] outfits = { new Color32(255, 246, 221, 255), new Color32(227, 247, 249, 255), new Color32(255, 233, 226, 255) };
        for (int i = 0; i < 3; i++) shop.Find("Appearance Row " + i).GetComponent<Image>().color = outfits[i];
        var title = ((RectTransform)data.FindProperty("titleScreen").objectReferenceValue).Find("Content");
        Label(title, "Summer Tagline", "Vacaciones, encuentros y un nuevo comienzo.", font, 24, .10f, .39f, .90f, .46f, false);
        title.Find("Summer Tagline").GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
        StoryPostcardUpgrade.Apply(content);
        SummerTravelMenuUpgrade.Apply(menu);
        EditorSceneManager.SaveScene(scene);
        foreach (string name in new[] { "PuzzleEasy", "PuzzleNormal", "PuzzleHard", "Story" })
        {
            string path = "Assets/Scenes/" + name + ".unity";
            if (!System.IO.File.Exists(path)) continue;
            var additional = EditorSceneManager.OpenScene(path);
            foreach (var controller in additional.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleSceneController>(true)))
                ApplyScreen((RectTransform)new SerializedObject(controller).FindProperty("victoryScreen").objectReferenceValue, "victoryScreen");
            foreach (var controller in additional.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StorySceneController>(true)))
            {
                var storyData = new SerializedObject(controller);
                ApplyScreen((RectTransform)storyData.FindProperty("endingScreen").objectReferenceValue, "endingScreen");
                ApplyScreen((RectTransform)storyData.FindProperty("errorScreen").objectReferenceValue, "errorScreen");
            }
            EditorSceneManager.SaveScene(additional);
        }
        Debug.Log("SUMMER_MENU_UPGRADE_PASS: eleven menu screens, clean backgrounds, inset header controls and shared runtime palette.");
    }

    private static void ApplyScreen(RectTransform screen, string field)
    {
        var content = screen.Find("Content");
        var surface = screen.GetComponent<Image>();
        if (surface != null) surface.color = field == "mainScreen" ? PuzzleUI.Background : Color.clear;
        var background = screen.Find("Summer Backdrop");
        if (field == "mainScreen")
        {
            if (background != null) Object.DestroyImmediate(background.gameObject);
        }
        else
        {
            if (background == null)
            {
                background = new GameObject("Summer Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(SummerBackdropGraphic)).transform;
                background.SetParent(screen, false);
            }
            Place(background, 0, 0, 1, 1); background.SetAsFirstSibling();
            background.GetComponent<SummerBackdropGraphic>().raycastTarget = false;
        }

        foreach (var image in screen.GetComponentsInChildren<Image>(true))
        {
            if (image == surface || image.GetComponentInParent<MenuAyame>() != null) continue;
            string name = image.name;
            bool button = image.GetComponent<Button>() != null;
            bool panel = button || name == "Content" || name == "Header" || name == "Navigation" || name == "Wallet" || name == "Story Card"
                || name == "Categories" || name.StartsWith("Row ") || name.StartsWith("Appearance Row ");
            if (panel)
            {
                image.sprite = null; image.type = Image.Type.Simple;
                image.color = name == "Wallet" ? new Color32(255, 230, 163, 255) : PuzzleUI.Panel;
                var round = image.GetComponent<SummerPanelEffect>() ?? image.gameObject.AddComponent<SummerPanelEffect>();
                round.Radius = name == "Header" || name == "Navigation" ? 25 : 20;
                var shadow = image.GetComponent<Shadow>() ?? image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(.07f, .29f, .34f, .12f);
                shadow.effectDistance = new Vector2(0, -4);
                shadow.useGraphicAlpha = true;
            }
            else if (image.color.a > 0)
            {
                image.color = name == "Fill" ? PuzzleUI.Accent : name == "Handle" ? PuzzleUI.Coral
                    : name == "Checkmark" ? PuzzleUI.Ink : new Color32(218, 238, 237, 255);
                if (name == "Track" || name == "Fill" || name == "Handle")
                {
                    image.sprite = null;
                    var round = image.GetComponent<SummerPanelEffect>() ?? image.gameObject.AddComponent<SummerPanelEffect>();
                    round.Radius = 16;
                    if (name == "Handle")
                    {
                        var rect = image.rectTransform;
                        rect.anchorMin = new Vector2(rect.anchorMin.x, .5f);
                        rect.anchorMax = new Vector2(rect.anchorMax.x, .5f);
                        rect.sizeDelta = new Vector2(28, 28);
                    }
                }
            }
        }
        foreach (var text in screen.GetComponentsInChildren<Text>(true))
        {
            if (text.GetComponentInParent<MenuAyame>() != null) continue;
            text.color = text.name == "Price" || text.name == "State" || text.name == "Pages" ? PuzzleUI.Muted : PuzzleUI.Ink;
            if (text.name == "Title" || text.name == "Game Title" || text.name == "Amount") text.fontStyle = FontStyle.Bold;
            var outline = text.GetComponent<Outline>(); if (outline != null) Object.DestroyImmediate(outline);
            var shadow = text.GetComponent<Shadow>(); if (shadow != null) Object.DestroyImmediate(shadow);
        }
        foreach (var icon in screen.GetComponentsInChildren<MenuIconGraphic>(true)) icon.color = PuzzleUI.Muted;
        foreach (var icon in screen.GetComponentsInChildren<SettingsGearGraphic>(true)) icon.color = PuzzleUI.Ink;
        foreach (var stars in screen.GetComponentsInChildren<PuzzleStarsGraphic>(true))
            stars.color = stars.transform.parent.name == "Wallet" ? new Color32(181, 111, 7, 255) : PuzzleUI.Sun;
        foreach (var button in screen.GetComponentsInChildren<Button>(true))
        {
            if (button.GetComponentInParent<MenuAyame>() != null) continue;
            bool primary = button.name == "Story" || button.name == "Start" || button.name == "Buy" || button.name == "Play Again"
                || button.name == "Play" || button.name == "Continue" || button.name == "Next" && button.transform.parent.name != "Pages";
            var image = button.GetComponent<Image>();
            if (image != null && primary) image.color = PuzzleUI.Coral;
            foreach (var text in button.GetComponentsInChildren<Text>(true))
            {
                text.color = primary ? Color.white : PuzzleUI.Ink;
                text.fontStyle = FontStyle.Bold;
            }
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1, .96f, .86f);
            colors.pressedColor = new Color(.84f, .92f, .92f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(.66f, .71f, .72f, .60f);
            colors.fadeDuration = .12f; colors.colorMultiplier = 1;
            button.colors = colors;
        }
        if (content != null && content.Find("Header") != null)
        {
            if (content.Find("Back") != null) Place(content.Find("Back"), .015f, .915f, .125f, .98f);
            if (field == "victoryScreen" && content.Find("Back") != null)
                Place(content.Find("Back"), .015f, .915f, .17f, .98f);
            string options = field == "mainScreen" ? "Settings" : "Options";
            if (content.Find(options) != null) Place(content.Find(options), .875f, .915f, .985f, .98f);
        }
        if (content != null && field != "mainScreen" && content.Find("Wallet") != null)
            TravelPostcardsUpgrade.AlignWallet(content.Find("Wallet"));
        // Show the player's wallpaper with its original colors and opacity.
        var artwork = screen.Find("Menu Background/Artwork");
        if (artwork != null)
        {
            foreach (var image in artwork.parent.GetComponentsInChildren<Image>(true)) image.color = Color.clear;
            artwork.GetComponent<RawImage>().color = Color.white;
        }
    }

    private static void Label(Transform parent, string name, string value, Font font, int size,
        float x0, float y0, float x1, float y1, bool bold)
    {
        var node = parent.Find(name);
        if (node == null)
        {
            node = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).transform;
            node.SetParent(parent, false);
        }
        Place(node, x0, y0, x1, y1);
        var text = node.GetComponent<Text>(); text.text = value; text.font = font; text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; text.color = bold ? PuzzleUI.Ink : PuzzleUI.Muted;
        text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
    }

    private static void Place(Transform node, float x0, float y0, float x1, float y1)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one;
    }
}
