using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class PuzzleTravelLayout : MonoBehaviour
{
    [SerializeField] private RectTransform boardFrame;
    private bool? portrait;

    private void OnEnable() => Arrange();
    private void OnRectTransformDimensionsChange() => Arrange();

    private void Arrange()
    {
        var area = ((RectTransform)transform).rect.size;
        if (area.x <= 0 || area.y <= 0) return;
        if (boardFrame != null)
        {
            // Scaling the frame keeps the board and its drag coordinates in the same local space.
            if (boardFrame.rect.width <= 0 || boardFrame.rect.height <= 0) return;
            float scale = Mathf.Min(area.x * .93f / boardFrame.rect.width, area.y * .68f / boardFrame.rect.height);
            boardFrame.localScale = new Vector3(scale, scale, 1);
            return;
        }

        bool narrow = area.x < area.y * .90f;
        if (portrait == narrow || transform.Find("Result Paper") == null) return;
        portrait = narrow;
        ArrangeResult(transform, narrow);
    }

    public static void ArrangeResult(Transform content, bool narrow)
    {
        if (narrow)
        {
            Place(content, "Result Paper", .035f, .025f, .965f, .88f);
            Place(content, "Artwork", .105f, .47f, .895f, .84f);
            Place(content, "Result Label", .10f, .414f, .90f, .461f);
            Place(content, "Grade", .28f, .345f, .72f, .407f);
            Place(content, "Moves", .10f, .296f, .90f, .34f);
            Place(content, "Best", .12f, .246f, .88f, .289f);
            Place(content, "Star Reward", .10f, .189f, .90f, .24f);
            Place(content, "Next", .10f, .109f, .90f, .174f);
            Place(content, "Play Again", .10f, .046f, .90f, .096f);
            return;
        }
        Place(content, "Result Paper", .035f, .085f, .965f, .87f);
        Place(content, "Artwork", .065f, .145f, .515f, .815f);
        Place(content, "Result Label", .55f, .755f, .935f, .818f);
        Place(content, "Grade", .627f, .64f, .858f, .738f);
        Place(content, "Moves", .55f, .55f, .935f, .625f);
        Place(content, "Best", .55f, .474f, .935f, .539f);
        Place(content, "Star Reward", .55f, .365f, .935f, .455f);
        Place(content, "Next", .55f, .23f, .935f, .329f);
        Place(content, "Play Again", .55f, .121f, .935f, .20f);
    }

    private static void Place(Transform content, string child, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)content.Find(child);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
