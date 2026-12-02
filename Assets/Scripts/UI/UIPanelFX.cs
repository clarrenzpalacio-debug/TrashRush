using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Fades a panel in (and gently pops it up) every time it is shown.
    /// Uses unscaled time, so it works while the game is paused.
    /// </summary>
    public class UIPanelFX : MonoBehaviour
    {
        public bool fadeOnly = false;
        public float duration = 0.18f;

        private CanvasGroup group;
        private Vector3 baseScale = Vector3.one;
        private float t;
        private bool running;

        public static UIPanelFX Attach(GameObject go, bool fadeOnly)
        {
            UIPanelFX fx = go.GetComponent<UIPanelFX>();
            if (fx == null)
            {
                fx = go.AddComponent<UIPanelFX>();
                fx.fadeOnly = fadeOnly;
                if (fadeOnly && fx.gameObject.activeInHierarchy) fx.transform.localScale = fx.baseScale;
            }
            return fx;
        }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            t = 0f;
            running = true;
            if (group != null) group.alpha = 0f;
            if (!fadeOnly) transform.localScale = baseScale * 0.92f;
        }

        private void OnDisable()
        {
            running = false;
            if (group != null) group.alpha = 1f;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            if (!running) return;

            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float e = 1f - (1f - k) * (1f - k); // ease out

            group.alpha = e;
            transform.localScale = fadeOnly ? baseScale : baseScale * Mathf.Lerp(0.92f, 1f, e);

            if (k >= 1f)
            {
                running = false;
                group.alpha = 1f;
                transform.localScale = baseScale;
            }
        }
    }
}
