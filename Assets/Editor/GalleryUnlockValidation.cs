using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GalleryUnlockValidation
{
    [MenuItem("Tools/One Hand Puzzle/Validate Gallery Locked Photos")]
    public static void Run()
    {
        var source = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Data/PuzzleCatalog.asset");
        var texture = source[0].ImageForDifficulty(0);
        var catalog = ScriptableObject.CreateInstance<PuzzleCatalog>();
        var story = ScriptableObject.CreateInstance<StorySequence>();
        string game = "GalleryUnlockValidation." + Guid.NewGuid().ToString("N");
        Set(catalog, "progressId", game);
        Set(catalog, "menuBackground", texture);
        Set(catalog, "wallpapers", new[] { new GalleryWallpaper { id = "initial", image = texture } });
        var puzzles = Enumerable.Range(0, 4).Select(i => new PuzzleChapter {
            id = "puzzle-" + i, title = "Puzzle " + i, image = texture, normalImage = texture, hardImage = texture
        }).ToArray();
        puzzles[1].normalImage = null;
        puzzles[0].bonusImage = texture;
        Set(catalog, "chapters", puzzles);
        Set(story, "steps", Enumerable.Range(0, 4).Select(i => new StoryStep {
            id = "step-" + i, kind = StoryStepKind.Puzzle, puzzleIndex = i
        }).ToArray());
        Set(catalog, "story", story);
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu.unity");
        var audioField = typeof(GameAudio).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        var previousAudio = audioField.GetValue(null);
        var testAudio = new GameObject("Gallery Validation Audio", typeof(GameAudio));
        audioField.SetValue(null, testAudio.GetComponent<GameAudio>());
        try
        {
            var gallery = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PuzzleGallery>(true)).Single();
            int objectCount = gallery.GetComponentsInChildren<Transform>(true).Length;
            int opened = -1;
            void Build(int page = 0, GalleryCategory category = GalleryCategory.Puzzles)
                => gallery.Build(catalog, page, _ => { }, index => opened = index, () => { }, category);
            void Card(int slot, bool unlocked)
            {
                var card = gallery.transform.Find("Image " + slot);
                Require(card.gameObject.activeSelf, "Configured photos have a card even when locked");
                Require(card.GetComponent<Button>().interactable == unlocked, "Only unlocked photos are clickable");
                Require(card.Find("Hidden").gameObject.activeSelf == !unlocked, "Locked cards show their placeholder");
                Require(card.Find("Hidden/Question").GetComponent<GalleryQuestionGraphic>() != null, "Placeholder has its font-independent question mark");
                var image = MenuControls.Get<RawImage>(card, "Artwork");
                Require(image.texture == (unlocked ? texture : null) && image.gameObject.activeSelf == unlocked,
                    "Locked photos are cleared from the renderer, including reused cards");
                if (!unlocked) Require(!card.Find("Completion Mark").gameObject.activeSelf, "Locked photos have no completion mark");
            }
            Build();
            for (int slot = 0; slot < PuzzleGallery.PageSize; slot++) Card(slot, false);
            Require(!gallery.transform.Find("Empty").gameObject.activeSelf, "A fresh save shows the album, not an empty gallery");
            gallery.transform.Find("Image 0").GetComponent<Button>().onClick.Invoke();
            Require(opened == -1, "Even a programmatic click cannot open a locked photo");
            PlayerPrefs.SetInt(game + ".Completed.0", 1);
            PlayerPrefs.SetInt(game + ".Completed.1", 4);
            Build(); Card(0, true); Card(1, false); Card(2, false); Card(3, false); Card(5, false);
            PlayerPrefs.SetInt(game + ".Completed.0", 7);
            Build(); Card(3, true);
            gallery.transform.Find("Image 3").GetComponent<Button>().onClick.Invoke();
            Require(opened == 3 && PuzzleGallery.Image(catalog, opened) == puzzles[0].bonusImage,
                "Completing all three difficulties reveals the bonus and opens its own image");
            PlayerPrefs.SetInt(game + ".Completed.0", 1);
            Build(); Card(3, false);
            PlayerPrefs.SetString(game + ".Story.FurthestStep", "step-1");
            Build(); Card(5, true);
            Build(int.MaxValue); Card(0, false); Card(1, false);
            Require(Enumerable.Range(0, PuzzleGallery.PageSize).Count(i => gallery.transform.Find("Image " + i).gameObject.activeSelf) == 2,
                "Pagination includes twelve configured photos with a bonus and skips the missing image");
            PlayerPrefs.SetInt(game + ".Completed.3", 4);
            PlayerPrefs.SetString(game + ".Story.FurthestStep", "step-3");
            Build(int.MaxValue); Card(0, false); Card(1, true);
            gallery.transform.Find("Image 1").GetComponent<Button>().onClick.Invoke();
            Require(opened == 14, "Unlocked photos keep their puzzle/difficulty identifier across pages");
            Build(0, GalleryCategory.Wallpapers); Card(0, true);
            Build(0, GalleryCategory.Scenes);
            Require(gallery.transform.Find("Empty").gameObject.activeSelf
                && MenuControls.Get<Text>(gallery.transform, "Empty").text == "Todavía no hay escenas disponibles.", "Scenes has its own empty state");
            Require(!gallery.transform.Find("Pages").gameObject.activeSelf
                && Enumerable.Range(0, PuzzleGallery.PageSize).All(i => !gallery.transform.Find("Image " + i).gameObject.activeSelf), "Scenes does not reuse puzzle photos or pagination");
            Build(int.MaxValue); Card(0, false); Card(1, true);
            Require(gallery.GetComponentsInChildren<Transform>(true).Length == objectCount, "Binding and pagination create no UI objects");
            Debug.Log("GALLERY_UNLOCK_VALIDATION_PASS: fresh saves, per-difficulty unlocks, hidden future content, safe locked callbacks, missing images, pagination and category/card reuse.");
        }
        finally
        {
            for (int i = 0; i < 4; i++) PlayerPrefs.DeleteKey(game + ".Completed." + i);
            PlayerPrefs.DeleteKey(game + ".Story.Furthest");
            PlayerPrefs.DeleteKey(game + ".Story.FurthestStep");
            PlayerPrefs.Save();
            audioField.SetValue(null, previousAudio); Object.DestroyImmediate(testAudio);
            EditorSceneManager.ClosePreviewScene(scene); Object.DestroyImmediate(catalog); Object.DestroyImmediate(story);
        }
    }
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException("Gallery unlocks: " + message); }
}
