using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Reflow authored cards without stretching their photo frames.
[RequireComponent(typeof(RectTransform))]
public sealed class PhotoCardGrid : UIBehaviour, ILayoutController
{
    [SerializeField] private bool challenges;
    private const float Gap = 16;
    private readonly RectTransform[] cards = new RectTransform[PuzzleGallery.PageSize];
    private readonly float[] ratios = new float[PuzzleGallery.PageSize];

    public void Refresh() => LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
    protected override void OnEnable() { base.OnEnable(); Refresh(); }
    protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); Refresh(); }
    public void SetLayoutHorizontal() => Arrange();
    public void SetLayoutVertical() => Arrange();

    private void Arrange()
    {
        var area = ((RectTransform)transform).rect;
        if (area.width <= 0 || area.height <= 0) return;
        var photoBounds = TravelPostcardEffect.PhotoBounds(challenges);
        int capacity = challenges ? 6 : PuzzleGallery.PageSize;
        int columnsPerRow = challenges ? 3 : 5;
        int count = 0;
        for (int slot = 0; slot < capacity; slot++)
        {
            var card = transform.Find((challenges ? "Row " : "Image ") + slot) as RectTransform;
            if (card == null || !card.gameObject.activeSelf) continue;
            var image = MenuControls.Get<RawImage>(card, "Artwork");
            var fitter = image.GetComponent<AspectRatioFitter>();
            float photoRatio = image.texture != null ? image.texture.width / (float)image.texture.height
                : fitter != null ? fitter.aspectRatio : 1;
            cards[count] = card;
            // Match the photo well drawn by TravelPostcardEffect exactly.
            ratios[count++] = photoRatio * photoBounds.height / photoBounds.width;
        }
        if (count == 0) return;
        int rows = ((challenges ? count : capacity) + columnsPerRow - 1) / columnsPerRow;
        float top = challenges ? .86f : .79f;
        float width = area.width * .92f;
        float height = (area.height * (top - .18f) - Gap * (rows - 1)) / rows;
        for (int first = 0; first < count; first += columnsPerRow)
        {
            int columns = Mathf.Min(columnsPerRow, count - first);
            float sum = 0;
            for (int i = 0; i < columns; i++) sum += ratios[first + i];
            height = Mathf.Min(height, (width - Gap * (columns - 1)) / sum);
        }
        if (height <= 0) return;
        for (int first = 0; first < count; first += columnsPerRow)
        {
            int columns = Mathf.Min(columnsPerRow, count - first);
            float rowWidth = Gap * (columns - 1);
            for (int i = 0; i < columns; i++) rowWidth += height * ratios[first + i];
            float x = -rowWidth / 2;
            for (int i = 0; i < columns; i++)
            {
                var card = cards[first + i];
                float cardWidth = height * ratios[first + i];
                card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
                card.pivot = new Vector2(.5f, 1);
                card.sizeDelta = new Vector2(cardWidth, height);
                card.anchoredPosition = new Vector2(x + cardWidth / 2, -area.height * (1 - top) - first / columnsPerRow * (height + Gap));
                x += cardWidth + Gap;
            }
        }
    }
}
