using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ScreenTransition : MonoBehaviour
{
    private static ScreenTransition instance;
    private CanvasGroup curtain;
    private RawImage coverImage;
    private StoryStep pendingClock;
    private StoryStep shownMoment;
    private SceneClock clock;
    private bool busy;
    private bool preparingScene;
    private string pendingScene;
    private EventSystem navigationOwner;
    private bool navigationWasEnabled;
    public static bool IsBusy => instance != null && instance.busy;
    internal static bool AcceptsSceneChanges => !IsBusy || instance.preparingScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        var transition = EnsureInstance();
        transition.StartCoroutine(transition.Run(null, true));
    }

    private static ScreenTransition EnsureInstance()
    {
        if (instance != null) return instance;
        var root = new GameObject("Screen Transitions", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        instance = root.AddComponent<ScreenTransition>();
        instance.curtain = root.GetComponent<CanvasGroup>();
        var cover = new GameObject("Fade", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
        cover.SetParent(root.transform, false);
        cover.anchorMin = Vector2.zero; cover.anchorMax = Vector2.one;
        cover.offsetMin = cover.offsetMax = Vector2.zero;
        instance.coverImage = cover.GetComponent<RawImage>();
        instance.coverImage.color = Color.black;
        instance.curtain.alpha = 0;
        instance.curtain.blocksRaycasts = false;
        return instance;
    }

    public static void QueueSceneClock(StoryStep step)
    {
        if (HasNewStoryMoment(step))
            EnsureInstance().pendingClock = step;
    }

    public static bool HasNewStoryMoment(StoryStep moment) =>
        moment != null && !string.IsNullOrWhiteSpace(moment.sceneDate) &&
        !StorySequence.SameMoment(EnsureInstance().shownMoment, moment);

    public static void LoadStoryScene(string scene, StoryStep moment, Texture continuityBackground, Material material = null)
        => LoadScene(scene, HasNewStoryMoment(moment) ? null : continuityBackground, material);

    public static void Change(Action change)
    {
        var transition = EnsureInstance();
        if (transition.busy)
        {
            // Start and story callbacks can prepare their next view under the opaque curtain.
            if (transition.preparingScene) change?.Invoke();
            return;
        }
        transition.StartCoroutine(transition.Run(change, false));
    }

    public static void LoadScene(string scene) => LoadScene(scene, null, null);

    private void SetCover(Texture background, Material material = null)
    {
        coverImage.texture = background;
        coverImage.color = background != null ? Color.white : Color.black;
        coverImage.material = background != null ? material : null;
        coverImage.uvRect = new Rect(0, 0, 1, 1);
        if (background == null) return;
        float imageAspect = background.width / (float)background.height;
        float viewAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
        float width = Mathf.Min(1, viewAspect / imageAspect);
        float height = Mathf.Min(1, imageAspect / viewAspect);
        coverImage.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
    }

    private static void LoadScene(string scene, Texture background, Material material)
    {
        var transition = EnsureInstance();
        if (transition.busy)
        {
            if (transition.preparingScene && transition.pendingScene == null) transition.pendingScene = scene;
            return;
        }
        transition.pendingScene = scene;
        transition.StartCoroutine(transition.Run(null, false, background, material));
    }

    private IEnumerator Run(Action change, bool initial, Texture background = null, Material material = null)
    {
        busy = true;
        curtain.blocksRaycasts = true;
        BlockNavigation();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        SetCover(background, material);
        if (initial) curtain.alpha = 1;
        else yield return Fade(1, background != null ? .24f : .42f);
        preparingScene = true;
        change?.Invoke();
        // Give scene Start and story coroutines time to build their UI before uncovering it.
        for (int frame = 0; frame < 3; frame++) yield return null;
        while (pendingScene != null)
        {
            string scene = pendingScene;
            pendingScene = null;
            if (scene == PuzzleSession.MenuScene)
            {
                shownMoment = null;
                pendingClock = null;
            }
            yield return SceneManager.LoadSceneAsync(scene);
            for (int frame = 0; frame < 3; frame++) yield return null;
        }
        preparingScene = false;
        Canvas.ForceUpdateCanvases();
        if (pendingClock != null)
        {
            var step = pendingClock;
            pendingClock = null;
            shownMoment = step;
            if (clock == null) clock = SceneClock.Create(coverImage.rectTransform);
            yield return clock.Play(step.sceneDate, step.sceneHour);
        }
        yield return Fade(0, background != null ? .38f : .65f);
        SetCover(null);
        curtain.blocksRaycasts = false;
        busy = false;
        RestoreNavigation();
    }

    private void Update() { if (busy) BlockNavigation(); }
    private void BlockNavigation()
    {
        if (navigationOwner == EventSystem.current) return;
        RestoreNavigation();
        navigationOwner = EventSystem.current;
        if (navigationOwner == null) return;
        navigationWasEnabled = navigationOwner.sendNavigationEvents;
        navigationOwner.sendNavigationEvents = false;
    }
    private void RestoreNavigation()
    {
        if (navigationOwner != null) navigationOwner.sendNavigationEvents = navigationWasEnabled;
        navigationOwner = null;
    }
    private void OnDestroy() => RestoreNavigation();

    private IEnumerator Fade(float target, float duration)
    {
        float from = curtain.alpha;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            curtain.alpha = Mathf.Lerp(from, target, Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }
        curtain.alpha = target;
    }

    public static void Replace(RectTransform previous, RectTransform next, bool destroyPrevious = true)
        => EnsureInstance().StartCoroutine(Crossfade(previous, next, destroyPrevious));

    private static IEnumerator Crossfade(RectTransform previous, RectTransform next, bool destroyPrevious)
    {
        var incoming = next.GetComponent<CanvasGroup>();
        if (incoming == null) incoming = next.gameObject.AddComponent<CanvasGroup>();
        incoming.alpha = 0;
        incoming.interactable = false;
        incoming.blocksRaycasts = true;
        CanvasGroup outgoing = null;
        if (previous != null)
        {
            outgoing = previous.GetComponent<CanvasGroup>();
            if (outgoing == null) outgoing = previous.gameObject.AddComponent<CanvasGroup>();
            outgoing.interactable = false;
            outgoing.blocksRaycasts = false;
        }
        float oldAlpha = outgoing != null ? outgoing.alpha : 0;
        for (float elapsed = 0; elapsed < 0.22f; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / 0.22f);
            if (incoming == null) yield break;
            incoming.alpha = t;
            if (outgoing != null) outgoing.alpha = oldAlpha * (1 - t);
            yield return null;
        }
        if (incoming != null) { incoming.alpha = 1; incoming.interactable = true; }
        if (previous != null)
        {
            if (destroyPrevious) Destroy(previous.gameObject);
            else previous.gameObject.SetActive(false);
        }
    }
}
