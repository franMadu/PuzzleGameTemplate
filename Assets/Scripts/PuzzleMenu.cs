using UnityEngine;
using UnityEngine.UI;

public class PuzzleMenu : MonoBehaviour
{
    [SerializeField] private PuzzleCatalog catalog;
    [SerializeField] private RectTransform titleScreen;
    [SerializeField] private Texture2D titleArtwork;
    [SerializeField] private Texture2D titlePortrait;
    [SerializeField] private TitleCover[] titleCovers;
    [SerializeField] private RectTransform mainScreen;
    [SerializeField] private RectTransform galleryScreen;
    [SerializeField] private RectTransform imageScreen;
    [SerializeField] private RectTransform selectionScreen;
    [SerializeField] private RectTransform settingsScreen;
    [SerializeField] private RectTransform chaptersScreen;
    [SerializeField] private RectTransform subchaptersScreen;
    [SerializeField] private RectTransform difficultyScreen;
    [SerializeField] private RectTransform shopScreen;
    [SerializeField] private RectTransform challengesScreen;
    [SerializeField, HideInInspector] private int menuLayoutVersion;
    private int navigationSection;
    private RectTransform screen;
    private MainMenuSaveControls saveControls;
    private int selected;
    private bool storyMode;

    private int Unlocked => PuzzleProgress.Unlocked(catalog.Count, catalog.ProgressId);
    private int CompletedMask(int index) => PuzzleProgress.CompletedMask(index, catalog.ProgressId);
    private bool HasStory => catalog.Story != null && catalog.Story.Count > 0;

    private void Start()
    {
        foreach (var panel in new[] { titleScreen, mainScreen, galleryScreen, imageScreen,
                     selectionScreen, settingsScreen, chaptersScreen, subchaptersScreen, difficultyScreen, shopScreen, challengesScreen })
            if (panel != null) panel.gameObject.SetActive(false);
        GameAudio.PlayMusic(null);
        selected = Mathf.Clamp(PuzzleSession.Chapter, 0, Unlocked - 1);
        var page = PuzzleSession.MenuPage;
        PuzzleSession.MenuPage = PuzzleMenuPage.Main;
        if (page == PuzzleMenuPage.Main)
        {
            if (PuzzleSession.TitleDismissed) ShowMain();
            else ShowTitle();
        }
        else if (page == PuzzleMenuPage.Library) ShowLibrary();
        else if (page == PuzzleMenuPage.Shop) ShowShop(0, true);
        else if (page == PuzzleMenuPage.Challenges) ShowChallenges();
        else ShowSelection(true);
    }

    private RectTransform Open(RectTransform panel)
    {
        var previous = screen;
        screen = panel;
        screen.gameObject.SetActive(true);
        screen.SetAsLastSibling();
        if (previous != screen) ScreenTransition.Replace(previous, screen, false);
        var content = (RectTransform)screen.Find("Content");
        if (content != null)
        {
            MenuControls.SafeArea(content);
            BindNavigation(content, panel);
        }
        return content;
    }

    private void BindNavigation(RectTransform content, RectTransform panel)
    {
        if (panel == mainScreen) navigationSection = 0;
        else if (panel == chaptersScreen || panel == subchaptersScreen || panel == selectionScreen) navigationSection = 1;
        else if (panel == galleryScreen) navigationSection = 2;
        else if (panel == challengesScreen) navigationSection = 3;
        else if (panel == shopScreen) navigationSection = 4;
        if (content.Find("Wallet/Amount") != null)
            MenuControls.Get<Text>(content, "Wallet/Amount").text = StarEconomy.Balance(catalog).ToString();
        if (content.Find("Options") != null)
            MenuControls.Bind(content, "Options", () =>
            {
                var previous = screen;
                Open(settingsScreen).GetComponent<SettingsMenu>().Build(() => { Open(previous); });
            });
        if (content.Find("Navigation") == null) return;
        var names = new[] { "Home", "Chapters", "Gallery", "Challenges", "Shop" };
        UnityEngine.Events.UnityAction[] actions = { ShowMain, () => { PuzzleSession.LibraryChapter = -1; ShowLibrary(); },
            () => ShowGallery(), () => ShowChallenges(), () => ShowShop() };
        for (int i = 0; i < names.Length; i++)
        {
            var button = MenuControls.Bind(content, "Navigation/" + names[i], actions[i]);
            bool active = i == navigationSection;
            button.interactable = i != 1 || HasStory;
            var summerTab = button.GetComponent<SummerNavigationEffect>();
            if (summerTab != null) summerTab.SetSelected(active);
            else
            {
                button.GetComponent<Image>().color = active ? PuzzleUI.Accent : PuzzleUI.Panel;
                MenuControls.Get<Graphic>(button.transform, "Icon").color = active ? PuzzleUI.Ink : PuzzleUI.Muted;
            }
        }
    }

    private void ShowTitle()
    {
        var content = Open(titleScreen);
        MenuControls.Get<Text>(content, "Title").text = catalog.GameTitle;
        bool saved = GameSave.Exists(catalog);
        if (saveControls == null) saveControls = titleScreen.gameObject.AddComponent<MainMenuSaveControls>();
        var cover = titleCovers != null && titleCovers.Length > 0
            ? titleCovers[PuzzleSession.TitleCoverIndex(titleCovers.Length)]
            : null;
        if (cover?.Landscape == null || cover.Character == null) cover = null;
        saveControls.Build(content, titleArtwork != null ? titleArtwork : catalog.MenuBackground, titlePortrait, cover, saved,
            () => StartOrLoad(false), () => StartOrLoad(true), ExitGame);
    }

    public void ShowMain()
    {
        PuzzleSession.TitleDismissed = true;
        var content = Open(mainScreen);
        var texture = GamePreferences.MenuBackground(catalog);
        var companion = content.GetComponentInChildren<MenuAyame>(true);
        if (companion != null) companion.Build(catalog);
        if (content.Find("Story Card/Location") != null)
        {
            PostcardCompletionGraphic.Set(content.Find("Story Card"), PostcardProgress.Story(catalog));
            string location = HasStory
                ? catalog.Story[StoryProgress.Completed(catalog) ? 0 : StoryProgress.CurrentIndex(catalog)].title
                : catalog[0].title;
            MenuControls.Get<Text>(content, "Story Card/Location").text = location;
            CanvasText.Set(MenuControls.Get<Text>(content, "Story Card/State"), HasStory && StoryProgress.Completed(catalog) ? 1 : 0);
        }
        var header = (RectTransform)content.Find("Header");
        if (header != null && header.Find("Title Screen") == null)
        {
            var template = MenuControls.Get<Button>(titleScreen, "Content/Start");
            MainMenuSaveControls.AddTitleReturn(header, template, ShowTitle);
        }
        MenuControls.Get<Text>(content, "Wallet/Amount").text = StarEconomy.Balance(catalog).ToString();
        MenuControls.Bind(content, "Shop", () => ShowShop());
        var image = MenuControls.Get<RawImage>(mainScreen, "Menu Background/Artwork");
        MenuControls.SetTexture(image, texture, false);
        if (texture != null)
            image.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
        MenuControls.Bind(content, "Settings", () =>
        {
            var settings = Open(settingsScreen);
            settings.GetComponent<SettingsMenu>().Build(ShowMain);
        });
        MenuControls.Bind(content, "Gallery", () => ShowGallery());
        MenuControls.Bind(content, "Story", () =>
        {
            selected = HasStory ? StoryProgress.PreviewPuzzle(catalog) : FirstUnfinishedPuzzle();
            ShowSelection(true);
        });
        MenuControls.Bind(content, "Recap", () =>
        {
            PuzzleSession.LibraryChapter = -1;
            ShowLibrary();
        }).interactable = HasStory;
    }

    private int FirstUnfinishedPuzzle()
    {
        int chapter = 0;
        while (chapter < Unlocked - 1 && CompletedMask(chapter) != 0) chapter++;
        return chapter;
    }

    private void StartOrLoad(bool newGame)
    {
        if (HasStory && !catalog.Story.Validate(catalog, out string error))
        {
            Debug.LogError(error, catalog);
            return;
        }

        int chapter = newGame ? 0 : FirstUnfinishedPuzzle();
        int difficulty = catalog[chapter].StoryDifficulty;
        string destination = HasStory ? PuzzleSession.StoryScene : PuzzleSession.GameScenes[difficulty];
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError($"No se puede cargar la escena {destination}.", this);
            return;
        }

        ScreenTransition.Change(() =>
        {
            if (newGame) GameSave.StartNew(catalog);
            PuzzleSession.TitleDismissed = true;
            PuzzleSession.Chapter = chapter;
            PuzzleSession.Difficulty = difficulty;
            PuzzleSession.StoryMode = true;
            PuzzleSession.EndReplay();
            if (HasStory) StoryProgress.Begin(catalog);
            ScreenTransition.LoadScene(destination);
        });
    }

    private static void ExitGame()
    {
        ScreenTransition.Change(() =>
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    private void ShowLibrary()
    {
        if (!HasStory) return;
        new PuzzleLibrary(catalog, name => Open(name == "Chapter Selection" ? chaptersScreen :
            name == "Subchapter Selection" ? subchaptersScreen : difficultyScreen), ShowMain).Open();
    }

    private void ShowShop(int page = 0, bool puzzles = false)
        => ShowShopCategory(page, puzzles ? ShopCategory.Puzzles : ShopCategory.Wallpapers);

    private void ShowShopCategory(int page, ShopCategory category)
    {
        Open(shopScreen).GetComponent<StarShop>().Build(catalog, page, category,
            ShowShopCategory, index => ShowShopPuzzle(index, 0, page), ShowMain);
    }

    private void ShowShopPuzzle(int index, int difficulty, int page)
        => ShowPuzzleDetails(index, difficulty, () => ShowShop(page, true));

    private void ShowChallenges(int page = 0)
    {
        Open(challengesScreen).GetComponent<PuzzleChallenges>().Build(catalog, page, ShowChallenges,
            index => ShowChallengePuzzle(index, 0, page), () => ShowShop(0, true), ShowMain);
    }

    private void ShowChallengePuzzle(int index, int difficulty, int page)
        => ShowPuzzleDetails(index, difficulty, () => ShowChallenges(page));

    private void ShowPuzzleDetails(int index, int difficulty, System.Action back)
    {
        if (!StarEconomy.CanPlayPuzzle(catalog, index)) return;
        var content = Open(difficultyScreen);
        MenuControls.Get<Text>(content, "Title").text = catalog[index].title;
        for (int i = 0; i < 3; i++)
        {
            int choice = i;
            MenuControls.Bind(content, "Difficulty " + i, () => ShowPuzzleDetails(index, choice, back)).GetComponent<Image>().color
                = i == difficulty ? PuzzleUI.Accent : PuzzleUI.Panel;
            PostcardCompletionGraphic.Set(content.Find("Difficulty " + i), PostcardProgress.Puzzle(catalog, index, i));
        }
        bool completed = (CompletedMask(index) & (1 << difficulty)) != 0;
        var image = catalog[index].ImageForDifficulty(difficulty);
        MenuControls.SetTexture(MenuControls.Get<RawImage>(content, "Artwork"), completed ? image : null);
        content.Find("Hidden").gameObject.SetActive(!completed || image == null);
        CanvasText.Set(MenuControls.Get<Text>(content, "Grade"), completed ? 1 : 0);
        var stars = MenuControls.Get<PuzzleStarsGraphic>(content, "Grade/Stars");
        stars.Stars = PuzzleProgress.BestStars(index, difficulty, catalog.ProgressId);
        stars.gameObject.SetActive(completed);
        PostcardCompletionGraphic.Set(content, PostcardProgress.Puzzle(catalog, index, difficulty));
        MenuControls.Bind(content, "Play", () =>
        {
            if (!StarEconomy.CanPlayPuzzle(catalog, index)) return;
            PuzzleSession.EndReplay();
            PuzzleSession.Chapter = index;
            PuzzleSession.Difficulty = difficulty;
            PuzzleSession.StoryMode = false;
            ScreenTransition.LoadScene(PuzzleSession.GameScenes[difficulty]);
        }).interactable = image != null;
        MenuControls.Bind(content, "Back", () => back());
    }

    private void ShowGallery(int page = 0, GalleryCategory category = GalleryCategory.Puzzles)
    {
        Open(galleryScreen).GetComponent<PuzzleGallery>().Build(catalog, page,
            next => ShowGallery(next, category), index => ShowGalleryImage(index, page, category), ShowMain,
            category, next => ShowGallery(0, next));
    }

    private void ShowGalleryImage(int index, int page, GalleryCategory category)
    {
        Open(imageScreen);
        if (category == GalleryCategory.Wallpapers)
            imageScreen.GetComponent<GalleryImageViewer>().Build(catalog.WallpaperAt(index).image,
                () => ShowGallery(page, category), () => GamePreferences.SetMenuBackground(catalog, index),
                GamePreferences.MenuBackgroundIndex(catalog) == index);
        else
            imageScreen.GetComponent<GalleryImageViewer>().Build(PuzzleGallery.Image(catalog, index),
                () => ShowGallery(page, category));
    }

    private void ShowSelection(bool story)
    {
        if (!story) { ShowLibrary(); return; }
        storyMode = true;
        if (HasStory) selected = StoryProgress.PreviewPuzzle(catalog);
        var content = Open(selectionScreen);
        int storyDifficulty = catalog[selected].StoryDifficulty;
        bool completed = (CompletedMask(selected) & (1 << storyDifficulty)) != 0;
        MenuControls.SetTexture(MenuControls.Get<RawImage>(content, "Artwork"),
            completed ? catalog[selected].ImageForDifficulty(storyDifficulty) : null);
        content.Find("Hidden").gameObject.SetActive(!completed);
        PostcardCompletionGraphic.Set(content, PostcardProgress.Puzzle(catalog, selected, storyDifficulty));
        MenuControls.Get<Text>(content, "Location").text = HasStory
            ? catalog.Story[StoryProgress.Completed(catalog) ? 0 : StoryProgress.CurrentIndex(catalog)].title
            : catalog[selected].title;
        MenuControls.Bind(content, "Continue", PlaySelected);
        MenuControls.Bind(content, "Back", ShowMain);
    }

    private void PlaySelected()
    {
        if (storyMode && HasStory)
        {
            if (!catalog.Story.Validate(catalog, out string error))
            {
                Debug.LogError(error, catalog);
                return;
            }
            StoryProgress.Begin(catalog);
            ScreenTransition.LoadScene(PuzzleSession.StoryScene);
            return;
        }
        if (selected >= Unlocked) return;
        PuzzleSession.Chapter = selected;
        PuzzleSession.StoryMode = storyMode;
        PuzzleSession.Difficulty = catalog[selected].StoryDifficulty;
        ScreenTransition.LoadScene(PuzzleSession.GameScenes[PuzzleSession.Difficulty]);
    }
}
