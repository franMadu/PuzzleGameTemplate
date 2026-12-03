using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class PuzzleTravelLayout : MonoBehaviour
{
    [SerializeField] private RectTransform boardFrame;
    private bool? portrait;
    private bool reserveDialogueSpace;

    public void ReserveDialogueSpace()
    {
        reserveDialogueSpace = true;
        Arrange();
    }

    private void OnEnable() => Arrange();
    private void OnRectTransformDimensionsChange() => Arrange();

    private void Arrange()
    {
        var area = ((RectTransform)transform).rect.size;
        if (area.x <= 0 || area.y <= 0) return;
        if (boardFrame != null)
        {
            ArrangeBoard(area);
            return;
        }

        bool narrow = area.x < area.y * .90f;
        if (portrait == narrow || transform.Find("Result Paper") == null) return;
        portrait = narrow;
        ArrangeResult(transform, narrow);
    }

    private void ArrangeBoard(Vector2 area)
    {
        float frameSize = boardFrame.rect.width;
        if (frameSize <= 0) return;

        float header = Mathf.Min(area.y * .17f, 60);
        float action = Mathf.Min(area.y * .17f, 54);
        float gap = Mathf.Min(area.y * .015f, 16);
        float side = Mathf.Min(area.x * .98f, area.y - header - action - 4 * gap);
        float boardMiddle = (action - header) * .5f;
        float boardX = 0;
        if (reserveDialogueSpace)
        {
            bool wide = area.x >= area.y * 1.08f;
            float boardBottom = area.y * -.19f;
            float boardLimit = wide ? area.y * .5f - header - gap :
                Mathf.Clamp(area.y * .5f - 380, area.y * .10f, area.y * .24f);
            side = Mathf.Min(area.x * (wide ? .52f : .91f), boardLimit - boardBottom);
            boardMiddle = (boardBottom + boardLimit) * .5f;
            boardX = wide ? area.x * .215f : Mathf.Min(area.x * .10f, (area.x - side) * .5f - gap);
        }
        float rowBottom = boardMiddle - side * .5f - gap - action;
        float rowWidth = Mathf.Max(side, Mathf.Min(area.x * .80f, 380));
        float actionWidth = Mathf.Min(rowWidth * .32f, 124);
        float backWidth = Mathf.Min(area.x * .24f, 124);
        float top = area.y * .5f;
        float boardTop = boardMiddle + side * .5f;
        bool titleAboveBoard = !reserveDialogueSpace && top - boardTop >= 2 * (header + gap);
        float titleTop = titleAboveBoard ? boardTop + gap + header : top;
        float titleHalfWidth = (titleAboveBoard ? side : area.x - 2 * (backWidth + gap)) * .5f;

        // Keep tile positions and drag coordinates in the board's original local space.
        boardFrame.anchorMin = boardFrame.anchorMax = Vector2.one * .5f;
        boardFrame.anchoredPosition = new Vector2(boardX, boardMiddle);
        boardFrame.localScale = Vector3.one * (side / frameSize);

        PlaceFromCenter("Back to Menu", -area.x * .5f, top - header, -area.x * .5f + backWidth, top);
        PlaceFromCenter("Title", -titleHalfWidth, titleTop - header, titleHalfWidth, titleTop);
        PlaceFromCenter("Status", -rowWidth * .5f, rowBottom, rowWidth * .5f - actionWidth - gap, rowBottom + action);
        PlaceFromCenter("Shuffle Button", rowWidth * .5f - actionWidth, rowBottom, rowWidth * .5f, rowBottom + action);

        float continueWidth = Mathf.Min(rowWidth, 240);
        PlaceFromCenter("Continue After Reveal", -continueWidth * .5f, rowBottom, continueWidth * .5f, rowBottom + action);
    }

    private void PlaceFromCenter(string child, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)transform.Find(child);
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }

    public static void ArrangeResult(Transform content, bool narrow)
    {
        if (narrow)
        {
            Place(content, "Result Paper", .035f, .025f, .965f, .975f);
            Place(content, "Result Label", .09f, .933f, .91f, .963f);
            Place(content, "Title", .09f, .878f, .91f, .929f);
            Place(content, "Artwork", .10f, .48f, .90f, .87f);
            Place(content, "Grade", .28f, .404f, .72f, .465f);
            Place(content, "Moves", .10f, .349f, .90f, .397f);
            Place(content, "Best", .15f, .295f, .85f, .344f);
            Place(content, "Star Reward", .10f, .231f, .90f, .283f);
            Place(content, "Next", .10f, .132f, .90f, .205f);
            Place(content, "Play Again", .10f, .054f, .45f, .12f);
            Place(content, "Back", .48f, .054f, .90f, .12f);
            return;
        }
        Place(content, "Result Paper", .075f, .09f, .925f, .91f);
        Place(content, "Artwork", .105f, .15f, .505f, .85f);
        Place(content, "Result Label", .54f, .818f, .89f, .866f);
        Place(content, "Title", .54f, .739f, .89f, .815f);
        Place(content, "Grade", .61f, .63f, .82f, .731f);
        Place(content, "Moves", .54f, .548f, .89f, .62f);
        Place(content, "Best", .565f, .47f, .865f, .538f);
        Place(content, "Star Reward", .54f, .377f, .89f, .451f);
        Place(content, "Next", .54f, .239f, .89f, .346f);
        Place(content, "Play Again", .54f, .142f, .70f, .225f);
        Place(content, "Back", .71f, .142f, .89f, .225f);
    }

    private static void Place(Transform content, string child, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)content.Find(child);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
