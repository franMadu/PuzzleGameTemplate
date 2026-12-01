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
        Place(card, .56f, .33f, .98f, .65f);
        Surface(card, false);
        Place(card.Find("Category"), .50f, .76f, .83f, .90f);
        var category = card.Find("Category").GetComponent<Text>();
        category.text = "UNA POSTAL DE VERANO"; category.fontSize = 16;
        category.alignment = TextAnchor.MiddleLeft; category.color = new Color32(126, 82, 106, 255);
        Place(card.Find("Location"), .50f, .46f, .94f, .73f);
        var location = card.Find("Location").GetComponent<Text>();
        location.fontSize = 28; location.fontStyle = FontStyle.Bold;
        location.alignment = TextAnchor.MiddleLeft; location.color = new Color32(75, 57, 66, 255);
        Place(card.Find("State"), .50f, .30f, .94f, .43f);
        var state = card.Find("State").GetComponent<Text>();
        state.fontSize = 18; state.color = new Color32(137, 110, 117, 255);
        var photo = card.Find("Photo");
        if (photo == null)
        {
            photo = new GameObject("Photo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).transform;
            photo.SetParent(card, false);
        }
        Place(photo, .045f, .10f, .428f, .915f);
        var image = photo.GetComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Backgrounds/Playa/Playa_desierta_mediodia.png");
        image.color = Color.white; image.raycastTarget = false;
        image.uvRect = new Rect(0, 0, 1, 1);
        if (photo.GetComponent<PostcardPhotoEffect>() == null) photo.gameObject.AddComponent<PostcardPhotoEffect>();
        var action = content.Find("Story");
        Place(action, .56f, .33f, .98f, .65f); action.SetAsLastSibling();
        Surface(action, true);
        Place(action.Find("Label"), .50f, .075f, .93f, .255f);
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
