using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PageNavigationUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Align Page Navigation")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        Apply(menu);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Apply(PuzzleMenu menu)
    {
        var data = new SerializedObject(menu);
        foreach (string field in new[] { "galleryScreen", "challengesScreen", "shopScreen", "chaptersScreen", "subchaptersScreen" })
        {
            var content = ((RectTransform)data.FindProperty(field).objectReferenceValue).Find("Content");
            var pages = (RectTransform)content.Find("Pages");
            Place(pages, new Vector2(.35f, .115f), new Vector2(.65f, .17f));
            Place((RectTransform)pages.Find("Number"), new Vector2(.25f, 0), new Vector2(.75f, 1));
            var number = pages.Find("Number").GetComponent<Text>();
            number.resizeTextForBestFit = true; number.resizeTextMinSize = 14; number.resizeTextMaxSize = 23;
            foreach (string name in new[] { "Previous", "Next" })
            {
                bool right = name == "Next";
                var button = (RectTransform)pages.Find(name);
                Place(button, new Vector2(right ? .8f : 0, 0), new Vector2(right ? 1 : .2f, 1));
                var label = (RectTransform)button.Find("Label");
                var text = label.GetComponent<Text>();
                if (text != null) Object.DestroyImmediate(text);
                var arrow = label.GetComponent<PageArrowGraphic>() ?? label.gameObject.AddComponent<PageArrowGraphic>();
                arrow.Right = right; arrow.color = PuzzleUI.Ink; arrow.raycastTarget = false;
                label.anchorMin = label.anchorMax = label.pivot = new Vector2(.5f, .5f);
                label.anchoredPosition = Vector2.zero; label.sizeDelta = new Vector2(24, 24);
            }
        }
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
