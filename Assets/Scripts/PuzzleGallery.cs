using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum GalleryCategory { Puzzles, Wallpapers, Scenes }

public class PuzzleGallery : MonoBehaviour
{
    public const int PageSize = 10;
    private static readonly string[] VariantNames = { "Fácil", "Normal", "Difícil", "Bonus" };

    public static Texture2D Image(PuzzleCatalog catalog, int entry)
        => catalog[entry / PuzzleChapter.GalleryVariantCount].ImageForGallery(entry % PuzzleChapter.GalleryVariantCount);

    private static bool Unlocked(PuzzleCatalog catalog, int entry)
    {
        int puzzle = entry / PuzzleChapter.GalleryVariantCount;
        int variant = entry % PuzzleChapter.GalleryVariantCount;
        if (!StarEconomy.CanPlayPuzzle(catalog, puzzle)) return false;
        int completed = PuzzleProgress.CompletedMask(puzzle, catalog.ProgressId);
        return variant == 3 ? (completed & 7) == 7 : (completed & (1 << variant)) != 0;
    }

    public void Build(PuzzleCatalog catalog, int page, Action<int> changePage, Action<int> open, Action close,
        GalleryCategory category = GalleryCategory.Puzzles, Action<GalleryCategory> changeCategory = null)
    {
        var entries = new List<int>();
        if (category == GalleryCategory.Wallpapers)
        {
            WallpaperProgress.Synchronize(catalog);
            for (int i = 0; i < catalog.WallpaperCount; i++)
                if (WallpaperProgress.IsUnlocked(catalog, i)) entries.Add(i);
        }
        else if (category == GalleryCategory.Puzzles) for (int i = 0; i < catalog.Count; i++)
            for (int variant = 0; variant < PuzzleChapter.GalleryVariantCount; variant++)
                if (catalog[i].ImageForGallery(variant) != null)
                    entries.Add(i * PuzzleChapter.GalleryVariantCount + variant);

        int pages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)PageSize));
        page = Mathf.Clamp(page, 0, pages - 1);
        transform.Find("Empty").gameObject.SetActive(entries.Count == 0);
        CanvasText.Set(MenuControls.Get<Text>(transform, "Empty"), (int)category);
        foreach (var choice in new[] { GalleryCategory.Puzzles, GalleryCategory.Wallpapers, GalleryCategory.Scenes })
        {
            var captured = choice;
            string tab = choice.ToString();
            var button = MenuControls.Bind(transform, tab, () => changeCategory?.Invoke(captured));
            button.GetComponent<Image>().color = choice == category ? PuzzleUI.Accent : PuzzleUI.Panel;
        }
        for (int slot = 0; slot < PageSize; slot++)
        {
            string path = "Image " + slot;
            var card = transform.Find(path);
            bool visible = page * PageSize + slot < entries.Count;
            card.gameObject.SetActive(visible);
            if (!visible) continue;
            int index = entries[page * PageSize + slot];
            bool unlocked = category == GalleryCategory.Wallpapers || Unlocked(catalog, index);
            MenuControls.Bind(transform, path, () => { if (unlocked) open(index); }).interactable = unlocked;
            var texture = category == GalleryCategory.Wallpapers ? catalog.WallpaperAt(index).image : Image(catalog, index);
            var artwork = MenuControls.Get<RawImage>(card, "Artwork");
            MenuControls.SetTexture(artwork, unlocked ? texture : null);
            // Preserve the card's proportions without assigning a locked photo to its renderer.
            var fitter = artwork.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.aspectRatio = texture.width / (float)texture.height;
            card.Find("Hidden").gameObject.SetActive(!unlocked);
            PostcardCompletionGraphic.Set(card, unlocked && category == GalleryCategory.Puzzles
                ? index % PuzzleChapter.GalleryVariantCount == 3 ? PostcardMark.Completed
                    : PostcardProgress.Puzzle(catalog, index / PuzzleChapter.GalleryVariantCount, index % PuzzleChapter.GalleryVariantCount)
                : PostcardMark.None);
            var caption = card.Find("Caption");
            if (caption != null) caption.GetComponent<Text>().text = category == GalleryCategory.Wallpapers
                ? catalog.WallpaperAt(index).image.name.Replace('_', ' ')
                : catalog[index / PuzzleChapter.GalleryVariantCount].title + " · " + VariantNames[index % PuzzleChapter.GalleryVariantCount];
        }

        int current = page;
        transform.Find("Pages").gameObject.SetActive(pages > 1);
        MenuControls.Bind(transform, "Pages/Previous", () => changePage(current - 1)).interactable = page > 0;
        CanvasText.Set(MenuControls.Get<Text>(transform, "Pages/Number"), 0, page + 1, pages);
        MenuControls.Bind(transform, "Pages/Next", () => changePage(current + 1)).interactable = page + 1 < pages;
        MenuControls.Bind(transform, "Back", () => close());
        GetComponent<PhotoCardGrid>()?.Refresh();
    }
}

