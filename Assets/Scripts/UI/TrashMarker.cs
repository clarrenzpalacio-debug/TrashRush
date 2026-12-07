using UnityEngine;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>
    /// A bobbing gold arrow and a pulsing ring on the ground, so trash is easy to
    /// spot from far away. It is added automatically to every TrashItem as a child
    /// object, so it disappears together with the item when the item is picked up.
    /// It uses one neutral color, so it does NOT reveal which bin the item belongs to.
    /// </summary>
    public class TrashMarker : MonoBehaviour
    {
        private TrashItem item;
        private SpriteRenderer arrow;
        private SpriteRenderer ring;
        private Transform arrowT;
        private Transform ringT;
        private Camera cam;
        private float phase;
        private Vector3 groundPosition;
        private bool groundFound;

        // Markers are fully visible within FullDistance and fade out completely by HideDistance,
        // so you still have to explore the park to find the far-away trash.
        private const float FullDistance = 14f;
        private const float HideDistance = 24f;

        public static void Attach(TrashItem target)
        {
            if (target == null) return;
            if (target.GetComponentInChildren<TrashMarker>(true) != null) return;

            GameObject go = new GameObject("TrashMarker");
            go.transform.SetParent(target.transform, false);
            TrashMarker marker = go.AddComponent<TrashMarker>();
            marker.item = target;
        }

        private void Awake()
        {
            phase = Random.value * 6.28f;

            GameObject a = new GameObject("Arrow");
            a.transform.SetParent(transform, false);
            arrowT = a.transform;
            arrow = a.AddComponent<SpriteRenderer>();
            arrow.sprite = UITheme.MarkerArrowSprite();
            arrow.sortingOrder = 5;

            GameObject r = new GameObject("Ring");
            r.transform.SetParent(transform, false);
            ringT = r.transform;
            ring = r.AddComponent<SpriteRenderer>();
            ring.sprite = UITheme.RingSprite();
            ring.color = new Color(1f, 0.88f, 0.3f, 0.8f);
            ring.sortingOrder = 4;
        }

        private void OnEnable()
        {
            groundFound = false; // the item may have been dropped somewhere new
        }

        private void LateUpdate()
        {
            if (item == null) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            bool show = !item.IsCollected && GameSettings.ShowTrashMarkers; // can be switched off in Settings
            arrow.enabled = show;
            ring.enabled = show;
            if (!show) return;

            Vector3 itemPos = item.transform.position;

            if (!groundFound)
            {
                groundPosition = FindGround(itemPos);
                groundFound = true;
            }

            float dist = Vector3.Distance(cam.transform.position, itemPos);

            // Too far away: hide (fade out between FullDistance and HideDistance).
            float range = 1f - Mathf.Clamp01((dist - FullDistance) / (HideDistance - FullDistance));
            bool inRange = range > 0.01f;
            arrow.enabled = inRange;
            ring.enabled = inRange;
            if (!inRange) return;

            // Bigger when far away, so it stays visible.
            float size = Mathf.Clamp(dist * 0.045f, 0.45f, 1.6f);

            float bob = Mathf.Sin(Time.time * 3f + phase) * 0.08f;
            arrowT.position = itemPos + Vector3.up * (0.5f + 0.25f * size + bob);
            arrowT.rotation = cam.transform.rotation; // always faces the camera
            arrowT.localScale = Vector3.one * size * 0.55f;

            // Fade the arrow a little when you are standing right next to the item.
            float near = Mathf.Clamp01((dist - 1.5f) / 3f);
            Color ac = Color.white;
            ac.a = Mathf.Lerp(0.35f, 1f, near) * range;
            arrow.color = ac;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f + phase);
            ringT.position = groundPosition;
            ringT.rotation = Quaternion.Euler(90f, 0f, 0f); // flat on the ground
            ringT.localScale = Vector3.one * Mathf.Lerp(1.3f, 1.7f, pulse);
            Color rc = ring.color;
            rc.a = Mathf.Lerp(0.5f, 0.95f, pulse) * range;
            ring.color = rc;
        }

        private Vector3 FindGround(Vector3 itemPos)
        {
            Vector3 origin = itemPos + Vector3.up * 1f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);

            float best = float.MaxValue;
            Vector3 point = itemPos;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.IsChildOf(item.transform)) continue; // ignore the item itself
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    point = hits[i].point;
                    found = true;
                }
            }

            return found ? point + Vector3.up * 0.03f : itemPos;
        }
    }
}
