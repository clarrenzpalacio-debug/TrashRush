using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// Animated main menu background: sky gradient, sun, drifting clouds, rolling hills and
    /// bins / bottles / cans floating up. Everything is drawn in code on its own canvas that
    /// sits behind the menu, so no scene setup is needed.
    /// </summary>
    public class MenuBackdrop : MonoBehaviour
    {
        private class Floater
        {
            public RectTransform rt;
            public float speed;
            public float swayAmount;
            public float swaySpeed;
            public float phase;
            public float baseX;
        }

        private class Cloud
        {
            public RectTransform rt;
            public float speed;
        }

        private RectTransform canvasRt;
        private readonly List<Floater> floaters = new List<Floater>();
        private readonly List<Cloud> clouds = new List<Cloud>();
        private Transform title;
        private float nextTitleFind;
        private float width = 1920f;
        private float height = 1080f;

        public static void Ensure()
        {
            if (FindObjectOfType<MenuBackdrop>() != null) return;

            GameObject go = new GameObject("MenuBackdrop");
            go.AddComponent<MenuBackdrop>();
        }

        private void Awake()
        {
            GameObject cgo = new GameObject("MenuBackdropCanvas");
            cgo.transform.SetParent(transform, false);

            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -50; // behind the menu

            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasRt = cgo.GetComponent<RectTransform>();
            Transform root = cgo.transform;

            // Sky
            Image sky = AddImage(root, "Sky", UITheme.GradientSprite(), Color.white);
            UITheme.Stretch(sky.rectTransform);

            // Sun
            Image glow = AddImage(root, "SunGlow", UITheme.SoftCircleSprite(), new Color(1f, 0.95f, 0.7f, 0.55f));
            PlaceAnchored(glow.rectTransform, new Vector2(0.82f, 0.78f), new Vector2(640f, 640f));
            Image sun = AddImage(root, "Sun", UITheme.SoftCircleSprite(), new Color(1f, 0.98f, 0.85f, 1f));
            PlaceAnchored(sun.rectTransform, new Vector2(0.82f, 0.78f), new Vector2(210f, 210f));

            // Clouds (drift to the right)
            for (int i = 0; i < 7; i++)
            {
                Image cl = AddImage(root, "Cloud" + i, UITheme.CloudSprite(), new Color(1f, 1f, 1f, Random.Range(0.55f, 0.9f)));
                RectTransform rt = cl.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                float size = Random.Range(320f, 520f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(Random.Range(0f, width), height * Random.Range(0.52f, 0.92f));

                Cloud cloud = new Cloud();
                cloud.rt = rt;
                cloud.speed = Random.Range(8f, 24f);
                clouds.Add(cloud);
            }

            // Far hills
            Image hillsBack = AddImage(root, "HillsBack", UITheme.HillsSprite(0.15f), new Color(0.36f, 0.66f, 0.46f, 1f));
            StretchBottom(hillsBack.rectTransform, 0.50f);

            // Floating recycling items (behind the front hills)
            Color[] tints =
            {
                new Color(0.25f, 0.55f, 0.95f, 0.6f), // blue
                new Color(0.98f, 0.80f, 0.15f, 0.6f), // yellow
                new Color(0.90f, 0.28f, 0.25f, 0.6f), // red
                new Color(0.30f, 0.78f, 0.40f, 0.6f)  // green
            };
            Sprite[] shapes = { UITheme.BinSilhouette(), UITheme.BottleSilhouette(), UITheme.CanSilhouette() };

            for (int i = 0; i < 14; i++)
            {
                Image img = AddImage(root, "Floater" + i, shapes[i % shapes.Length], tints[i % tints.Length]);
                RectTransform rt = img.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                float size = Random.Range(60f, 110f);
                rt.sizeDelta = new Vector2(size, size);

                Floater f = new Floater();
                f.rt = rt;
                f.speed = Random.Range(22f, 52f);
                f.swayAmount = Random.Range(12f, 40f);
                f.swaySpeed = Random.Range(0.6f, 1.4f);
                f.phase = Random.Range(0f, 6.28f);
                f.baseX = Random.Range(0.04f, 0.96f) * width;
                rt.anchoredPosition = new Vector2(f.baseX, Random.Range(0f, height));
                floaters.Add(f);
            }

            // Near hills (in front)
            Image hillsFront = AddImage(root, "HillsFront", UITheme.HillsSprite(0.62f), new Color(0.20f, 0.48f, 0.30f, 1f));
            StretchBottom(hillsFront.rectTransform, 0.30f);
        }

        private void Update()
        {
            if (canvasRt != null && canvasRt.rect.width > 1f)
            {
                width = canvasRt.rect.width;
                height = canvasRt.rect.height;
            }

            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            for (int i = 0; i < clouds.Count; i++)
            {
                Cloud c = clouds[i];
                Vector2 p = c.rt.anchoredPosition;
                p.x += c.speed * dt;
                if (p.x > width + 300f) p.x = -300f;
                c.rt.anchoredPosition = p;
            }

            for (int i = 0; i < floaters.Count; i++)
            {
                Floater f = floaters[i];
                float y = f.rt.anchoredPosition.y + f.speed * dt;
                if (y > height + 110f)
                {
                    y = -110f;
                    f.baseX = Random.Range(0.04f, 0.96f) * width;
                }

                f.rt.anchoredPosition = new Vector2(f.baseX + Mathf.Sin(t * f.swaySpeed + f.phase) * f.swayAmount, y);
                f.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f + f.phase) * 22f);
            }

            // Gentle pulse on the game title.
            if (title == null && t >= nextTitleFind)
            {
                nextTitleFind = t + 0.5f;
                GameObject panel = GameObject.Find("MainMenuPanel");
                if (panel != null) title = panel.transform.Find("TitleText");
            }
            if (title != null)
            {
                float s = 1f + 0.03f * Mathf.Sin(t * 1.8f);
                title.localScale = new Vector3(s, s, 1f);
            }
        }

        // ── Helpers ─────────────────────────────────────────────────────
        private static Image AddImage(Transform parent, string name, Sprite sprite, Color color)
        {
            Image img = UITheme.MakeImage(name, parent, color, null);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private static void PlaceAnchored(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        private static void StretchBottom(RectTransform rt, float heightFraction)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, heightFraction);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
