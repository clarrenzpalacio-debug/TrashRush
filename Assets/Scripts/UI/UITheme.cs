using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TrashRush.Audio;

namespace TrashRush.UI
{
    /// <summary>
    /// Shared look for all TrashRush UI: colors, rounded-corner sprites, HUD icons
    /// and small helpers. Every sprite is generated in code, so no image files or
    /// scene setup are needed.
    /// </summary>
    public static class UITheme
    {
        // ── Colors ──────────────────────────────────────────────────────
        public static readonly Color HudPill = new Color(0.04f, 0.07f, 0.11f, 0.62f);
        public static readonly Color CardColor = new Color(0.07f, 0.10f, 0.15f, 0.97f);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.62f);
        public static readonly Color GreenButton = new Color(0.22f, 0.70f, 0.34f, 1f);
        public static readonly Color BlueButton = new Color(0.20f, 0.52f, 0.92f, 1f);
        public static readonly Color GrayButton = new Color(0.40f, 0.45f, 0.54f, 1f);
        public static readonly Color PauseYellow = new Color(0.98f, 0.82f, 0.22f, 1f);

        public const float IconSize = 38f;
        public const float IconGap = 8f;

        private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        // ── Sprite cache (recreated automatically if Unity destroyed them) ──
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> roundedCache =
            new System.Collections.Generic.Dictionary<int, Sprite>();
        private static Sprite coinSprite;
        private static Sprite clockSprite;
        private static Sprite trashSprite;
        private static Sprite arrowSprite;
        private static Sprite ringSprite;
        private static Sprite softSprite;
        private static Sprite gradientSprite;
        private static Sprite cloudSprite;
        private static Sprite binSilhouette;
        private static Sprite bottleSilhouette;
        private static Sprite canSilhouette;
        private static Sprite vignetteSprite;
        private static Sprite starSprite;
        private static Sprite badgeSprite;
        private static Sprite bagSprite;
        private static Sprite puffSprite;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> hillsCache =
            new System.Collections.Generic.Dictionary<int, Sprite>();

        public static Font DefaultFont
        {
            get { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
        }

        // ── Rounded rectangle (9-sliced) ────────────────────────────────
        public static Sprite Rounded(int radius)
        {
            Sprite s;
            if (roundedCache.TryGetValue(radius, out s) && s != null) return s;

            int n = radius * 2 + 4;
            float half = n * 0.5f;
            float r = radius;
            s = Build(n, radius, delegate (float x, float y)
            {
                float px = Mathf.Abs(x - half) - (half - r);
                float py = Mathf.Abs(y - half) - (half - r);
                float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(px, py), 0f);
                float d = outside + inside - r;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            });
            roundedCache[radius] = s;
            return s;
        }

        // ── Icons ───────────────────────────────────────────────────────
        public static Sprite CoinIcon()
        {
            if (coinSprite == null) coinSprite = Build(64, 0, CoinPixel);
            return coinSprite;
        }

        public static Sprite ClockIcon()
        {
            if (clockSprite == null) clockSprite = Build(64, 0, ClockPixel);
            return clockSprite;
        }

        public static Sprite TrashIcon()
        {
            if (trashSprite == null) trashSprite = Build(64, 0, TrashPixel);
            return trashSprite;
        }

        // ── World effect sprites (trash markers and particles) ──────────
        /// <summary>Gold arrow pointing down, with a dark outline.</summary>
        public static Sprite MarkerArrowSprite()
        {
            if (arrowSprite == null) arrowSprite = Build(64, 0, ArrowPixel);
            return arrowSprite;
        }

        /// <summary>Thin soft ring (white, tinted by the renderer).</summary>
        public static Sprite RingSprite()
        {
            if (ringSprite == null) ringSprite = Build(64, 0, RingPixel);
            return ringSprite;
        }

        /// <summary>Soft round dot used as the particle texture.</summary>
        public static Sprite SoftCircleSprite()
        {
            if (softSprite == null) softSprite = Build(64, 0, SoftPixel);
            return softSprite;
        }

        /// <summary>A soft but clearly visible round puff (used for dust).</summary>
        public static Sprite PuffSprite()
        {
            if (puffSprite == null)
            {
                puffSprite = Build(64, 0, delegate (float x, float y)
                {
                    float d = Dist(x, y, 32f, 32f) / 31f;
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 2.2f));
                });
            }
            return puffSprite;
        }

        /// <summary>A tied-up trash sack (white, tinted by the Image). Used on the bag HUD.</summary>
        public static Sprite BagIconSprite()
        {
            if (bagSprite == null)
            {
                bagSprite = Build(64, 0, delegate (float x, float y)
                {
                    float bx = (x - 32f) / 22f;
                    float by = (y - 26f) / 20f;
                    bool body = bx * bx + by * by <= 1f;
                    bool neck = Mathf.Abs(x - 32f) <= 8f && y >= 42f && y <= 50f;
                    bool knot = Dist(x, y, 32f, 53f) <= 6f;
                    bool earLeft = Dist(x, y, 24f, 57f) <= 4.5f;
                    bool earRight = Dist(x, y, 40f, 57f) <= 4.5f;
                    return new Color(1f, 1f, 1f, (body || neck || knot || earLeft || earRight) ? 1f : 0f);
                });
            }
            return bagSprite;
        }

        /// <summary>Round green recycling badge with a white bin (used on the character's vest).</summary>
        public static Sprite BadgeSprite()
        {
            if (badgeSprite == null)
            {
                badgeSprite = Build(64, 0, delegate (float x, float y)
                {
                    float d = Dist(x, y, 32f, 32f);
                    if (d > 30f) return Clear;
                    if (d > 26f) return new Color(0.95f, 1f, 0.95f, 1f); // white ring

                    // white bin symbol in the middle (the bin shape, scaled down)
                    float bx = (x - 32f) / 0.62f + 32f;
                    float by = (y - 32f) / 0.62f + 32f;
                    if (TrashPixel(bx, by).a > 0.5f) return Color.white;

                    return new Color(0.20f, 0.68f, 0.32f, 1f);
                });
            }
            return badgeSprite;
        }

        /// <summary>Five-point star (white, tinted by the Image).</summary>
        public static Sprite StarSprite()
        {
            if (starSprite == null)
            {
                starSprite = Build(128, 0, delegate (float x, float y)
                {
                    float dx = x - 64f;
                    float dy = y - 64f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < 0.001f) return Color.white;

                    // Star with outer radius 60 and inner radius 24, one tip pointing up.
                    float angle = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    float sector = Mathf.PI * 2f / 5f;
                    float s2 = Mathf.Repeat(angle, sector);
                    if (s2 > sector * 0.5f) s2 = sector - s2; // mirror: 0 = a tip, half sector = a valley

                    const float outer = 60f;
                    const float inner = 24f;
                    float half = sector * 0.5f;
                    float vx = inner * Mathf.Cos(half);
                    float vy = inner * Mathf.Sin(half);
                    float ddx = vx - outer;
                    float ddy = vy;
                    float cross = Mathf.Cos(s2) * ddy - Mathf.Sin(s2) * ddx;
                    float edge = (outer * ddy) / Mathf.Max(0.0001f, cross);

                    return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f + (edge - dist)));
                });
            }
            return starSprite;
        }

        /// <summary>Soft dark edges (white, tinted and faded by the Image).</summary>
        public static Sprite VignetteSprite()
        {
            if (vignetteSprite == null)
            {
                vignetteSprite = Build(256, 0, delegate (float x, float y)
                {
                    float dx = (x - 128f) / 128f;
                    float dy = (y - 128f) / 128f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f; // 0 in the middle, 1 in the corners
                    return new Color(1f, 1f, 1f, Mathf.SmoothStep(0.45f, 1f, r) * 0.5f);
                });
            }
            return vignetteSprite;
        }

        // ── Main menu background sprites ────────────────────────────────
        /// <summary>Sky gradient: light near the bottom, deeper blue at the top.</summary>
        public static Sprite GradientSprite()
        {
            if (gradientSprite == null)
            {
                gradientSprite = Build(256, 0, delegate (float x, float y)
                {
                    float t = y / 256f;
                    Color horizon = new Color(0.80f, 0.93f, 0.95f, 1f);
                    Color mid = new Color(0.45f, 0.74f, 0.92f, 1f);
                    Color top = new Color(0.14f, 0.42f, 0.76f, 1f);
                    return t < 0.45f ? Color.Lerp(horizon, mid, t / 0.45f) : Color.Lerp(mid, top, (t - 0.45f) / 0.55f);
                });
            }
            return gradientSprite;
        }

        /// <summary>A fluffy cloud made of overlapping circles (white).</summary>
        public static Sprite CloudSprite()
        {
            if (cloudSprite == null)
            {
                cloudSprite = Build(128, 0, delegate (float x, float y)
                {
                    float best = 0f;
                    best = Mathf.Max(best, CircleAlpha(x, y, 34f, 58f, 20f));
                    best = Mathf.Max(best, CircleAlpha(x, y, 56f, 68f, 26f));
                    best = Mathf.Max(best, CircleAlpha(x, y, 82f, 60f, 22f));
                    best = Mathf.Max(best, CircleAlpha(x, y, 98f, 54f, 15f));
                    best = Mathf.Max(best, CircleAlpha(x, y, 20f, 52f, 13f));
                    if (y < 46f) best *= Mathf.Clamp01((y - 40f) / 6f); // flat bottom
                    return new Color(1f, 1f, 1f, best);
                });
            }
            return cloudSprite;
        }

        private static float CircleAlpha(float x, float y, float cx, float cy, float r)
        {
            return Mathf.Clamp01(0.5f - (Dist(x, y, cx, cy) - r));
        }

        /// <summary>Rolling hills silhouette (white). Different seeds give different shapes.</summary>
        public static Sprite HillsSprite(float seed)
        {
            int key = Mathf.RoundToInt(seed * 1000f);
            Sprite s;
            if (hillsCache.TryGetValue(key, out s) && s != null) return s;

            s = Build(256, 0, delegate (float x, float y)
            {
                float u = x / 256f;
                float h = 0.5f + 0.16f * Mathf.Sin(6.2832f * (u * 1.3f + seed))
                               + 0.09f * Mathf.Sin(6.2832f * (u * 2.9f + seed * 2.3f));
                float a = Mathf.Clamp01((h - y / 256f) * 256f + 0.5f);
                return new Color(1f, 1f, 1f, a);
            });
            hillsCache[key] = s;
            return s;
        }

        /// <summary>White silhouettes of a bin, a bottle and a can (tinted by the Image color).</summary>
        public static Sprite BinSilhouette()
        {
            if (binSilhouette == null)
            {
                binSilhouette = Build(64, 0, delegate (float x, float y)
                {
                    Color c = TrashPixel(x, y);
                    return new Color(1f, 1f, 1f, c.a);
                });
            }
            return binSilhouette;
        }

        public static Sprite BottleSilhouette()
        {
            if (bottleSilhouette == null)
            {
                bottleSilhouette = Build(64, 0, delegate (float x, float y)
                {
                    bool body = x >= 20f && x <= 44f && y >= 6f && y <= 38f;
                    bool shoulder = y > 38f && y <= 46f && Mathf.Abs(x - 32f) <= Mathf.Lerp(12f, 4f, (y - 38f) / 8f);
                    bool neck = x >= 28f && x <= 36f && y > 46f && y <= 54f;
                    bool cap = x >= 27f && x <= 37f && y > 54f && y <= 58f;
                    return new Color(1f, 1f, 1f, (body || shoulder || neck || cap) ? 1f : 0f);
                });
            }
            return bottleSilhouette;
        }

        public static Sprite CanSilhouette()
        {
            if (canSilhouette == null)
            {
                canSilhouette = Build(64, 0, delegate (float x, float y)
                {
                    bool body = x >= 19f && x <= 45f && y >= 8f && y <= 52f;
                    bool stripe = y >= 34f && y <= 38f;
                    return new Color(1f, 1f, 1f, (body && !stripe) ? 1f : 0f);
                });
            }
            return canSilhouette;
        }

        private static bool InArrow(float x, float y)
        {
            // head: triangle with the tip at the bottom; shaft: rectangle on top
            if (y >= 10f && y <= 36f) return Mathf.Abs(x - 32f) <= (y - 10f) / 26f * 18f;
            if (y > 36f && y <= 56f) return Mathf.Abs(x - 32f) <= 6f;
            return false;
        }

        private static Color ArrowPixel(float x, float y)
        {
            if (InArrow(x, y)) return new Color(1f, 0.85f, 0.2f, 1f);
            // outline: the same shape, scaled up 20% around the middle
            if (InArrow((x - 32f) / 1.2f + 32f, (y - 32f) / 1.2f + 32f)) return new Color(0.1f, 0.1f, 0.1f, 0.9f);
            return Clear;
        }

        private static Color RingPixel(float x, float y)
        {
            float t = Mathf.Abs(Dist(x, y, 32f, 32f) - 25f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(3.5f - t));
        }

        private static Color SoftPixel(float x, float y)
        {
            float a = Mathf.Clamp01(1f - Dist(x, y, 32f, 32f) / 31f);
            return new Color(1f, 1f, 1f, a * a);
        }

        private static Color CoinPixel(float x, float y)
        {
            float d = Dist(x, y, 32f, 32f);
            if (d > 30f) return Clear;
            if (d > 25f) return new Color(0.80f, 0.52f, 0.05f, 1f);

            Color face = new Color(1f, 0.83f, 0.17f, 1f);
            if (d > 12f && d < 16f) face = new Color(0.96f, 0.68f, 0.08f, 1f);
            if (Dist(x, y, 22f, 43f) < 6f) face = Color.Lerp(face, Color.white, 0.55f);
            return face;
        }

        private static Color ClockPixel(float x, float y)
        {
            float d = Dist(x, y, 32f, 32f);
            if (d > 30f) return Clear;
            if (d > 25f) return new Color(0.96f, 0.97f, 1f, 1f);

            Color white = Color.white;
            if (d < 3.5f) return white;
            if (SegDist(x, y, 32f, 32f, 32f, 49f) < 2.2f) return white;
            if (SegDist(x, y, 32f, 32f, 43f, 26f) < 2.2f) return white;

            // tick marks at 12, 3, 6, 9
            if (Mathf.Abs(x - 32f) < 1.6f && ((y > 51f && y < 55f) || (y > 9f && y < 13f))) return white;
            if (Mathf.Abs(y - 32f) < 1.6f && ((x > 51f && x < 55f) || (x > 9f && x < 13f))) return white;

            return new Color(0.22f, 0.58f, 0.98f, 1f);
        }

        private static Color TrashPixel(float x, float y)
        {
            Color green = new Color(0.45f, 0.90f, 0.50f, 1f);

            bool lid = x >= 13f && x <= 51f && y >= 46f && y <= 52f;
            bool handle = x >= 25f && x <= 39f && y > 52f && y <= 57f;
            bool body = y >= 8f && y < 46f && Mathf.Abs(x - 32f) <= 10f + (y - 8f) / 38f * 5f;

            if (body)
            {
                bool slot = y >= 14f && y <= 40f &&
                            (Mathf.Abs(x - 32f) < 1.3f || Mathf.Abs(x - 24.5f) < 1.3f || Mathf.Abs(x - 39.5f) < 1.3f);
                return slot ? Clear : green;
            }
            if (lid || handle) return green;
            return Clear;
        }

        private static float Dist(float x, float y, float cx, float cy)
        {
            float dx = x - cx;
            float dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax;
            float aby = by - ay;
            float t = ((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby);
            t = Mathf.Clamp01(t);
            return Dist(px, py, ax + abx * t, ay + aby * t);
        }

        // ── Texture builder (2x2 supersampling for smooth edges) ────────
        private static Sprite Build(int n, int border, Func<float, float, Color> shader)
        {
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Color c = shader(x + (sx + 0.5f) * 0.5f, y + (sy + 0.5f) * 0.5f);
                            r += c.r * c.a;
                            g += c.g * c.a;
                            b += c.b * c.a;
                            a += c.a;
                        }
                    }

                    if (a > 0.0001f)
                        px[y * n + x] = new Color(r / a, g / a, b / a, a * 0.25f);
                    else
                        px[y * n + x] = new Color(1f, 1f, 1f, 0f);
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        // ── UI building helpers ─────────────────────────────────────────
        public static Image MakeImage(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Text MakeText(Transform parent, string name, string content, int size, Color color, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = DefaultFont;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            AddTextEffects(t);
            return t;
        }

        public static Button MakeButton(Transform parent, string name, string label, Color color,
            Vector2 pos, Vector2 size, int fontSize, UnityAction onClick)
        {
            Image img = MakeImage(name, parent, color, Rounded(16));
            Center(img.rectTransform, pos, size);
            AddShadow(img, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -4f));

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(PlayClick);
            if (onClick != null) btn.onClick.AddListener(onClick);

            Text t = MakeText(img.transform, "Label", label, fontSize, Color.white, FontStyle.Bold);
            Stretch(t.rectTransform);

            img.gameObject.AddComponent<UIButtonFX>();
            return btn;
        }

        public static void PlayClick()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(AudioManager.SFXType.ButtonClick);
            }
        }

        /// <summary>Adds a soft shadow (small text) or outline (big text) so text stays readable.</summary>
        public static void AddTextEffects(Text t)
        {
            if (t == null) return;
            if (t.GetComponent<Shadow>() != null) return; // Outline is a Shadow too

            if (t.fontSize >= 28)
            {
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            else
            {
                Shadow s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.75f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        public static void AddShadow(Graphic g, Color color, Vector2 offset)
        {
            if (g == null || g.GetComponent<Shadow>() != null) return;
            Shadow s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = color;
            s.effectDistance = offset;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Center(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }
    }
}
