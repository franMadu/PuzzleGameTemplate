using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// The title screen's authored Start button supplies the shared styling.
public sealed class MainMenuSaveControls : MonoBehaviour
{
    private static readonly Color Ivory = new Color32(255, 246, 224, 255);
    private static readonly Color DeepBlue = new Color32(15, 26, 36, 255);
    private static readonly int WindTime = Shader.PropertyToID("_TitleCoverTime");
    private const float ArtworkDrift = .012f;
    private RawImage artwork;
    private RawImage portrait;
    private RectTransform contactShadows;
    private TitleCoverShadowGraphic castShadow;
    private TitleCover cover;
    private Rect artworkCrop;
    private float artworkDriftScale;
    private Texture2D shadeTexture;
    private Texture2D actionShadeTexture;
    private Texture2D contactShadowTexture;
    private Material castShadowMaterial;
    private Material portraitMaterial;
    private Text heading;
    private Text tagline;
    private Text copyright;
    private RectTransform card;
    private CanvasGroup contentGroup;
    private CanvasGroup dialog;
    private RectTransform dialogPanel;
    private Button loadButton;
    private Button newButton;
    private Button exitButton;
    private Button cancelButton;
    private Font font;
    private Color primary;
    private Color primaryText;
    private Action startNew;
    private bool hasSave;
    private bool animating;

    public void Build(RectTransform content, Texture2D background, Texture2D character, TitleCover selectedCover,
        string copyrightNotice, bool saved,
        Action load, Action newGame, Action exit)
    {
        startNew = newGame;
        hasSave = saved;
        if (card == null)
        {
            var template = MenuControls.Get<Button>(content, "Start");
            var label = MenuControls.Get<Text>(template.transform, "Label");
            font = label.font;
            primary = template.targetGraphic.color;
            primaryText = label.color;
            contentGroup = content.GetComponent<CanvasGroup>();
            if (contentGroup == null) contentGroup = content.gameObject.AddComponent<CanvasGroup>();
            cover = selectedCover;
            BuildArtwork(content, background, character);
            BuildCopyright(content, copyrightNotice);
            template.gameObject.SetActive(false);

            card = new GameObject("Save Actions", typeof(RectTransform)).GetComponent<RectTransform>();
            card.SetParent(content, false);
            loadButton = CloneButton(template, card, "Load Game", "Cargar partida", load);
            newButton = CloneButton(template, card, "New Game", "Nueva partida",
                () => { if (hasSave) SetDialog(true); else startNew(); });
            exitButton = CloneButton(template, card, "Exit Game", "Salir", exit);
            actionShadeTexture = MakeGradient("Action Shade", (x, y) =>
            {
                float across = 1 - Mathf.Abs(x * 2 - 1);
                float height = 1 - Mathf.Abs(y * 2 - 1);
                float opacity = .38f * Mathf.SmoothStep(0, 1, across / .62f)
                    * Mathf.SmoothStep(0, 1, height / .68f);
                return new Color(0, 0, 0, opacity);
            });
            AddActionShade(loadButton);
            AddActionShade(newButton);
            AddActionShade(exitButton);
            StyleTitleAction(loadButton, true);
            StyleTitleAction(exitButton, false);
            BuildDialog();
        }

        loadButton.gameObject.SetActive(saved);
        StyleTitleAction(newButton, !saved);
        LinkActions(loadButton, null, newButton);
        LinkActions(newButton, saved ? loadButton : null, exitButton);
        LinkActions(exitButton, newButton, null);
        ResizeToContent();
        StartCoroutine(FocusFirst(saved ? loadButton : newButton));
    }

    private void BuildCopyright(RectTransform content, string notice)
    {
        if (string.IsNullOrWhiteSpace(notice)) return;
        copyright = Label(content, "Copyright", notice, Vector2.zero, Vector2.right, 17, false);
        copyright.resizeTextMinSize = 10;
        copyright.color = Ivory;
        SetTitleTextOutline(copyright);
    }

    private void BuildArtwork(RectTransform content, Texture2D background, Texture2D character)
    {
        var paper = content.Find("Travel Paper");
        if (paper != null) paper.gameObject.SetActive(false);
        artwork = MakeArtwork("Title Artwork", cover != null ? cover.Landscape : background);
        if (cover != null)
        {
            var coverShader = Resources.Load<Shader>("TitleCoverArtwork");
            if (coverShader != null && coverShader.isSupported)
            {
                Shader.SetGlobalFloat(WindTime, Time.unscaledTime);
                castShadowMaterial = MakeCoverMaterial(coverShader);
                castShadowMaterial.EnableKeyword("COVER_CAST_SHADOW");
                castShadow = MakeArtwork<TitleCoverShadowGraphic>("Cast Shadow");
                castShadow.texture = cover.Character;
                castShadow.material = castShadowMaterial;
                castShadow.color = cover.ShadowColor;
                portraitMaterial = MakeCoverMaterial(coverShader);
            }
            contactShadowTexture = MakeGradient("Character Contact Shadow", (x, y) =>
            {
                float radius = (new Vector2(x, y) * 2 - Vector2.one).magnitude;
                return new Color(.07f, .07f, .09f, .56f * Mathf.SmoothStep(1, 0, radius));
            });
            contactShadows = new GameObject("Contact Shadows", typeof(RectTransform)).GetComponent<RectTransform>();
            contactShadows.SetParent(transform, false);
            foreach (var foot in cover.ShadowContacts)
            {
                var contact = MakeArtwork("Sole Shadow", contactShadowTexture).rectTransform;
                contact.SetParent(contactShadows, false);
                PositionArtwork(contact, foot, Vector2.one * .5f, Vector2.zero);
            }
            portrait = MakeArtwork("Title Portrait", cover.Character);
            if (portraitMaterial != null) portrait.material = portraitMaterial;
        }
        else portrait = MakeArtwork("Title Portrait", character);
        shadeTexture = MakeShade();
        MakeArtwork("Title Shade", shadeTexture);
        content.SetAsLastSibling();

        heading = MenuControls.Get<Text>(content, "Title");
        tagline = content.Find("Summer Tagline")?.GetComponent<Text>();
        heading.color = Ivory;
        heading.resizeTextMaxSize = 76;
        heading.fontSize = 76;
        heading.alignment = TextAnchor.MiddleLeft;
        if (cover != null) SetTitleTextOutline(heading);
        if (tagline != null)
        {
            tagline.color = Ivory;
            tagline.alignment = TextAnchor.MiddleLeft;
            if (cover != null) SetTitleTextOutline(tagline);
        }
    }

    private Material MakeCoverMaterial(Shader shader)
    {
        var material = new Material(shader);
        material.SetTexture("_WindMask", cover.WindMask != null ? cover.WindMask : Texture2D.blackTexture);
        material.SetVector("_WindStrength", new Vector4(cover.WindStrength.x, cover.WindStrength.y, 0, 0));
        return material;
    }

    private Texture2D MakeShade()
        => MakeGradient("Title Contrast", (x, y) =>
        {
            float bottom = .66f * (1 - Mathf.SmoothStep(0, 1, y / .40f));
            float left = (cover == null ? .77f : .52f) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, .70f, x)));
            if (cover != null) left *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .72f, y));
            var tint = DeepBlue;
            tint.a = 1 - (1 - left) * (1 - bottom);
            return tint;
        });

    private static Texture2D MakeGradient(string name, Func<float, float, Color> sample)
    {
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = sample(x / (size - 1f), y / (size - 1f));
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private RawImage MakeArtwork(string name, Texture2D texture)
    {
        var image = MakeArtwork<RawImage>(name);
        image.texture = texture;
        image.gameObject.SetActive(texture != null);
        return image;
    }

    private T MakeArtwork<T>(string name) where T : RawImage
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        image.transform.SetParent(transform, false);
        Place(image.rectTransform, Vector2.zero, Vector2.one);
        image.raycastTarget = false;
        return image;
    }

    public static void AddTitleReturn(RectTransform header, Button template, Action showTitle)
    {
        var button = CloneButton(template, header, "Title Screen", "‹  Portada", showTitle);
        Place((RectTransform)button.transform, new Vector2(.015f, .05f), new Vector2(.18f, .77f));
    }

    private void BuildDialog()
    {
        var overlay = Panel(transform, "Replace Save Dialog", Vector2.zero, Vector2.one,
            new Color(primary.r * .5f, primary.g * .5f, primary.b * .5f, .64f), 0);
        overlay.GetComponent<Image>().raycastTarget = true;
        dialog = overlay.gameObject.AddComponent<CanvasGroup>();
        dialogPanel = Panel(overlay, "Confirmation", Vector2.one * .5f, Vector2.one * .5f, PuzzleUI.Panel, 20);
        Label(dialogPanel, "Title", "¿Empezar una nueva partida?", new Vector2(.07f, .71f), new Vector2(.93f, .91f), 25, true);
        Label(dialogPanel, "Message", "Se borrará la partida guardada y todo su progreso. Esta acción es irreversible.",
            new Vector2(.11f, .37f), new Vector2(.89f, .70f), 19, false);
        cancelButton = MakeButton(dialogPanel, "Cancel", "Cancelar", false, () => SetDialog(false));
        Place((RectTransform)cancelButton.transform, new Vector2(.08f, .13f), new Vector2(.47f, .32f));
        var confirm = MakeButton(dialogPanel, "Confirm", "Borrar y empezar", true, () => startNew());
        Place((RectTransform)confirm.transform, new Vector2(.53f, .13f), new Vector2(.92f, .32f));
        cancelButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirm };
        confirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancelButton };
        overlay.gameObject.SetActive(false);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (dialogPanel != null) ResizeToContent();
    }

    private void ResizeToContent()
    {
        var content = (RectTransform)contentGroup.transform;
        var area = content.rect.size;
        if (area.x <= 0 || area.y <= 0) return;
        bool narrow = area.x < area.y;
        float headingRight = narrow ? (cover == null ? .94f : .51f) : .56f;
        Place(heading.rectTransform, new Vector2(.075f, .72f), new Vector2(headingRight, .90f));
        if (tagline != null)
            Place(tagline.rectTransform, new Vector2(.079f, .675f), new Vector2(headingRight, .74f));
        var screen = ((RectTransform)transform).rect.size;
        card.anchorMin = card.anchorMax = new Vector2(.5f, 0);
        card.pivot = new Vector2(.5f, 0);
        float footerHeight = copyright == null ? 0 : Mathf.Clamp(area.y * .032f, 18, 30);
        card.anchoredPosition = new Vector2(0, 4 + footerHeight);
        if (copyright != null)
            copyright.rectTransform.offsetMax = new Vector2(0, footerHeight);
        card.sizeDelta = new Vector2(Mathf.Min(620, area.x), Mathf.Clamp(area.y * .092f, 50, 76));
        PlaceAction(loadButton, 0, 3);
        PlaceAction(newButton, hasSave ? 1 : 0, hasSave ? 3 : 2);
        PlaceAction(exitButton, hasSave ? 2 : 1, hasSave ? 3 : 2);
        dialogPanel.sizeDelta = new Vector2(Mathf.Min(440, area.x * .82f), Mathf.Min(208, area.y * .42f));
        if (screen.x <= 0 || screen.y <= 0) return;
        bool wide = cover != null && cover.WideLandscape != null && screen.x / screen.y >= .91f;
        if (cover != null) artwork.texture = wide ? cover.WideLandscape : cover.Landscape;
        var footing = wide ? cover.WideFooting : cover?.Footing ?? Vector2.zero;
        if (artwork.texture != null)
        {
            float ratio = (screen.x / screen.y) / (artwork.texture.width / (float)artwork.texture.height);
            var cropSize = new Vector2(Mathf.Min(ratio, 1), Mathf.Min(1 / ratio, 1)) * .97f;
            var origin = (Vector2.one - cropSize) * .5f;
            if (cover != null)
            {
                float characterCenter = wide ? .68f : cover.PortraitCenter;
                origin.x = Mathf.Clamp(footing.x - characterCenter * cropSize.x, ArtworkDrift, 1 - cropSize.x - ArtworkDrift);
                float desiredFooting = wide ? .17f : .22f;
                float verticalOrigin = footing.y - desiredFooting * cropSize.y;
                if (!wide)
                    verticalOrigin = Mathf.Max(verticalOrigin,
                        Mathf.Min(cover.PortraitSky - cropSize.y, footing.y - .10f * cropSize.y));
                origin.y = Mathf.Clamp(verticalOrigin, 0, 1 - cropSize.y);
            }
            artworkCrop = new Rect(origin, cropSize);
            artworkDriftScale = screen.x / cropSize.x;
        }
        if (cover != null)
        {
            var feet = (footing - artworkCrop.min) / artworkCrop.size;
            float characterAspect = portrait.texture.width / (float)portrait.texture.height;
            float height = screen.y * Mathf.Min(cover.CharacterHeight, .97f - feet.y);
            float widthLimit = wide ? .52f : 2 * (.97f - feet.x);
            float width = Mathf.Min(height * characterAspect, screen.x * widthLimit);
            height = width / characterAspect;
            PositionArtwork(portrait.rectTransform, feet, new Vector2(.5f, 0), new Vector2(width, height));
            if (castShadow != null)
            {
                PositionArtwork(castShadow.rectTransform, feet, new Vector2(.5f, 0), new Vector2(width, height));
                var contacts = cover.ShadowContacts;
                castShadow.SetGroundProjection(cover.ShadowProjection(wide), contacts[0], contacts[contacts.Count - 1]);
            }
            PositionArtwork(contactShadows, feet, new Vector2(.5f, 0), new Vector2(width, height));
            foreach (RectTransform contact in contactShadows)
                contact.sizeDelta = new Vector2(width * .34f, height * .023f);
        }
        else if (portrait.texture != null)
        {
            var rect = portrait.rectTransform;
            var top = new Vector2(narrow ? .66f : .76f, narrow ? .69f : .91f);
            Place(rect, top, top);
            rect.pivot = new Vector2(.5f, 1);
            float height = screen.y * (narrow ? .95f : 1.18f);
            rect.sizeDelta = new Vector2(height * portrait.texture.width / portrait.texture.height, height);
        }
        if (artwork.texture != null) UpdateArtwork();
    }

    private void UpdateArtwork()
    {
        float time = Time.unscaledTime;
        float drift = Mathf.Sin(time * .20f) * ArtworkDrift;
        var crop = artworkCrop;
        crop.x += drift;
        artwork.uvRect = crop;
        if (cover == null) return;

        Shader.SetGlobalFloat(WindTime, time);
        // The portrait and its shadows follow the same horizontal camera offset as the path.
        var offset = new Vector2(-drift * artworkDriftScale, 0);
        portrait.rectTransform.anchoredPosition = offset;
        contactShadows.anchoredPosition = offset;
        if (castShadow != null) castShadow.rectTransform.anchoredPosition = offset;
    }

    private static void PositionArtwork(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private void SetDialog(bool open)
    {
        if (animating || dialog.gameObject.activeSelf == open) return;
        dialog.interactable = false;
        if (open)
        {
            contentGroup.interactable = false;
            contentGroup.blocksRaycasts = false;
            dialog.transform.SetAsLastSibling();
            dialog.alpha = 0;
            dialog.gameObject.SetActive(true);
        }
        StartCoroutine(AnimateDialog(open));
    }

    private IEnumerator AnimateDialog(bool open)
    {
        animating = true;
        const float duration = .20f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / duration);
            float opacity = open ? t : 1 - t;
            dialog.alpha = opacity;
            dialogPanel.localScale = Vector3.one * Mathf.Lerp(.96f, 1, opacity);
            yield return null;
        }
        dialog.alpha = open ? 1 : 0;
        dialogPanel.localScale = Vector3.one;
        dialog.interactable = open;
        if (!open) ResetDialog();
        Focus(open ? cancelButton : newButton);
        animating = false;
    }

    private IEnumerator FocusFirst(Button button)
    {
        while (ScreenTransition.IsBusy || !button.IsInteractable()) yield return null;
        if (!dialog.gameObject.activeSelf) Focus(button);
    }

    private static void Focus(Button button)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void ResetDialog()
    {
        if (dialog == null) return;
        dialog.gameObject.SetActive(false);
        if (contentGroup != null)
        {
            contentGroup.interactable = true;
            contentGroup.blocksRaycasts = true;
        }
        animating = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ResetDialog();
    }

    private void OnDestroy()
    {
        if (shadeTexture != null) Destroy(shadeTexture);
        if (actionShadeTexture != null) Destroy(actionShadeTexture);
        if (contactShadowTexture != null) Destroy(contactShadowTexture);
        if (castShadowMaterial != null) Destroy(castShadowMaterial);
        if (portraitMaterial != null) Destroy(portraitMaterial);
    }

    private void Update()
    {
        if (artwork != null && artwork.texture != null)
            UpdateArtwork();
        if (dialog == null || !dialog.gameObject.activeSelf || ScreenTransition.IsBusy) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SetDialog(false);
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) SetDialog(false);
#endif
    }

    private static Button CloneButton(Button template, RectTransform parent, string name, string text, Action action)
    {
        var button = Instantiate(template, parent, false);
        button.name = name;
        MenuControls.Get<Text>(button.transform, "Label").text = text;
        button.gameObject.SetActive(true);
        return MenuControls.Bind(parent, name, () => action());
    }

    private void SetButtonStyle(Button button, bool highlighted)
    {
        button.targetGraphic.color = highlighted ? primary : PuzzleUI.Panel;
        MenuControls.Get<Text>(button.transform, "Label").color = highlighted ? primaryText : primary;
    }

    private void StyleTitleAction(Button button, bool highlighted)
    {
        var surface = button.GetComponent<Image>();
        var label = MenuControls.Get<Text>(button.transform, "Label");
        surface.color = Color.clear;
        surface.canvasRenderer.cullTransparentMesh = false;
        label.color = Ivory;
        SetTitleTextOutline(label);
        button.targetGraphic = label;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = new Color(1, .81f, .48f);
        colors.pressedColor = new Color(.91f, .73f, .54f, 1);
        colors.fadeDuration = .18f;
        button.colors = colors;
        label.fontStyle = highlighted ? FontStyle.Bold : FontStyle.Normal;
        label.fontSize = highlighted ? 23 : 21;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 13;
        label.resizeTextMaxSize = label.fontSize;
        Place(label.rectTransform, new Vector2(.04f, .03f), new Vector2(.96f, .96f));
    }

    private Button MakeButton(RectTransform parent, string name, string text, bool highlighted, Action action)
    {
        var rect = Panel(parent, name, Vector2.zero, Vector2.one, PuzzleUI.Panel, 11);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        var colors = button.colors;
        colors.highlightedColor = new Color(.93f, .97f, .97f);
        colors.selectedColor = new Color(.93f, .97f, .97f);
        colors.pressedColor = new Color(.83f, .89f, .89f);
        colors.fadeDuration = .14f;
        button.colors = colors;
        Label(rect, "Label", text, new Vector2(.05f, .05f), new Vector2(.95f, .95f), 19, true);
        SetButtonStyle(button, highlighted);
        MenuControls.Bind(parent, name, () => action());
        return button;
    }

    private Text Label(RectTransform parent, string name, string value, Vector2 min, Vector2 max, int size, bool bold)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Place(rect, min, max);
        var label = rect.GetComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = primary;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Color color, float radius)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Place(rect, min, max);
        var image = rect.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (radius > 0) rect.gameObject.AddComponent<SummerPanelEffect>().Radius = radius;
        return rect;
    }

    private void AddActionShade(Button button)
    {
        var shade = new GameObject("Action Shade", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        shade.transform.SetParent(button.transform, false);
        shade.transform.SetAsFirstSibling();
        shade.texture = actionShadeTexture;
        shade.raycastTarget = false;
        Place(shade.rectTransform, new Vector2(.5f, .20f), new Vector2(.5f, .79f));
    }

    private void PlaceAction(Button button, int index, int count)
    {
        var rect = (RectTransform)button.transform;
        Place(rect, new Vector2(index / (float)count, 0), new Vector2((index + 1f) / count, 1));
        rect.offsetMin = new Vector2(5, 0);
        rect.offsetMax = new Vector2(-5, 0);
        var shade = (RectTransform)rect.Find("Action Shade");
        shade.sizeDelta = new Vector2(Mathf.Clamp(card.sizeDelta.x / count - 18, 0, 185), 0);
    }

    private static void SetTitleTextOutline(Text label)
    {
        var outline = label.GetComponent<Outline>();
        if (outline == null) outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(DeepBlue.r, DeepBlue.g, DeepBlue.b, .78f);
        outline.effectDistance = new Vector2(1, -1);
    }

    private static void LinkActions(Button button, Button previous, Button next)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = previous,
            selectOnRight = next,
            selectOnUp = previous,
            selectOnDown = next
        };
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
