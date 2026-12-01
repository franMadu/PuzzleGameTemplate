using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using OneHandPuzzle.Prototypes.NewPuzzle;
using Object = UnityEngine.Object;

public static class AyameAppearanceValidation
{
    [MenuItem("Tools/One Hand Puzzle/Validate Ayame Menu and Purchases")]
    public static void Run()
    {
        var source = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Data/PuzzleCatalog.asset");
        var catalog = Object.Instantiate(source);
        string game = "AyameValidation." + Guid.NewGuid().ToString("N");
        Set(catalog, "progressId", game);
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu.unity");
        try
        {
            Require(catalog.AyameAppearanceCount == 5, "Base, swimsuit, torn swimsuit, towel and maid are available");
            Require(Enumerable.Range(0, catalog.AyameAppearanceCount).All(i => catalog.AyameAppearanceAt(i).IsValid &&
                !catalog.AyameAppearanceAt(i).id.Contains("bikini")), "All appearances have sprites and profiles, without bikini");
            Require(StarEconomy.OwnsAyameAppearance(catalog, 0) && !StarEconomy.OwnsAyameAppearance(catalog, 1), "Base is free; paid appearances start locked");
            Require(AyameAppearanceProgress.SelectedIndex(catalog) == 0 && !AyameAppearanceProgress.Select(catalog, 1), "Locked appearance cannot be selected");
            Require(!StarEconomy.TryBuyAyameAppearance(catalog, 1) && StarEconomy.Balance(catalog) == 0, "Insufficient balance rejects purchase");
            for (int difficulty = 0; difficulty < 3; difficulty++) StarEconomy.RecordResult(game, 0, difficulty, 3, catalog.Count);
            int balance = StarEconomy.Balance(catalog);
            int firstCost = catalog.AyameAppearanceAt(1).starCost;
            Require(StarEconomy.TryBuyAyameAppearance(catalog, 1) && StarEconomy.Balance(catalog) == balance - firstCost, "Purchase charges exactly its price");
            Require(!StarEconomy.TryBuyAyameAppearance(catalog, 1) && StarEconomy.Balance(catalog) == balance - firstCost, "Duplicate purchase cannot charge twice");
            Require(AyameAppearanceProgress.Select(catalog, 1) && AyameAppearanceProgress.SelectedIndex(catalog) == 1, "Selection persists by appearance ID");
            Require(StarEconomy.TryBuyAyameAppearance(catalog, 2) && AyameAppearanceProgress.Select(catalog, 2), "Torn swimsuit can be bought and equipped");
            for (int difficulty = 0; difficulty < 3; difficulty++) StarEconomy.RecordResult(game, 1, difficulty, 3, catalog.Count);
            for (int i = 3; i < catalog.AyameAppearanceCount; i++)
            {
                int before = StarEconomy.Balance(catalog);
                Require(!AyameAppearanceProgress.Select(catalog, i), "New outfits start locked");
                Require(StarEconomy.TryBuyAyameAppearance(catalog, i)
                    && StarEconomy.Balance(catalog) == before - catalog.AyameAppearanceAt(i).starCost, "New outfit charges its configured price");
                Require(!StarEconomy.TryBuyAyameAppearance(catalog, i) && AyameAppearanceProgress.Select(catalog, i), "New outfits can be equipped without duplicate charges");
            }
            Require(!StarEconomy.TryBuyAyameAppearance(catalog, -1) && !AyameAppearanceProgress.Select(catalog, 99), "Invalid indices rejected");
            int spentBalance = StarEconomy.Balance(catalog);
            Require(AyameAppearanceProgress.Select(catalog, 0) && StarEconomy.Balance(catalog) == spentBalance, "Switching back to base is free");

            var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PuzzleMenu>(true)).Single();
            var main = Get<RectTransform>(menu, "mainScreen"); main.gameObject.SetActive(true);
            var companion = main.GetComponentInChildren<MenuAyame>(true);
            var portrait = Get<Image>(companion, "portrait");
            var speech = Get<PrototypeCharacterSpeech>(companion, "speech");
            var jiggle = Get<PrototypeCharacterJiggle>(companion, "jiggle");
            var mouth = Get<PrototypeTalkingMouthGraphic>(companion, "mouth");
            int objectCount = main.GetComponentsInChildren<Transform>(true).Length;
            for (int i = 0; i < catalog.AyameAppearanceCount; i++)
            {
                Require(AyameAppearanceProgress.Select(catalog, i), "Owned appearance can be selected");
                string profileBefore = JsonUtility.ToJson(catalog.AyameAppearanceAt(i).interaction);
                companion.Build(catalog);
                Require(portrait.sprite == catalog.AyameAppearanceAt(i).portrait, "Menu uses selected sprite");
                companion.Interact();
                Require(mouth.IsMouthOpen && Get<RectTransform>(speech, "bubble").gameObject.activeSelf, "Every appearance speaks with an animated mouth");
                Require(!ReferenceEquals(Get<PrototypeCharacterJiggle.Region[]>(jiggle, "regions"), catalog.AyameAppearanceAt(i).interaction.regions),
                    "Each portrait has its own spring state");
                Require(JsonUtility.ToJson(catalog.AyameAppearanceAt(i).interaction) == profileBefore, "Interaction never mutates profile assets");
                speech.ResetSpeech();
                Require(!mouth.IsMouthOpen, "Leaving conversation closes mouth");
            }
            Require(main.GetComponentsInChildren<Transform>(true).Length == objectCount, "Companion creates no runtime UI");

            var shop = Get<RectTransform>(menu, "shopScreen").Find("Content").GetComponent<StarShop>();
            AyameAppearanceProgress.Select(catalog, 2);
            int shopObjects = shop.GetComponentsInChildren<Transform>(true).Length;
            shop.Build(catalog, 0, ShopCategory.Ayame, (_, __) => { }, _ => { }, () => { });
            Require(shop.transform.Find("Ayame") != null && shop.transform.Find("Appearance Row 2").gameObject.activeSelf,
                "Authored Ayame category and all three cards are present");
            Require(!shop.transform.Find("Row 0").gameObject.activeSelf, "Appearance cards use the dedicated layout");
            for (int i = 0; i < 3; i++)
            {
                var artwork = MenuControls.Get<RawImage>(shop.transform, "Appearance Row " + i + "/Artwork");
                var visible = catalog.AyameAppearanceAt(i).portrait.textureRect;
                var fitter = artwork.GetComponent<AspectRatioFitter>();
                Require(fitter != null && fitter.aspectMode == AspectRatioFitter.AspectMode.FitInParent
                    && Mathf.Approximately(fitter.aspectRatio, visible.width / visible.height),
                    "Shop portraits preserve their visible proportions, including trimmed swimsuit sprites");
            }
            Require(MenuControls.Get<Text>(shop.transform, "Appearance Row 2/Buy/Label").text == "En uso", "Selected appearance is marked in use");
            AyameAppearanceProgress.Select(catalog, 4);
            shop.Build(catalog, 1, ShopCategory.Ayame, (_, __) => { }, _ => { }, () => { });
            Require(shop.transform.Find("Pages").gameObject.activeSelf
                && MenuControls.Get<Text>(shop.transform, "Pages/Number").text == "2 / 2", "Five outfits paginate across two pages");
            Require(!shop.transform.Find("Appearance Row 2").gameObject.activeSelf, "Last appearance page hides its unused card");
            for (int slot = 0; slot < 2; slot++)
            {
                var artwork = MenuControls.Get<RawImage>(shop.transform, "Appearance Row " + slot + "/Artwork");
                Require(artwork.texture == catalog.AyameAppearanceAt(3 + slot).portrait.texture, "Second page shows towel and maid");
                Require(Mathf.Approximately(artwork.GetComponent<AspectRatioFitter>().aspectRatio,
                    artwork.texture.width * artwork.uvRect.width / (artwork.texture.height * artwork.uvRect.height)), "New shop portraits preserve their proportions");
            }
            Require(MenuControls.Get<Text>(shop.transform, "Appearance Row 1/Buy/Label").text == "En uso", "Maid selection is shown on the second page");
            shop.Build(catalog, 0, ShopCategory.Puzzles, (_, __) => { }, _ => { }, () => { });
            Require(!shop.transform.Find("Appearance Row 0").gameObject.activeSelf, "Other shop categories hide appearance cards");
            Require(shopObjects == shop.GetComponentsInChildren<Transform>(true).Length, "Shop reuses all authored cards");

            var entries = Get<AyameAppearance[]>(catalog, "ayameAppearances");
            Array.Reverse(entries);
            Set(catalog, "ayameAppearances", entries);
            Require(AyameAppearanceProgress.SelectedIndex(catalog) == 0 && StarEconomy.OwnsAyameAppearance(catalog, 0), "Purchase and selection survive catalog reordering");
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Player).Select(assembly => assembly.name).ToArray();
            Require(assemblies.Contains("OneHandPuzzle.CharacterInteraction") && !assemblies.Contains("OneHandPuzzle.NewPuzzlePrototype"),
                "Interaction ships in player builds while the puzzle prototype remains Editor-only");
            Debug.Log("AYAME_APPEARANCE_VALIDATION_PASS: purchases, insufficient funds, duplicate protection, saved selection, reorder, five profiles, menu interaction, two shop pages and player assembly inclusion.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            PlayerPrefs.DeleteKey(game + ".StarEconomy.v1");
            PlayerPrefs.DeleteKey(game + ".Ayame.Selected.v1");
            PlayerPrefs.Save();
            Object.DestroyImmediate(catalog);
        }
    }

    private static T Get<T>(object value, string field) => (T)value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
    private static void Set(object value, string field, object data) => value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, data);
    private static void Require(bool condition, string message) { if (!condition) throw new Exception("Ayame: " + message); }
}
