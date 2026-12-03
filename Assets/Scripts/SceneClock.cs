using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SceneClock : MaskableGraphic
{
    private static readonly int[] Segments = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };
    private static readonly Color Ink = new Color32(241, 222, 187, 255);
    private CanvasGroup panel;
    private Text dateLabel;
    private int startHour;
    private int endHour;
    private float roll;

    public static SceneClock Create(RectTransform parent)
    {
        var root = new GameObject("Scene Time", typeof(RectTransform), typeof(CanvasGroup));
        var rect = (RectTransform)root.transform;
        Place(rect, parent, new Vector2(.5f, .43f), new Vector2(.5f, .43f));

        var date = new GameObject("Date", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        Place(date.rectTransform, rect, new Vector2(0, .13f), new Vector2(.59f, .93f));
        date.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        date.fontStyle = FontStyle.Italic;
        date.color = new Color32(221, 207, 183, 255);
        date.alignment = TextAnchor.MiddleLeft;
        date.resizeTextForBestFit = true;
        date.resizeTextMinSize = 12;
        date.resizeTextMaxSize = 27;
        date.raycastTarget = false;

        var rule = new GameObject("Rule", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(rule.rectTransform, rect, Vector2.zero, Vector2.right);
        rule.rectTransform.sizeDelta = new Vector2(0, 1);
        rule.color = new Color32(209, 185, 143, 102);
        rule.raycastTarget = false;

        var clock = new GameObject("Digital Clock", typeof(RectTransform), typeof(SceneClock)).GetComponent<SceneClock>();
        Place(clock.rectTransform, rect, new Vector2(.61f, .13f), new Vector2(1f, .93f));
        clock.panel = root.GetComponent<CanvasGroup>();
        clock.dateLabel = date;
        clock.raycastTarget = false;
        root.SetActive(false);
        return clock;
    }

    public IEnumerator Play(string date, int hour)
    {
        dateLabel.text = date;
        endHour = Mathf.Clamp(hour, 0, 23);
        startHour = (endHour + 23) % 24;
        roll = 0;
        var rect = (RectTransform)panel.transform;
        var parent = (RectTransform)rect.parent;
        rect.sizeDelta = new Vector2(Mathf.Min(parent.rect.width * .79f, 480), 66);
        panel.alpha = 0;
        panel.gameObject.SetActive(true);
        SetVerticesDirty();
        yield return FadeText(1, .34f);
        yield return new WaitForSecondsRealtime(2.5f);
        const float duration = .32f;
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            roll = Mathf.SmoothStep(0, 1, time / duration);
            SetVerticesDirty();
            yield return null;
        }
        roll = 1;
        SetVerticesDirty();
        yield return new WaitForSecondsRealtime(.55f);
        yield return FadeText(0, .28f);
        panel.gameObject.SetActive(false);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        float height = Mathf.Min(bounds.height * .76f, bounds.width / 3.2f, 44);
        float width = height * .54f;
        float step = width * 1.24f;
        Vector2 center = new Vector2(bounds.xMax - step * 1.85f - width * .54f, bounds.center.y);
        DrawRoll(mesh, startHour / 10, endHour / 10, center - Vector2.right * step * 1.85f, height, width);
        DrawRoll(mesh, startHour % 10, endHour % 10, center - Vector2.right * step * .85f, height, width);
        DrawRoll(mesh, 5, 0, center + Vector2.right * step * .85f, height, width);
        DrawRoll(mesh, 9, 0, center + Vector2.right * step * 1.85f, height, width);
        Vector2 dot = Vector2.one * (height * .072f);
        Quad(mesh, new Rect(center + Vector2.up * height * .16f - dot * .5f, dot), Ink);
        Quad(mesh, new Rect(center + Vector2.down * height * .16f - dot * .5f, dot), Ink);
    }

    private void DrawRoll(VertexHelper mesh, int from, int to, Vector2 center, float height, float width)
    {
        if (from == to)
        {
            Digit(mesh, to, center, height, width, 1);
            return;
        }
        bool outgoing = roll < .5f;
        float opacity = Mathf.Abs(1 - 2 * roll);
        Vector2 offset = Vector2.up * ((outgoing ? -1 : 1) * height * .14f * (1 - opacity));
        Digit(mesh, outgoing ? from : to, center + offset, height, width, opacity);
    }

    private static void Digit(VertexHelper mesh, int digit, Vector2 center, float height, float width, float opacity)
    {
        float thickness = height * .10f;
        float reach = height * .46f;
        float span = width * .44f;
        int mask = Segments[digit];
        Bar(mesh, center, new Rect(-span, reach - thickness / 2, span * 2, thickness), mask, 0, opacity);
        Bar(mesh, center, new Rect(span - thickness / 2, thickness * .78f, thickness, reach - thickness * 1.5f), mask, 1, opacity);
        Bar(mesh, center, new Rect(span - thickness / 2, -reach + thickness * .72f, thickness, reach - thickness * 1.5f), mask, 2, opacity);
        Bar(mesh, center, new Rect(-span, -reach - thickness / 2, span * 2, thickness), mask, 3, opacity);
        Bar(mesh, center, new Rect(-span - thickness / 2, -reach + thickness * .72f, thickness, reach - thickness * 1.5f), mask, 4, opacity);
        Bar(mesh, center, new Rect(-span - thickness / 2, thickness * .78f, thickness, reach - thickness * 1.5f), mask, 5, opacity);
        Bar(mesh, center, new Rect(-span, -thickness / 2, span * 2, thickness), mask, 6, opacity);
    }

    private static void Bar(VertexHelper mesh, Vector2 offset, Rect rect, int mask, int segment, float opacity)
    {
        if ((mask & (1 << segment)) == 0) return;
        rect.position += offset;
        Color color = Ink;
        color.a = opacity;
        Quad(mesh, rect, color);
    }

    private static void Quad(VertexHelper mesh, Rect rect, Color color)
    {
        int vertex = mesh.currentVertCount;
        mesh.AddVert(rect.min, color, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMax), color, Vector2.zero);
        mesh.AddVert(rect.max, color, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMin), color, Vector2.zero);
        mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
        mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
    }

    private IEnumerator FadeText(float target, float duration)
    {
        float from = panel.alpha;
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            panel.alpha = Mathf.Lerp(from, target, Mathf.SmoothStep(0, 1, time / duration));
            yield return null;
        }
        panel.alpha = target;
    }

    private static void Place(RectTransform child, RectTransform parent, Vector2 min, Vector2 max)
    {
        child.SetParent(parent, false);
        child.anchorMin = min;
        child.anchorMax = max;
        child.offsetMin = child.offsetMax = Vector2.zero;
    }
}
