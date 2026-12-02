using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class StoryJournal : MonoBehaviour
{
    [SerializeField] private RectTransform action;
    private bool arranging;

    public void Show(PuzzleCatalog catalog, int nextPuzzle)
    {
        var story = catalog.Story;
        bool hasStory = story != null && story.Count > 0;
        bool completed = hasStory && StoryProgress.Completed(catalog);
        bool started = hasStory ? StoryProgress.HasSave(catalog) : PuzzleProgress.HasSave(catalog);
        int index = hasStory ? StoryProgress.CurrentIndex(catalog) : 0;
        var step = hasStory && !completed ? story[index] : null;
        var title = MenuControls.Get<Text>(transform, "Location");
        var entry = MenuControls.Get<Text>(transform, "State");
        var photo = MenuControls.Get<RawImage>(transform, "Photo");

        title.text = completed ? "Viaje completado" : step?.title ?? catalog[nextPuzzle].title;
        entry.text = completed ? "Has llegado al final de esta aventura." :
            !string.IsNullOrWhiteSpace(step?.journalSummary) ? step.journalSummary :
            step?.kind == StoryStepKind.Puzzle ? "Te queda un puzle por resolver." :
            started ? "Retoma la aventura desde esta entrada." : "Tu aventura empieza aquí.";

        Texture2D background = hasStory ? FindBackground(story, index) : catalog[nextPuzzle].introduction?.Background;
        MenuControls.SetTexture(photo, background ?? catalog.MenuBackground, false);
        PostcardCompletionGraphic.Set(transform, PostcardProgress.Story(catalog));
        MenuControls.Get<Text>(action, "Label").text = completed ? "Ver final  ›" :
            started ? "Continuar aventura  ›" : "Iniciar aventura  ›";
        Arrange();
    }

    private static Texture2D FindBackground(StorySequence story, int index)
    {
        for (int i = Mathf.Min(index, story.Count - 1); i >= 0; i--)
        {
            var dialogue = story[i]?.conversation;
            if (dialogue == null) continue;
            if (dialogue.Background != null) return dialogue.Background;
            foreach (var line in dialogue.Lines)
                if (line?.background != null) return line.background;
        }
        return null;
    }

    private void OnRectTransformDimensionsChange() => Arrange();

    private void Arrange()
    {
        if (arranging || action == null || !(transform.parent is RectTransform content)) return;
        var rect = (RectTransform)transform;
        var size = content.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        bool portrait = size.x < size.y * .90f;
        var min = portrait ? new Vector2(.055f, .18f) : new Vector2(.51f, .36f);
        var max = portrait ? new Vector2(.945f, .50f) : new Vector2(.98f, .76f);
        if (rect.anchorMin == min && rect.anchorMax == max && action.anchorMin == min && action.anchorMax == max) return;

        arranging = true;
        Place(rect, min, max);
        Place(action, min, max);
        arranging = false;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
