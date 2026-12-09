using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>Creates the ParkAtmosphere automatically every time the game scene loads.</summary>
    public static class ParkAtmosphereBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Create(scene);
        }

        private static void Create(Scene scene)
        {
            // Only in the game scene.
            if (Object.FindObjectOfType<GameManager>() == null) return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == "ParkAtmosphere") return; // already there
            }

            GameObject go = new GameObject("ParkAtmosphere");
            go.AddComponent<ParkAtmosphere>();
        }
    }

    /// <summary>
    /// Makes the park look better, from the outside (no scene or material files are edited):
    ///  - a sky look picked at random each game (see SkyPresets), with hazy horizon, fitting light and drifting clouds
    ///  - grass texture on the ground and many small grass tufts
    ///  - soft dark vignette on the screen edges
    ///  - shimmering pond
    /// Tuning numbers are the constants at the top of this class.
    /// </summary>
    public class ParkAtmosphere : MonoBehaviour
    {
        // ── Tuning ──────────────────────────────────────────────────────
        private const float GroundTiling = 6f;      // how many times the grass texture repeats
        private const int TuftsPerLayer = 480;       // 3 layers => about 1440 tufts
        private const float TuftArea = 30f;          // tufts are placed within +/- this many meters
        private const float VignetteStrength = 0.9f; // 0 = off, 1 = full

        private static Texture2D grassTexture;

        private SkyPreset preset;
        private Material pondMaterial;
        private Color pondBaseColor;

        private void Awake()
        {
            // Trash must be in its final place before grass is planted around it.
            TrashSpawnRandomizer.RunIfNeeded();

            // A different sky every game: sunny, golden hour, soft morning or bright overcast.
            preset = SkyPresets.Pick();

            ApplySkyAndFog();
            ApplyLights();
            ParkClouds.Create(transform, preset);
            ApplyGround();
            BuildTufts();
            BuildVignette();
            FindPond();
        }

        private void Update()
        {
            // Slow shimmer on the pond water.
            if (pondMaterial != null)
            {
                float k = 1f + 0.10f * Mathf.Sin(Time.time * 0.9f);
                pondMaterial.color = new Color(pondBaseColor.r * k, pondBaseColor.g * k, pondBaseColor.b * k, pondBaseColor.a);
            }
        }

        // ── Sky and fog ─────────────────────────────────────────────────
        private void ApplySkyAndFog()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.SetFloat("_SunSize", preset.SunSize);
                sky.SetFloat("_SunSizeConvergence", 5f);
                sky.SetFloat("_AtmosphereThickness", preset.AtmosphereThickness);
                sky.SetColor("_SkyTint", preset.SkyTint);
                sky.SetColor("_GroundColor", preset.GroundColor); // hazy, not gray-brown
                sky.SetFloat("_Exposure", preset.Exposure);
                if (sky.HasProperty("_SunDisk")) sky.SetFloat("_SunDisk", preset.SunDisk ? 2f : 0f);
                RenderSettings.skybox = sky;
            }

            // The fog color matches the horizon, so the distance fades into the sky.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;

            DynamicGI.UpdateEnvironment();
        }

        // ── Lights ──────────────────────────────────────────────────────
        private void ApplyLights()
        {
            Light sun = FindLight("Sun_DirectionalLight");
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(preset.SunEuler);
                sun.color = preset.SunColor;
                sun.intensity = preset.SunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = preset.SunShadowStrength;
                RenderSettings.sun = sun;
            }

            Light fill = FindLight("Fill_DirectionalLight");
            if (fill != null)
            {
                fill.color = preset.FillColor;
                fill.intensity = preset.FillIntensity;
            }

            // Brighter shadows: ambient light from the sky, the horizon and the grass.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.AmbientSky;
            RenderSettings.ambientEquatorColor = preset.AmbientEquator;
            RenderSettings.ambientGroundColor = preset.AmbientGround;
        }

        private static Light FindLight(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Light>() : null;
        }

        // ── Ground ──────────────────────────────────────────────────────
        private void ApplyGround()
        {
            GameObject ground = GameObject.Find("ParkGround");
            if (ground == null) return;

            Renderer r = ground.GetComponent<Renderer>();
            if (r == null) return;

            Material m = r.material; // a copy for this scene only; the material file stays untouched
            m.mainTexture = GetGrassTexture();
            m.mainTextureScale = new Vector2(GroundTiling, GroundTiling);
            m.color = Color.white; // the color is inside the texture now
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.04f);
        }

        private static Texture2D GetGrassTexture()
        {
            if (grassTexture != null) return grassTexture;

            const int n = 512;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;

            Color dark = new Color(0.22f, 0.50f, 0.22f);
            Color mid = new Color(0.34f, 0.66f, 0.30f);
            Color light = new Color(0.52f, 0.77f, 0.34f);

            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n;
                    float v = y / (float)n;

                    float big = Noise(u, v, 3, 11);
                    float medium = Noise(u, v, 9, 23);
                    float fine = Noise(u, v, 40, 37);
                    float t = big * 0.5f + medium * 0.3f + fine * 0.2f;

                    Color c = t < 0.5f ? Color.Lerp(dark, mid, t * 2f) : Color.Lerp(mid, light, (t - 0.5f) * 2f);

                    // tiny darker flecks, like blades of grass
                    if (Hash01(x, y, 91) > 0.965f) c = c * 0.92f;

                    px[y * n + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true);
            grassTexture = tex;
            return tex;
        }

        /// <summary>Smooth noise that repeats seamlessly (so the texture can tile).</summary>
        private static float Noise(float u, float v, int freq, int seed)
        {
            float fx = u * freq;
            float fy = v * freq;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            int x1 = (x0 + 1) % freq;
            int y1 = (y0 + 1) % freq;
            x0 %= freq;
            y0 %= freq;

            float a = Hash01(x0, y0, seed);
            float b = Hash01(x1, y0, seed);
            float c = Hash01(x0, y1, seed);
            float d = Hash01(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        // ── Grass tufts ─────────────────────────────────────────────────
        internal struct Blocker
        {
            public Transform transform;
            public Bounds local;
            public float centerY;
        }

        private void BuildTufts()
        {
            // Skip on the lowest graphics settings.
            if (QualitySettings.GetQualityLevel() <= 1) return;

            Shader standard = Shader.Find("Standard");
            if (standard == null) return;

            List<Blocker> blockers = CollectBlockers();
            List<Vector3> trashSpots = new List<Vector3>();
            TrashItem[] items = FindObjectsOfType<TrashItem>();
            for (int i = 0; i < items.Length; i++) trashSpots.Add(items[i].transform.position);

            Color[] greens =
            {
                new Color(0.30f, 0.62f, 0.24f),
                new Color(0.38f, 0.70f, 0.28f),
                new Color(0.26f, 0.54f, 0.22f)
            };

            System.Random rng = new System.Random(20261203);
            GameObject root = new GameObject("GrassTufts");
            root.transform.SetParent(transform, false);

            for (int layer = 0; layer < greens.Length; layer++)
            {
                List<Vector3> verts = new List<Vector3>();
                List<Vector3> normals = new List<Vector3>();
                List<int> tris = new List<int>();

                int placed = 0;
                int attempts = 0;
                while (placed < TuftsPerLayer && attempts < 6000)
                {
                    attempts++;
                    float x = ((float)rng.NextDouble() * 2f - 1f) * TuftArea;
                    float z = ((float)rng.NextDouble() * 2f - 1f) * TuftArea;

                    if (IsBlocked(blockers, x, z)) continue;
                    if (NearTrash(trashSpots, x, z)) continue; // never hide trash in the grass

                    AddTuft(verts, normals, tris, x, z, rng);
                    placed++;
                }

                if (verts.Count == 0) continue;

                Mesh mesh = new Mesh();
                mesh.name = "GrassTufts" + layer;
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();

                Material mat = new Material(standard);
                mat.color = greens[layer];
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0f);

                GameObject go = new GameObject("Tufts" + layer);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        private static void AddTuft(List<Vector3> verts, List<Vector3> normals, List<int> tris, float x, float z, System.Random rng)
        {
            float scale = 0.7f + (float)rng.NextDouble() * 0.7f;
            const int blades = 5;

            for (int b = 0; b < blades; b++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)rng.NextDouble() * 0.12f * scale;
                float bx = x + Mathf.Cos(ang) * dist;
                float bz = z + Mathf.Sin(ang) * dist;

                float h = (0.16f + (float)rng.NextDouble() * 0.20f) * scale;
                float w = 0.045f * scale;
                float lean = (0.04f + (float)rng.NextDouble() * 0.09f) * scale;
                float la = (float)rng.NextDouble() * Mathf.PI * 2f;

                float leanX = Mathf.Cos(la);
                float leanZ = Mathf.Sin(la);
                float widthX = -leanZ;
                float widthZ = leanX;

                int i = verts.Count;
                verts.Add(new Vector3(bx - widthX * w, 0f, bz - widthZ * w));
                verts.Add(new Vector3(bx + widthX * w, 0f, bz + widthZ * w));
                verts.Add(new Vector3(bx + leanX * lean, h, bz + leanZ * lean));

                // Up-pointing normals, so the grass is lit like the ground.
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);

                // Both sides visible.
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            }
        }

        internal static List<Blocker> CollectBlockers()
        {
            List<Blocker> list = new List<Blocker>();
            string[] names = { "WalkingPaths", "CentralPlaza", "ParkPond", "RecyclingStation", "Env_Fountain" };

            for (int n = 0; n < names.Length; n++)
            {
                GameObject go = GameObject.Find(names[n]);
                if (go == null) continue;

                Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    Blocker b = new Blocker();
                    b.transform = renderers[i].transform;
                    b.local = renderers[i].localBounds;
                    b.centerY = renderers[i].bounds.center.y;
                    list.Add(b);
                }
            }
            return list;
        }

        internal static bool IsBlocked(List<Blocker> blockers, float x, float z)
        {
            const float pad = 0.5f; // meters of free space around paths, plaza and pond

            for (int i = 0; i < blockers.Count; i++)
            {
                Blocker b = blockers[i];
                if (b.transform == null) continue;

                Vector3 s = b.transform.lossyScale;
                float sx = Mathf.Max(0.0001f, Mathf.Abs(s.x));
                float sz = Mathf.Max(0.0001f, Mathf.Abs(s.z));

                Vector3 lp = b.transform.InverseTransformPoint(new Vector3(x, b.centerY, z));
                Vector3 ext = b.local.extents;

                if (Mathf.Abs(lp.x - b.local.center.x) <= ext.x + pad / sx &&
                    Mathf.Abs(lp.z - b.local.center.z) <= ext.z + pad / sz)
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool NearTrash(List<Vector3> spots, float x, float z)
        {
            const float radiusSqr = 1.2f * 1.2f;
            for (int i = 0; i < spots.Count; i++)
            {
                float dx = spots[i].x - x;
                float dz = spots[i].z - z;
                if (dx * dx + dz * dz < radiusSqr) return true;
            }
            return false;
        }

        // ── Vignette ────────────────────────────────────────────────────
        private void BuildVignette()
        {
            if (VignetteStrength <= 0f) return;

            GameObject cgo = new GameObject("VignetteCanvas");
            cgo.transform.SetParent(transform, false);

            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5; // above the 3D view, below the HUD

            Image img = UITheme.MakeImage("Vignette", cgo.transform, new Color(0.02f, 0.05f, 0.08f, VignetteStrength), null);
            img.sprite = UITheme.VignetteSprite();
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            UITheme.Stretch(img.rectTransform);
        }

        // ── Pond ────────────────────────────────────────────────────────
        private void FindPond()
        {
            GameObject pond = GameObject.Find("ParkPond");
            if (pond == null) return;

            Renderer r = pond.GetComponent<Renderer>();
            if (r == null) return;

            pondMaterial = r.material; // a copy for this scene only
            pondBaseColor = pondMaterial.color;
            if (pondMaterial.HasProperty("_Glossiness")) pondMaterial.SetFloat("_Glossiness", 0.9f);
        }
    }
}
