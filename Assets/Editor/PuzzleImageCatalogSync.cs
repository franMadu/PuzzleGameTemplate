using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Group by folder so a misnamed bonus cannot attach itself to a different puzzle.
public static class PuzzleImageCatalogSync
{
    private sealed class ImageSet
    {
        public string title;
        public Texture2D[] images;
    }

    [MenuItem("Tools/One Hand Puzzle/Sync Chapter 1 and 2 Puzzle Images")]
    public static void Run()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Data/PuzzleCatalog.asset");
        var roots = new[] { "Assets/Art/Puzle/Chapter 1", "Assets/Art/Puzle/Chapter 2" };
        var variants = new[] { "Easy", "Normal", "Hard", "Bonus" };
        var sets = AssetDatabase.FindAssets("t:Texture2D", roots).Select(AssetDatabase.GUIDToAssetPath)
            .GroupBy(Path.GetDirectoryName).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var paths = variants.Select(variant => group.Single(path => Path.GetFileNameWithoutExtension(path)
                    .EndsWith("_" + variant, StringComparison.OrdinalIgnoreCase))).ToArray();
                string easy = Path.GetFileNameWithoutExtension(paths[0]);
                return new ImageSet { title = easy.Substring(0, easy.Length - "_Easy".Length),
                    images = paths.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToArray() };
            }).ToArray();
        if (sets.Length == 0 || sets.Any(set => set.images.Any(image => image == null))
            || sets.Select(set => set.title).Distinct().Count() != sets.Length)
            throw new InvalidOperationException("Puzzle folders need distinct titles and complete Easy/Normal/Hard/Bonus image sets.");

        Undo.RecordObject(catalog, "Synchronize chapter puzzle images");
        var data = new SerializedObject(catalog);
        var chapters = data.FindProperty("chapters");
        foreach (var set in sets)
        {
            int index = -1;
            for (int i = 0; i < catalog.Count; i++)
                if (catalog[i].image == set.images[0] || catalog[i].title == set.title) { index = i; break; }
            bool added = index < 0;
            if (added) { index = chapters.arraySize; chapters.arraySize++; }
            var item = chapters.GetArrayElementAtIndex(index);
            if (added)
            {
                item.FindPropertyRelative("id").stringValue = "chapter-" + set.title;
                item.FindPropertyRelative("title").stringValue = set.title;
                item.FindPropertyRelative("starCost").intValue = 0;
                item.FindPropertyRelative("story").stringValue = "";
                item.FindPropertyRelative("difficulty").enumValueIndex = 0;
                foreach (string field in new[] { "music", "introduction", "conclusion" }) item.FindPropertyRelative(field).objectReferenceValue = null;
            }
            string[] fields = { "image", "normalImage", "hardImage", "bonusImage" };
            for (int variant = 0; variant < fields.Length; variant++)
                item.FindPropertyRelative(fields[variant]).objectReferenceValue = set.images[variant];
            Debug.Log("PUZZLE_IMAGES " + set.title + ": four variants, catalog index " + index);
        }
        data.ApplyModifiedProperties();
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Debug.Log("PUZZLE_IMAGE_CATALOG_SYNC_PASS: " + sets.Length + " image sets; existing puzzle indices and progress preserved.");
    }
}
