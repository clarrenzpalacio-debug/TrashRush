using UnityEngine;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// A short text (like "+10") that pops up, rises and fades away.
    /// Positions are in screen pixels. Uses unscaled time, so it also works while paused.
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        private Text text;
        private RectTransform rt;
        private Vector3 startPosition;
        private Color baseColor;
        private float delay;
        private float rise;
        private float duration = 1.1f;
        private float age;

        public static FloatingText Spawn(Transform parent, Vector3 screenPosition, string content,
            Color color, int fontSize, float delay, float rise)
        {
            Text t = UITheme.MakeText(parent, "FloatingText", content, fontSize, color, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform r = t.rectTransform;
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(500f, 100f);
            r.position = screenPosition;

            FloatingText f = t.gameObject.AddComponent<FloatingText>();
            f.text = t;
            f.rt = r;
            f.startPosition = screenPosition;
            f.baseColor = color;
            f.delay = delay;
            f.rise = rise;
            t.enabled = delay <= 0f;
            return f;
        }

        private void Update()
        {
            if (text == null) return;

            age += Time.unscaledDeltaTime;
            if (age < delay)
            {
                text.enabled = false;
                return;
            }
            text.enabled = true;

            float k = (age - delay) / duration;
            if (k >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Rise (fast at first, then slower)
            float ease = 1f - (1f - k) * (1f - k);
            float pixels = rise * (Screen.height / 1080f) * ease;
            rt.position = startPosition + new Vector3(0f, pixels, 0f);

            // Pop in, then settle
            float scale;
            if (k < 0.15f) scale = Mathf.Lerp(0.5f, 1.25f, k / 0.15f);
            else if (k < 0.3f) scale = Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.15f);
            else scale = 1f;
            rt.localScale = new Vector3(scale, scale, 1f);

            // Fade out during the last 40%
            float alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            Color c = baseColor;
            c.a = alpha;
            text.color = c;
        }
    }
}
