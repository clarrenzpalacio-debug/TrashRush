using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// A water surface for the fountain basin, with ripples that spread out from the middle and a
    /// gentle shimmer. (The fountain model is solid stone, so it has no water of its own.)
    /// </summary>
    public class FountainWater : MonoBehaviour
    {
        private const int RippleCount = 3;

        private Material waterMaterial;
        private Color baseColor;
        private SpriteRenderer[] ripples;
        private float maxScale = 5f;

        public static void Create(Transform parent, Vector3 center, float surfaceY, float radius, Mesh cylinderMesh, Shader standardShader)
        {
            GameObject root = new GameObject("Style_FountainWater");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(center.x, surfaceY, center.z);

            FountainWater water = root.AddComponent<FountainWater>();
            water.maxScale = radius / 0.25f; // the ring sprite has a radius of 0.25 m at scale 1

            // The water disc (a very flat cylinder).
            GameObject disc = new GameObject("Water");
            disc.transform.SetParent(root.transform, false);
            disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            disc.AddComponent<MeshFilter>().sharedMesh = cylinderMesh;

            Material m = new Material(standardShader);
            m.color = new Color(0.35f, 0.72f, 0.95f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.92f);

            MeshRenderer mr = disc.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            water.waterMaterial = m;
            water.baseColor = m.color;

            // Ripples: white rings lying flat on the water.
            water.ripples = new SpriteRenderer[RippleCount];
            for (int i = 0; i < RippleCount; i++)
            {
                GameObject ring = new GameObject("Ripple" + i);
                ring.transform.SetParent(root.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
                sr.sprite = UITheme.RingSprite();
                sr.sortingOrder = 2;
                water.ripples[i] = sr;
            }
        }

        private void Update()
        {
            float t = Time.time;

            if (waterMaterial != null)
            {
                float k = 1f + 0.08f * Mathf.Sin(t * 1.3f);
                waterMaterial.color = new Color(
                    Mathf.Clamp01(baseColor.r * k), Mathf.Clamp01(baseColor.g * k), Mathf.Clamp01(baseColor.b * k), 1f);
            }

            if (ripples == null) return;
            for (int i = 0; i < ripples.Length; i++)
            {
                if (ripples[i] == null) continue;

                float phase = Mathf.Repeat(t * 0.45f + i / (float)RippleCount, 1f); // 0 = just started, 1 = faded out
                ripples[i].transform.localScale = Vector3.one * Mathf.Lerp(0.5f, maxScale, phase);

                Color c = Color.white;
                c.a = (1f - phase) * 0.55f;
                ripples[i].color = c;
            }
        }
    }
}
