using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Makes a UI element "bump" (grow and shrink back) for a moment.
    /// Used for the score and coin panels when the value goes up.
    /// </summary>
    public class UIPunch : MonoBehaviour
    {
        private const float Duration = 0.35f;

        private Vector3 baseScale = Vector3.one;
        private float strength;
        private float t = 1f;

        public static void PunchOn(Transform target, float strength)
        {
            if (target == null) return;

            UIPunch p = target.GetComponent<UIPunch>();
            if (p == null) p = target.gameObject.AddComponent<UIPunch>();
            p.Punch(strength);
        }

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        public void Punch(float amount)
        {
            strength = amount;
            t = 0f;
        }

        private void OnDisable()
        {
            t = 1f;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            if (t >= 1f) return;

            t += Time.unscaledDeltaTime / Duration;
            float k = Mathf.Clamp01(t);
            transform.localScale = baseScale * (1f + Mathf.Sin(k * Mathf.PI) * strength);

            if (k >= 1f) transform.localScale = baseScale;
        }
    }
}
