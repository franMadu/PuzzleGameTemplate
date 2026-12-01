using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class SummerNavigationEffect : BaseMeshEffect, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private bool navigationBar;
    [SerializeField] private MenuIcon section;
    [SerializeField] private bool selected;
    private bool hovered, focused, pressed;
    public bool NavigationBar { get => navigationBar; set { navigationBar = value; graphic.SetVerticesDirty(); } }
    public void Configure(MenuIcon value) { section = value; SetSelected(false); }
    public void SetSelected(bool value)
    {
        selected = value;
        var label = transform.Find("Label");
        if (label != null) label.GetComponent<Text>().color = selected ? Accent(section) : new Color32(104, 89, 92, 255);
        graphic.SetVerticesDirty();
    }
    public static Color Accent(MenuIcon icon)
    {
        switch (icon)
        {
            case MenuIcon.Chapters: return new Color32(84, 129, 114, 255);
            case MenuIcon.Gallery: return new Color32(131, 94, 129, 255);
            case MenuIcon.Challenges: return new Color32(153, 112, 58, 255);
            case MenuIcon.Shop: return new Color32(173, 99, 88, 255);
            default: return new Color32(74, 120, 127, 255);
        }
    }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        Rect r = graphic.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        Color C(byte red, byte green, byte blue, byte alpha = 255) => (Color)new Color32(red, green, blue, alpha) * graphic.color;
        void Panel(Rect bounds, Color low, Color high, float radius = 14) => SummerPanelEffect.Rounded(mesh, bounds, radius, low, high);
        if (navigationBar)
        {
            var bar = r; bar.height -= 18;
            Panel(bar, C(245, 235, 217, 240), C(255, 249, 235, 240), 18);
            var edge = new Rect(r.xMin + 18, bar.yMax - 1, r.width - 36, 1);
            Panel(edge, C(255, 255, 247, 210), C(255, 255, 247, 210), 0);
            return;
        }
        bool interactive = GetComponent<Button>().IsInteractable();
        bool active = interactive && (hovered || focused);
        float rise = selected ? 9 : active ? 5 : 0;
        float depression = pressed && interactive ? 3 : 0;
        var tab = new Rect(r.xMin + 3, r.yMin + 5 - depression, r.width - 6, r.height - 26 + rise);
        var shadow = tab; shadow.y -= 3;
        Panel(shadow, C(66, 47, 52, selected ? (byte)30 : (byte)12), C(66, 47, 52, 0));
        Panel(tab, selected ? C(255, 247, 227) : C(247, 238, 222, active ? (byte)255 : (byte)170), C(255, 252, 242));
        var line = new Rect(tab.center.x - Mathf.Min(40, tab.width * .19f), tab.yMin + 2,
            Mathf.Min(80, tab.width * .38f), selected ? 3 : 1);
        Color accent = Accent(section); accent.a = selected ? 1 : .16f;
        Panel(line, accent * graphic.color, accent * graphic.color, 1.5f);
    }
    private void Dirty() { if (graphic != null) graphic.SetVerticesDirty(); }
    public void OnPointerEnter(PointerEventData data) { hovered = true; Dirty(); }
    public void OnPointerExit(PointerEventData data) { hovered = pressed = false; Dirty(); }
    public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) pressed = true; Dirty(); }
    public void OnPointerUp(PointerEventData data) { pressed = false; Dirty(); }
    public void OnSelect(BaseEventData data) { focused = true; Dirty(); }
    public void OnDeselect(BaseEventData data) { focused = pressed = false; Dirty(); }
    protected override void OnDisable() { hovered = focused = pressed = false; base.OnDisable(); }
}
