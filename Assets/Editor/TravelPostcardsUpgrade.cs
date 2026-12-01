using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TravelPostcardsUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Apply Postcards Across Menus")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        Apply(menu);
        EditorSceneManager.SaveScene(scene);
    }
    public static void Apply(PuzzleMenu menu)
    {
        EnsureGallerySlots(menu);
        var data = new SerializedObject(menu);
        Transform Content(string field) => ((RectTransform)data.FindProperty(field).objectReferenceValue).Find("Content");
        var font = Content("mainScreen").Find("Story Card/Location").GetComponent<Text>().font;
        Mark(Content("mainScreen").Find("Story Card"), .84f, .54f, .97f, .74f);
        foreach (string field in new[] { "chaptersScreen", "subchaptersScreen", "galleryScreen", "shopScreen", "challengesScreen", "difficultyScreen", "selectionScreen", "settingsScreen" })
        {
            var content = Content(field);
            var header = content.Find("Header");
            if (header != null) Surface(header, TravelPaperLayout.Paper);
            if (content.Find("Title") != null) content.Find("Title").GetComponent<Text>().color = new Color32(84, 62, 76, 255);
            if (content.Find("Categories") != null) Surface(content.Find("Categories"), TravelPaperLayout.Paper);
            foreach (var button in content.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponentInParent<SummerNavigationEffect>() != null) continue;
                if (button.name.StartsWith("Row ") || button.name.StartsWith("Image ")) continue;
                bool primary = button.name == "Buy" || button.name == "Play" || button.name == "Continue";
                if (primary) button.GetComponent<Image>().color = new Color32(111, 68, 99, 255);
                else if (button.transform.parent == content && button.name != "Options") Surface(button.transform, TravelPaperLayout.Paper);
            }
            if (field == "chaptersScreen" || field == "subchaptersScreen")
            {
                bool chapter = field == "chaptersScreen";
                for (int i = 0; i < 6; i++)
                {
                    var row = content.Find("Row " + i);
                    Surface(row, chapter ? TravelPaperLayout.Landscape : TravelPaperLayout.Paper);
                    var label = row.Find("Label").GetComponent<Text>();
                    Place(label.transform, chapter ? .42f : .22f, .43f, .80f, .90f);
                    label.color = new Color32(84, 62, 76, 255);
                    label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 25;
                    Mark(row, .86f, .57f, .98f, .97f);
                }
            }
            if (field == "galleryScreen")
                for (int i = 0; i < PuzzleGallery.PageSize; i++)
                {
                    var card = content.Find("Image " + i);
                    Surface(card, TravelPaperLayout.Photograph);
                    Place(card.Find("Artwork"), .04f, .22f, .96f, .95f);
                    var caption = Node(card, "Caption", typeof(Text));
                    Place(caption, .05f, .025f, .79f, .19f);
                    var text = caption.GetComponent<Text>();
                    text.font = font; text.fontSize = 19; text.color = new Color32(106, 77, 90, 255);
                    text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
                    text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = 19;
                    Mark(card, .82f, .02f, .97f, .20f);
                }
            if (field == "shopScreen" || field == "challengesScreen")
            {
                for (int i = 0; i < 6; i++)
                {
                    var row = content.Find("Row " + i);
                    Surface(row, TravelPaperLayout.Portrait);
                    Place(row.Find("Title"), .06f, .29f, .75f, .44f);
                    var title = row.Find("Title").GetComponent<Text>();
                    title.color = new Color32(84, 62, 76, 255);
                    title.resizeTextForBestFit = true; title.resizeTextMinSize = 15; title.resizeTextMaxSize = 22;
                    Mark(row, .77f, .285f, .97f, .445f);
                }
                if (field == "shopScreen")
                    for (int i = 0; i < 3; i++) Surface(content.Find("Appearance Row " + i), TravelPaperLayout.Paper);
            }
            if (field == "difficultyScreen" || field == "selectionScreen" || field == "settingsScreen")
            {
                var paper = Node(content, "Travel Paper", typeof(Image));
                Place(paper, .025f, .17f, .975f, .87f);
                Surface(paper, TravelPaperLayout.Paper); paper.SetAsFirstSibling();
                if (field != "settingsScreen")
                {
                    Mark(content, .88f, .76f, .96f, .85f);
                    if (field == "difficultyScreen")
                        for (int i = 0; i < 3; i++)
                        {
                            var tab = content.Find("Difficulty " + i);
                            Mark(tab, .82f, .12f, .96f, .88f);
                            Place(tab.Find("Label"), .06f, .08f, .79f, .92f);
                        }
                }
            }
        }
        var titleContent = Content("titleScreen");
        var titlePaper = Node(titleContent, "Travel Paper", typeof(Image));
        Place(titlePaper, .20f, .18f, .80f, .80f); Surface(titlePaper, TravelPaperLayout.Paper); titlePaper.SetAsFirstSibling();
        titleContent.Find("Title").GetComponent<Text>().color = new Color32(84, 62, 76, 255);
        titleContent.Find("Start").GetComponent<Image>().color = new Color32(111, 68, 99, 255);
        var viewer = ((RectTransform)data.FindProperty("imageScreen").objectReferenceValue).Find("Controls");
        foreach (var button in viewer.GetComponentsInChildren<Button>(true))
        {
            Surface(button.transform, TravelPaperLayout.Paper);
            foreach (var label in button.GetComponentsInChildren<Text>(true)) label.color = new Color32(84, 62, 76, 255);
        }
        AlignLayout(menu);
    }
    public static void AlignLayout(PuzzleMenu menu)
    {
        var data = new SerializedObject(menu);
        Transform Content(string field) => ((RectTransform)data.FindProperty(field).objectReferenceValue).Find("Content");
        foreach (string field in new[] { "chaptersScreen", "subchaptersScreen", "galleryScreen", "shopScreen", "challengesScreen", "difficultyScreen", "selectionScreen", "settingsScreen" })
        {
            var content = Content(field);
            Place(content.Find("Title"), .145f, .895f, .635f, .985f);
            Fit(content.Find("Title").GetComponent<Text>(), 20, 30);
            AlignWallet(content.Find("Wallet"));
            Place(content.Find("Options"), .875f, .915f, .985f, .98f);
        }
        var main = Content("mainScreen");
        Fit(main.Find("Story Card/Category").GetComponent<Text>(), 10, 15);
        Place(main.Find("Story Card/Location"), .50f, .46f, .84f, .73f);
        Fit(main.Find("Story Card/Location").GetComponent<Text>(), 18, 28);
        Fit(main.Find("Story Card/State").GetComponent<Text>(), 12, 18);
        Place(main.Find("Story/Label"), .50f, .09f, .93f, .23f);
        Fit(main.Find("Story/Label").GetComponent<Text>(), 14, 24);
        var settings = Content("settingsScreen");
        // Challenges has no categories: discard the empty backdrop inherited from the shop.
        var unusedCategories = Content("challengesScreen").Find("Categories");
        if (unusedCategories != null && unusedCategories.childCount == 0 && unusedCategories.GetComponent<Button>() == null)
            Object.DestroyImmediate(unusedCategories.gameObject);
        foreach (string name in new[] { "Master Volume", "Music Volume", "Effects Volume", "Dialogue Opacity" })
        {
            var slider = settings.Find(name);
            Place(slider.Find("Track"), .015f, .14f, .985f, .28f);
            ((RectTransform)slider.Find("Handle Area/Handle")).sizeDelta = new Vector2(16, 24);
        }
        for (int i = 0; i < 6; i++)
            Place(Content("chaptersScreen").Find("Row " + i + "/Subtitle"), .42f, .12f, .73f, .43f);
        AlignPhotoCards(menu);
        PageNavigationUpgrade.Apply(menu);
        GalleryScenesUpgrade.Apply(menu);
    }
    public static void AlignPhotoCards(PuzzleMenu menu)
    {
        EnsureGallerySlots(menu);
        var data = new SerializedObject(menu);
        foreach (string field in new[] { "galleryScreen", "challengesScreen" })
        {
            var content = ((RectTransform)data.FindProperty(field).objectReferenceValue).Find("Content");
            bool challenges = field == "challengesScreen";
            var grid = content.GetComponent<PhotoCardGrid>() ?? content.gameObject.AddComponent<PhotoCardGrid>();
            var settings = new SerializedObject(grid);
            settings.FindProperty("challenges").boolValue = challenges;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var photoBounds = TravelPostcardEffect.PhotoBounds(challenges);
            for (int i = 0; i < (challenges ? 6 : PuzzleGallery.PageSize); i++)
                Place(content.Find((challenges ? "Row " : "Image ") + i + "/Artwork"), photoBounds.xMin, photoBounds.yMin, photoBounds.xMax, photoBounds.yMax);
            if (!challenges)
                for (int i = 0; i < PuzzleGallery.PageSize; i++)
                {
                    var card = content.Find("Image " + i);
                    var button = card.GetComponent<Button>();
                    var colors = button.colors; colors.disabledColor = colors.normalColor; button.colors = colors;
                    var hidden = Node(card, "Hidden", typeof(Image));
                    Place(hidden, photoBounds.xMin, photoBounds.yMin, photoBounds.xMax, photoBounds.yMax);
                    hidden.GetComponent<Image>().color = new Color32(36, 43, 47, 255);
                    hidden.GetComponent<Image>().raycastTarget = false;
                    var question = Node(hidden, "Question", typeof(GalleryQuestionGraphic));
                    Place(question, .05f, .05f, .95f, .95f);
                    var oldText = question.GetComponent<Text>();
                    if (oldText != null) Object.DestroyImmediate(oldText);
                    var symbol = question.GetComponent<GalleryQuestionGraphic>() ?? question.gameObject.AddComponent<GalleryQuestionGraphic>();
                    symbol.color = new Color32(244, 230, 202, 255); symbol.raycastTarget = false;
                    hidden.gameObject.SetActive(false);
                }
            if (challenges)
                for (int i = 0; i < 6; i++)
                {
                    var card = content.Find("Row " + i);
                    card.GetComponent<TravelPostcardEffect>().Layout = TravelPaperLayout.Challenge;
                    Place(card.Find("Title"), .06f, .25f, .75f, .34f);
                    Place(card.Find("Price"), .06f, .16f, .53f, .235f);
                    Place(card.Find("Stars"), .56f, .16f, .95f, .235f);
                    Place(card.Find("Buy"), .05f, .025f, .95f, .14f);
                    Place(card.Find("Completion Mark"), .77f, .245f, .97f, .34f);
                    Fit(card.Find("Price").GetComponent<Text>(), 12, 20);
                    Fit(card.Find("Buy/Label").GetComponent<Text>(), 12, 22);
                }
            grid.Refresh();
        }
    }
    public static void EnsureGallerySlots(PuzzleMenu menu)
    {
        var data = new SerializedObject(menu);
        var content = ((RectTransform)data.FindProperty("galleryScreen").objectReferenceValue).Find("Content");
        for (int i = 0; i < PuzzleGallery.PageSize; i++)
        {
            if (content.Find("Image " + i) != null) continue;
            var card = Object.Instantiate(content.Find("Image 0").gameObject, content);
            card.name = "Image " + i;
        }
    }
    public static void AlignWallet(Transform wallet)
    {
        var rect = (RectTransform)wallet;
        rect.anchorMin = new Vector2(.85f, .915f); rect.anchorMax = new Vector2(.85f, .98f);
        rect.offsetMin = new Vector2(-160, 0); rect.offsetMax = Vector2.zero;
        var icon = (RectTransform)wallet.Find("Icon");
        icon.anchorMin = icon.anchorMax = new Vector2(0, .5f);
        icon.pivot = new Vector2(0, .5f); icon.anchoredPosition = new Vector2(14, 0); icon.sizeDelta = new Vector2(26, 26);
        var amount = (RectTransform)wallet.Find("Amount");
        Place(amount, 0, 0, 1, 1); amount.offsetMin = new Vector2(48, 0); amount.offsetMax = new Vector2(-12, 0);
        var text = amount.GetComponent<Text>(); text.alignment = TextAnchor.MiddleCenter; Fit(text, 14, 25);
    }
    private static void Fit(Text label, int min, int max)
    {
        label.resizeTextForBestFit = true; label.resizeTextMinSize = min; label.resizeTextMaxSize = max;
    }
    private static void Surface(Transform node, TravelPaperLayout layout)
    {
        if (node == null) return;
        foreach (var effect in node.GetComponents<SummerPanelEffect>()) Object.DestroyImmediate(effect);
        foreach (var effect in node.GetComponents<Shadow>()) Object.DestroyImmediate(effect);
        var image = node.GetComponent<Image>(); image.enabled = true; image.color = Color.white;
        image.raycastTarget = node.GetComponent<Button>() != null;
        var paper = node.GetComponent<TravelPostcardEffect>() ?? node.gameObject.AddComponent<TravelPostcardEffect>();
        paper.Layout = layout;
    }
    private static void Mark(Transform card, float x0, float y0, float x1, float y1)
    {
        var mark = Node(card, "Completion Mark", typeof(PostcardCompletionGraphic));
        Place(mark, x0, y0, x1, y1);
        mark.GetComponent<PostcardCompletionGraphic>().raycastTarget = false;
        mark.SetAsLastSibling(); mark.gameObject.SetActive(false);
    }
    private static Transform Node(Transform parent, string name, System.Type component)
    {
        var node = parent.Find(name);
        if (node != null) return node;
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), component);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.transform;
    }
    private static void Place(Transform node, float x0, float y0, float x1, float y1)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
