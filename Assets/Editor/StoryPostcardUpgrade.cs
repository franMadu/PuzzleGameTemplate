using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class StoryPostcardUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Apply Story Postcard")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        var data = new SerializedObject(menu);
        var content = ((RectTransform)data.FindProperty("mainScreen").objectReferenceValue).Find("Content");
        Apply(content);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Apply(Transform content)
    {
        var card = content.Find("Story Card");
        Place(card, .51f, .36f, .98f, .76f);
        Surface(card, false);
        Place(card.Find("Category"), .51f, .79f, .95f, .93f);
        var category = card.Find("Category").GetComponent<Text>();
        category.text = "Diario de viaje"; category.fontSize = 20;
        category.resizeTextMinSize = 13; category.resizeTextMaxSize = 20;
        category.alignment = TextAnchor.MiddleLeft; category.color = new Color32(126, 82, 106, 255);
        Place(card.Find("Location"), .51f, .54f, .95f, .73f);
        var location = card.Find("Location").GetComponent<Text>();
        location.fontSize = 28; location.fontStyle = FontStyle.Bold;
        location.alignment = TextAnchor.MiddleLeft; location.color = new Color32(75, 57, 66, 255);
        Place(card.Find("State"), .51f, .29f, .95f, .53f);
        var state = card.Find("State").GetComponent<Text>();
        state.fontSize = 22; state.color = new Color32(102, 77, 89, 255);
        state.resizeTextMinSize = 13; state.resizeTextMaxSize = 22;
        state.fontStyle = FontStyle.Italic;
        state.text = "Tu aventura empieza aquí.";
        var oldState = state.GetComponent<CanvasText>();
        if (oldState != null) Object.DestroyImmediate(oldState);
        var photo = card.Find("Photo");
        if (photo == null)
        {
            photo = new GameObject("Photo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).transform;
            photo.SetParent(card, false);
        }
        Place(photo, .063f, .132f, .413f, .883f);
        var image = photo.GetComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Backgrounds/Playa/Playa_desierta_mediodia.png");
        image.color = Color.white; image.raycastTarget = false;
        image.uvRect = new Rect(0, 0, 1, 1);
        if (photo.GetComponent<PostcardPhotoEffect>() == null) photo.gameObject.AddComponent<PostcardPhotoEffect>();
        var action = content.Find("Story");
        Place(action, .51f, .36f, .98f, .76f); action.SetAsLastSibling();
        var journal = card.GetComponent<StoryJournal>() ?? card.gameObject.AddComponent<StoryJournal>();
        var data = new SerializedObject(journal);
        data.FindProperty("action").objectReferenceValue = (RectTransform)action;
        data.ApplyModifiedPropertiesWithoutUndo();
        Surface(action, true);
        Place(action.Find("Label"), .53f, .10f, .93f, .234f);
        var label = action.Find("Label").GetComponent<Text>();
        label.text = "Continuar aventura  ›"; label.fontSize = 24;
        label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 24;
        content.Find("Summer Welcome Panel").gameObject.SetActive(false);
        content.Find("Summer Welcome").gameObject.SetActive(false);
        content.Find("Summer Invitation").gameObject.SetActive(false);
    }

    private static void Surface(Transform node, bool action)
    {
        foreach (var effect in node.GetComponents<SummerPanelEffect>()) Object.DestroyImmediate(effect);
        foreach (var effect in node.GetComponents<Shadow>()) Object.DestroyImmediate(effect);
        var paper = node.GetComponent<StoryPostcardEffect>() ?? node.gameObject.AddComponent<StoryPostcardEffect>();
        paper.ActionSurface = action;
        var image = node.GetComponent<Image>(); image.color = Color.white; image.raycastTarget = action;
    }

    private static void Place(Transform node, float x0, float y0, float x1, float y1)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
