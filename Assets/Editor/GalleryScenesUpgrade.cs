using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class GalleryScenesUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Add Gallery Scenes Tab")]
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
        var content = ((RectTransform)data.FindProperty("galleryScreen").objectReferenceValue).Find("Content");
        if (content.Find("Scenes") == null)
        {
            var tab = Object.Instantiate(content.Find("Wallpapers").gameObject, content);
            tab.name = "Scenes";
            tab.GetComponentInChildren<Text>(true).text = "Escenas";
        }
        string[] names = { "Puzzles", "Wallpapers", "Scenes" };
        for (int i = 0; i < names.Length; i++)
        {
            var rect = (RectTransform)content.Find(names[i]);
            rect.anchorMin = new Vector2(.05f + i * .305f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(.34f + i * .305f, rect.anchorMax.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        var empty = content.Find("Empty").GetComponent<CanvasText>();
        var text = new SerializedObject(empty);
        var formats = text.FindProperty("formats");
        formats.arraySize = 3;
        formats.GetArrayElementAtIndex(2).stringValue = "Todavía no hay escenas disponibles.";
        text.ApplyModifiedPropertiesWithoutUndo();
    }
}
