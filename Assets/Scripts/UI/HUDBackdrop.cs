using UnityEngine;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// A rounded dark "pill" drawn behind one or more HUD texts, with an optional icon.
    /// It follows the texts every frame (size and position), so it keeps working when
    /// another script changes the text. It never changes UIManager.
    /// </summary>
    public class HUDBackdrop : MonoBehaviour
    {
        public Text[] texts;
        public RectTransform[] rects;
        public string[] stripPrefixes;
        public bool hideWhenEmpty;
        public bool iconAtTop;

        public Vector2 padding = new Vector2(16f, 8f);

        private Image image;
        private RectTransform rt;
        private RectTransform iconRt;
        private Image iconImage;
        private Canvas rootCanvas;
        private readonly Vector3[] corners = new Vector3[4];

        public static HUDBackdrop Create(Transform canvasRoot, string name, Text[] texts, RectTransform[] rects,
            Sprite icon, bool iconAtTop, bool hideWhenEmpty, string[] stripPrefixes)
        {
            Image img = UITheme.MakeImage(name, canvasRoot, UITheme.HudPill, UITheme.Rounded(14));
            img.raycastTarget = false;
            img.transform.SetAsFirstSibling(); // behind all other HUD elements

            RectTransform rect = img.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            UITheme.AddShadow(img, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -3f));

            HUDBackdrop b = img.gameObject.AddComponent<HUDBackdrop>();
            b.texts = texts;
            b.rects = rects;
            b.stripPrefixes = stripPrefixes;
            b.hideWhenEmpty = hideWhenEmpty;
            b.iconAtTop = iconAtTop;

            if (icon != null)
            {
                Image ic = UITheme.MakeImage("Icon", img.transform, Color.white, null);
                ic.sprite = icon;
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                RectTransform irt = ic.rectTransform;
                irt.anchorMin = new Vector2(0.5f, 0.5f);
                irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(UITheme.IconSize, UITheme.IconSize);
                b.iconRt = irt;
                b.iconImage = ic;
            }

            return b;
        }

        private void Awake()
        {
            image = GetComponent<Image>();
            rt = GetComponent<RectTransform>();
            Canvas c = GetComponentInParent<Canvas>();
            rootCanvas = c != null ? c.rootCanvas : null;
        }

        private void LateUpdate()
        {
            if (texts == null || rootCanvas == null) return;

            // Remove prefixes such as "TIME: " (the icon says it instead).
            if (stripPrefixes != null)
            {
                for (int i = 0; i < texts.Length; i++)
                {
                    Text t = texts[i];
                    if (t == null || string.IsNullOrEmpty(t.text)) continue;
                    for (int p = 0; p < stripPrefixes.Length; p++)
                    {
                        if (t.text.StartsWith(stripPrefixes[p]))
                        {
                            t.text = t.text.Substring(stripPrefixes[p].Length);
                            break;
                        }
                    }
                }
            }

            bool any = false;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, 0f);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, 0f);

            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (hideWhenEmpty && string.IsNullOrEmpty(t.text)) continue;
                ExpandWithText(t, ref min, ref max);
                any = true;
            }

            if (rects != null)
            {
                for (int i = 0; i < rects.Length; i++)
                {
                    RectTransform r = rects[i];
                    if (r == null || !r.gameObject.activeInHierarchy) continue;
                    r.GetWorldCorners(corners);
                    for (int c = 0; c < 4; c++)
                    {
                        min = Vector3.Min(min, corners[c]);
                        max = Vector3.Max(max, corners[c]);
                    }
                    any = true;
                }
            }

            image.enabled = any;
            if (iconImage != null) iconImage.enabled = any;
            if (!any) return;

            float s = rootCanvas.transform.lossyScale.x;
            if (s <= 0.0001f) s = 1f;

            float padL = padding.x + (iconRt != null ? UITheme.IconSize + UITheme.IconGap : 0f);
            float padR = padding.x;
            float padY = padding.y;

            float left = min.x - padL * s;
            float right = max.x + padR * s;
            float bottom = min.y - padY * s;
            float top = max.y + padY * s;

            rt.sizeDelta = new Vector2((right - left) / s, (top - bottom) / s);
            rt.position = new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, rt.position.z);

            if (iconRt != null)
            {
                float ix = left + (padding.x + UITheme.IconSize * 0.5f) * s;
                float iy = iconAtTop
                    ? top - (padY + UITheme.IconSize * 0.5f + 2f) * s
                    : (bottom + top) * 0.5f;
                iconRt.position = new Vector3(ix, iy, rt.position.z);
            }
        }

        /// <summary>Adds the area the text content really covers (not its whole rectangle).</summary>
        private static void ExpandWithText(Text t, ref Vector3 min, ref Vector3 max)
        {
            RectTransform tr = t.rectTransform;
            Rect r = tr.rect;

            float w = t.preferredWidth;
            if (t.horizontalOverflow == HorizontalWrapMode.Wrap) w = Mathf.Min(w, r.width);
            float h = t.preferredHeight;

            TextAnchor a = t.alignment;
            bool left = a == TextAnchor.UpperLeft || a == TextAnchor.MiddleLeft || a == TextAnchor.LowerLeft;
            bool right = a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight;
            bool upper = a == TextAnchor.UpperLeft || a == TextAnchor.UpperCenter || a == TextAnchor.UpperRight;
            bool lower = a == TextAnchor.LowerLeft || a == TextAnchor.LowerCenter || a == TextAnchor.LowerRight;

            float xMin, xMax, yMin, yMax;
            if (left) { xMin = r.xMin; xMax = r.xMin + w; }
            else if (right) { xMax = r.xMax; xMin = r.xMax - w; }
            else { xMin = r.center.x - w * 0.5f; xMax = r.center.x + w * 0.5f; }

            if (upper) { yMax = r.yMax; yMin = r.yMax - h; }
            else if (lower) { yMin = r.yMin; yMax = r.yMin + h; }
            else { yMin = r.center.y - h * 0.5f; yMax = r.center.y + h * 0.5f; }

            Vector3 p0 = tr.TransformPoint(new Vector3(xMin, yMin, 0f));
            Vector3 p1 = tr.TransformPoint(new Vector3(xMax, yMax, 0f));

            min = Vector3.Min(min, Vector3.Min(p0, p1));
            max = Vector3.Max(max, Vector3.Max(p0, p1));
        }
    }
}
