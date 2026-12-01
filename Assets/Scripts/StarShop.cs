using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Six reusable cards and the wallet are authored in MainMenu's Canvas.
public enum ShopCategory { Wallpapers, Puzzles, Ayame }

public class StarShop : MonoBehaviour
{
    private const int PageSize = 6;
    public void Build(PuzzleCatalog catalog, int page, bool puzzles, Action<int, bool> navigate,
        Action<int> playPuzzle, Action close)
        => Build(catalog, page, puzzles ? ShopCategory.Puzzles : ShopCategory.Wallpapers,
            (p, category) => navigate(p, category == ShopCategory.Puzzles), playPuzzle, close);

    public void Build(PuzzleCatalog catalog, int page, ShopCategory category, Action<int, ShopCategory> navigate,
        Action<int> playPuzzle, Action close)
    {
        bool puzzles = category == ShopCategory.Puzzles;
        int pageSize = category == ShopCategory.Ayame ? 3 : PageSize;
        WallpaperProgress.Synchronize(catalog);
        var items = new List<int>();
        if (category == ShopCategory.Ayame)
        {
            for (int i = 0; i < catalog.AyameAppearanceCount; i++)
                if (catalog.AyameAppearanceAt(i)?.IsValid == true) items.Add(i);
        }
        else if (puzzles)
        {
            for (int i = 0; i < catalog.Count; i++)
                if (catalog[i].starCost > 0 && !string.IsNullOrWhiteSpace(catalog[i].id)
                    && (catalog[i].image != null || catalog[i].normalImage != null || catalog[i].hardImage != null)) items.Add(i);
        }
        else for (int i = 0; i < catalog.WallpaperCount; i++)
            if (catalog.WallpaperAt(i)?.image != null && catalog.WallpaperAt(i).starCost > 0) items.Add(i);
        int pages = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)pageSize));
        page = Mathf.Clamp(page, 0, pages - 1);
        int current = page;
        int balance = StarEconomy.Balance(catalog);
        MenuControls.Get<Text>(transform, "Wallet/Amount").text = balance.ToString();
        transform.Find("Empty").gameObject.SetActive(items.Count == 0);
        MenuControls.Bind(transform, "Wallpapers", () => navigate(0, ShopCategory.Wallpapers)).GetComponent<Image>().color = category == ShopCategory.Wallpapers ? PuzzleUI.Accent : PuzzleUI.Panel;
        MenuControls.Bind(transform, "Puzzles", () => navigate(0, ShopCategory.Puzzles)).GetComponent<Image>().color = puzzles ? PuzzleUI.Accent : PuzzleUI.Panel;
        if (transform.Find("Ayame") != null)
            MenuControls.Bind(transform, "Ayame", () => navigate(0, ShopCategory.Ayame)).GetComponent<Image>().color = category == ShopCategory.Ayame ? PuzzleUI.Accent : PuzzleUI.Panel;
        for (int slot = 0; slot < PageSize; slot++)
            transform.Find("Row " + slot).gameObject.SetActive(false);
        for (int slot = 0; slot < 3; slot++)
            if (transform.Find("Appearance Row " + slot) != null) transform.Find("Appearance Row " + slot).gameObject.SetActive(false);
        for (int slot = 0; slot < pageSize; slot++)
        {
            var row = transform.Find((category == ShopCategory.Ayame ? "Appearance Row " : "Row ") + slot);
            int offset = page * pageSize + slot;
            row.gameObject.SetActive(offset < items.Count);
            if (offset >= items.Count) continue;
            int index = items[offset];
            if (category == ShopCategory.Ayame)
            {
                PostcardCompletionGraphic.Set(row, PostcardMark.None);
                BuildAppearance(row, catalog, index, balance, () => navigate(current, category));
                continue;
            }
            bool owned = puzzles ? StarEconomy.OwnsPuzzle(catalog, index) : WallpaperProgress.IsUnlocked(catalog, index);
            PostcardCompletionGraphic.Set(row, puzzles && owned ? PostcardProgress.PuzzleAny(catalog, index) : PostcardMark.None);
            int cost = puzzles ? catalog[index].starCost : catalog.WallpaperAt(index).starCost;
            Texture2D image = puzzles ? catalog[index].image ?? catalog[index].normalImage ?? catalog[index].hardImage : catalog.WallpaperAt(index).image;
            MenuControls.SetTexture(MenuControls.Get<RawImage>(row, "Artwork"), image);
            MenuControls.Get<Text>(row, "Title").text = puzzles ? catalog[index].title : image.name.Replace('_', ' ');
            CanvasText.Set(MenuControls.Get<Text>(row, "Price"), owned ? 1 : 0, cost);
            CanvasText.Set(MenuControls.Get<Text>(row, "Buy/Label"), owned ? (puzzles ? 1 : 2) : 0);
            MenuControls.Bind(row, "Buy", () =>
            {
                if (owned)
                {
                    if (puzzles) playPuzzle(index);
                    else { GamePreferences.SetMenuBackground(catalog, index); navigate(current, category); }
                }
                else
                {
                    if (puzzles) StarEconomy.TryBuyPuzzle(catalog, index);
                    else StarEconomy.TryBuyWallpaper(catalog, index);
                    navigate(current, category);
                }
            }).interactable = owned || balance >= cost;
        }
        transform.Find("Pages").gameObject.SetActive(pages > 1);
        MenuControls.Bind(transform, "Pages/Previous", () => navigate(current - 1, category)).interactable = page > 0;
        CanvasText.Set(MenuControls.Get<Text>(transform, "Pages/Number"), 0, page + 1, pages);
        MenuControls.Bind(transform, "Pages/Next", () => navigate(current + 1, category)).interactable = page + 1 < pages;
        MenuControls.Bind(transform, "Back", () => close());
    }

    private static void BuildAppearance(Transform row, PuzzleCatalog catalog, int index, int balance, Action refresh)
    {
        var item = catalog.AyameAppearanceAt(index);
        bool owned = StarEconomy.OwnsAyameAppearance(catalog, index);
        bool selected = AyameAppearanceProgress.SelectedIndex(catalog) == index;
        var artwork = MenuControls.Get<RawImage>(row, "Artwork");
        artwork.texture = item.portrait.texture;
        var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(item.portrait);
        artwork.uvRect = new Rect(uv.x, uv.y, uv.z - uv.x, uv.w - uv.y);
        artwork.gameObject.SetActive(true);
        var fitter = artwork.GetComponent<AspectRatioFitter>();
        // Outer UVs can trim transparent margins; fit the sampled pixels, not the untrimmed sprite rect.
        if (fitter != null) fitter.aspectRatio = artwork.texture.width * artwork.uvRect.width
            / (artwork.texture.height * artwork.uvRect.height);
        MenuControls.Get<Text>(row, "Title").text = item.title;
        MenuControls.Get<Text>(row, "Price").text = item.starCost == 0 ? "Gratis" : owned ? "Adquirido" : item.starCost + " estrellas";
        MenuControls.Get<Text>(row, "Buy/Label").text = selected ? "En uso" : owned ? "Usar" : "Comprar";
        MenuControls.Bind(row, "Buy", () =>
        {
            if (StarEconomy.OwnsAyameAppearance(catalog, index) || StarEconomy.TryBuyAyameAppearance(catalog, index))
                AyameAppearanceProgress.Select(catalog, index);
            refresh();
        }).interactable = !selected && (owned || balance >= item.starCost);
    }
}
