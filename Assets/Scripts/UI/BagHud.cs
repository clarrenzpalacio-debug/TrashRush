using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Inventory;

namespace TrashRush.UI
{
    /// <summary>
    /// The bag panel in the bottom-left corner. It replaces the plain "BAG: Metal x1" text with:
    ///   - a sack icon, the title and the count ("3 / 10", red when the bag is full)
    ///   - a capacity bar filled with the colors of the trash you carry
    ///     (yellow = Plastic, blue = Paper, red = Metal, green = Organic)
    ///   - the number of items of each type
    ///   - the stamina bar (the existing one, moved into this panel)
    /// It only reads the bag, so nothing in the game changes.
    /// </summary>
    public class BagHud : MonoBehaviour
    {
        private const float CardWidth = 430f;
        private const float CardHeight = 180f;
        private const float TrackWidth = 390f;

        private static readonly TrashCategory[] Categories =
        {
            TrashCategory.Plastic, TrashCategory.Paper, TrashCategory.Metal, TrashCategory.Organic
        };

        private static readonly string[] CategoryNames = { "Plastic", "Paper", "Metal", "Organic" };

        private static readonly Color[] CategoryColors =
        {
            new Color(0.98f, 0.80f, 0.15f), // plastic: yellow
            new Color(0.25f, 0.55f, 0.95f), // paper: blue
            new Color(0.90f, 0.28f, 0.25f), // metal: red
            new Color(0.30f, 0.78f, 0.40f)  // organic: green
        };

        private readonly Image[] segments = new Image[4];
        private readonly Text[] chipTexts = new Text[4];
        private readonly float[] shown = new float[4];

        private Text countText;
        private Text carriedText;
        private TrashBagInventory bag;
        private float nextFind;

        public static BagHud Create(Transform canvasRoot, Text carriedText, RectTransform staminaRt)
        {
            Image card = UITheme.MakeImage("BagHud", canvasRoot, UITheme.HudPill, UITheme.Rounded(18));
            card.raycastTarget = false;
            card.transform.SetAsFirstSibling(); // behind the other HUD elements
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -3f));

            RectTransform rt = card.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(30f, 30f);
            rt.sizeDelta = new Vector2(CardWidth, CardHeight);

            BagHud hud = card.gameObject.AddComponent<BagHud>();
            hud.carriedText = carriedText;
            hud.Build(card.transform);

            // The old "BAG: ..." text is replaced by this panel.
            if (carriedText != null) carriedText.enabled = false;

            // Move the existing stamina bar into the panel.
            if (staminaRt != null)
            {
                staminaRt.anchorMin = Vector2.zero;
                staminaRt.anchorMax = Vector2.zero;
                staminaRt.pivot = new Vector2(0f, 0.5f);
                staminaRt.anchoredPosition = new Vector2(30f + 112f, 30f + 30f);
                staminaRt.sizeDelta = new Vector2(278f, 16f);
            }

            return hud;
        }

        private void Build(Transform card)
        {
            // Icon, title and count
            Image icon = UITheme.MakeImage("Icon", card, new Color(1f, 0.82f, 0.2f), null);
            icon.sprite = UITheme.BagIconSprite();
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(34f, 148f), new Vector2(44f, 44f), new Vector2(0.5f, 0.5f));

            Text title = UITheme.MakeText(card, "Title", "BAG", 26, new Color(1f, 0.82f, 0.2f), FontStyle.Bold);
            title.alignment = TextAnchor.MiddleLeft;
            Place(title.rectTransform, new Vector2(62f, 148f), new Vector2(120f, 36f), new Vector2(0f, 0.5f));

            countText = UITheme.MakeText(card, "Count", "0 / 10", 32, Color.white, FontStyle.Bold);
            countText.alignment = TextAnchor.MiddleRight;
            Place(countText.rectTransform, new Vector2(410f, 148f), new Vector2(220f, 40f), new Vector2(1f, 0.5f));

            // Capacity bar (a rounded track; the colored parts are cut to its shape by a mask)
            Image track = UITheme.MakeImage("Track", card, new Color(0.14f, 0.18f, 0.24f, 1f), UITheme.Rounded(13));
            track.raycastTarget = false;
            Place(track.rectTransform, new Vector2(20f, 106f), new Vector2(TrackWidth, 26f), new Vector2(0f, 0.5f));
            track.gameObject.AddComponent<Mask>();

            for (int i = 0; i < segments.Length; i++)
            {
                Image seg = UITheme.MakeImage("Segment" + i, track.transform, CategoryColors[i], null);
                seg.raycastTarget = false;
                Place(seg.rectTransform, Vector2.zero, new Vector2(0f, 26f), new Vector2(0f, 0.5f));
                segments[i] = seg;
            }

            // One chip per trash type: a colored dot and the number of items
            for (int i = 0; i < Categories.Length; i++)
            {
                float x = 20f + i * 98f;

                Image dot = UITheme.MakeImage("Dot" + i, card, CategoryColors[i], UITheme.Rounded(7));
                dot.raycastTarget = false;
                Place(dot.rectTransform, new Vector2(x + 7f, 66f), new Vector2(14f, 14f), new Vector2(0.5f, 0.5f));

                Text t = UITheme.MakeText(card, "Chip" + i, CategoryNames[i] + " 0", 16, new Color(0.85f, 0.88f, 0.92f), FontStyle.Bold);
                t.alignment = TextAnchor.MiddleLeft;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(t.rectTransform, new Vector2(x + 18f, 66f), new Vector2(78f, 24f), new Vector2(0f, 0.5f));
                chipTexts[i] = t;
            }

            // Stamina label (the bar itself is the existing stamina bar, moved into this panel)
            Text stamina = UITheme.MakeText(card, "StaminaLabel", "STAMINA", 16, new Color(0.65f, 0.70f, 0.78f), FontStyle.Bold);
            stamina.alignment = TextAnchor.MiddleLeft;
            Place(stamina.rectTransform, new Vector2(20f, 30f), new Vector2(92f, 24f), new Vector2(0f, 0.5f));
        }

        private void Update()
        {
            // Keep the old text hidden.
            if (carriedText != null && carriedText.enabled) carriedText.enabled = false;

            if (bag == null && Time.unscaledTime >= nextFind)
            {
                nextFind = Time.unscaledTime + 0.5f;
                bag = FindObjectOfType<TrashBagInventory>();
            }

            int capacity = bag != null ? Mathf.Max(1, bag.Capacity) : 10;
            int total = bag != null ? bag.ItemCount : 0;

            float dt = Time.unscaledDeltaTime;
            float x = 0f;
            for (int i = 0; i < segments.Length; i++)
            {
                int count = bag != null ? bag.CountByCategory(Categories[i]) : 0;
                shown[i] = Mathf.MoveTowards(shown[i], count, dt * 12f);

                float width = TrackWidth * Mathf.Clamp01(shown[i] / capacity);
                RectTransform rt = segments[i].rectTransform;
                rt.anchoredPosition = new Vector2(x, 0f);
                rt.sizeDelta = new Vector2(width, 26f);
                x += width;

                chipTexts[i].text = CategoryNames[i] + " " + count;
            }

            bool full = total >= capacity;
            countText.text = full ? "FULL  " + total + " / " + capacity : total + " / " + capacity;
            countText.color = full ? new Color(1f, 0.45f, 0.40f) : Color.white;
        }

        private static void Place(RectTransform rt, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
