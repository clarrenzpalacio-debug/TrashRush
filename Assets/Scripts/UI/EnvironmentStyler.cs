using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Core;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>Creates the EnvironmentStyler automatically every time the game scene loads.</summary>
    public static class EnvironmentStylerBootstrap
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
            if (Object.FindObjectOfType<GameManager>() == null) return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == "EnvironmentStyler") return;
            }

            new GameObject("EnvironmentStyler").AddComponent<EnvironmentStyler>();
        }
    }

    /// <summary>
    /// Makes the park's trees, bushes and props look better, from the outside (no prefab, material
    /// or scene file is edited; everything is applied when the game scene loads):
    ///   - every tree, bush, rock and wooden prop gets its own slightly different color
    ///     (some round trees turn autumn orange or yellow)
    ///   - leaves sway gently in the wind
    ///   - round trees get pink cherry blossoms or red apples, bushes get berries or flowers
    ///   - rocks get a patch of moss
    ///   - flower patches are planted in the grass
    ///   - lily pads (some with flowers) float on the pond
    ///   - street lamps get a warm glow
    ///   - the fountain gets a water surface with ripples, and sprays water
    /// The look is the same every time the game starts (fixed random seed).
    /// </summary>
    public class EnvironmentStyler : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Color palettes
        private static readonly Color[] PineGreens =
        {
            new Color(0.12f, 0.38f, 0.22f), new Color(0.10f, 0.34f, 0.26f),
            new Color(0.16f, 0.42f, 0.24f), new Color(0.08f, 0.30f, 0.20f)
        };

        private static readonly Color[] SpringGreens =
        {
            new Color(0.30f, 0.65f, 0.25f), new Color(0.40f, 0.72f, 0.28f), new Color(0.22f, 0.58f, 0.30f)
        };

        private static readonly Color[] AutumnColors =
        {
            new Color(0.92f, 0.78f, 0.22f), new Color(0.90f, 0.58f, 0.16f), new Color(0.86f, 0.66f, 0.20f)
        };

        private static readonly Color[] BushGreens =
        {
            new Color(0.28f, 0.60f, 0.26f), new Color(0.34f, 0.66f, 0.30f),
            new Color(0.20f, 0.52f, 0.34f), new Color(0.40f, 0.62f, 0.22f)
        };

        private static readonly Color[] TrunkBrowns =
        {
            new Color(0.45f, 0.30f, 0.18f), new Color(0.40f, 0.27f, 0.16f), new Color(0.50f, 0.34f, 0.20f)
        };

        private static readonly Color[] RockGrays =
        {
            new Color(0.52f, 0.54f, 0.56f), new Color(0.58f, 0.55f, 0.50f), new Color(0.46f, 0.50f, 0.52f)
        };

        private static readonly Color[] BerryColors =
        {
            new Color(0.85f, 0.10f, 0.15f), new Color(0.55f, 0.25f, 0.75f), new Color(1f, 1f, 0.95f),
            new Color(1f, 0.85f, 0.20f), new Color(1f, 0.55f, 0.75f)
        };

        private static readonly Color[] FlowerColors =
        {
            new Color(0.92f, 0.20f, 0.25f), new Color(1f, 0.85f, 0.20f), new Color(0.98f, 0.97f, 0.95f),
            new Color(0.62f, 0.35f, 0.85f), new Color(1f, 0.55f, 0.75f)
        };

        private System.Random rng;
        private Shader standard;
        private Mesh cube;
        private Mesh cylinder;
        private Mesh sphere;
        private Mesh gem;

        private void Awake()
        {
            // Trash must be in its final place before flowers are planted near it.
            TrashSpawnRandomizer.RunIfNeeded();

            standard = Shader.Find("Standard");
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            gem = ProceduralShapes.Gem();
            if (standard == null || cube == null || cylinder == null || sphere == null) return;

            rng = new System.Random(77123);

            StyleObjects();
            BuildFlowers();
            BuildLilyPads();
        }

        // ── Styling the existing objects ────────────────────────────────
        private void StyleObjects()
        {
            Transform[] all = FindObjectsOfType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                string n = t.name;
                if (!n.StartsWith("Env_")) continue;

                if (n.StartsWith("Env_PineTree")) StylePine(t);
                else if (n.StartsWith("Env_RoundTree")) StyleRoundTree(t);
                else if (n.StartsWith("Env_Bush")) StyleBush(t);
                else if (n.StartsWith("Env_Rock")) StyleRock(t);
                else if (n.StartsWith("Env_StreetLamp")) StyleLamp(t);
                else if (n.StartsWith("Env_Fountain")) StyleFountain(t);
                else if (n.Contains("Bench") || n.Contains("Table") || n.Contains("Gazebo") || n.Contains("Fence") || n.Contains("Sign"))
                {
                    StyleWood(t);
                }
            }
        }

        private void StylePine(Transform tree)
        {
            List<Transform> leaves = new List<Transform>();
            Color baseGreen = Pick(PineGreens);
            Color trunk = Vary(Pick(TrunkBrowns), 0.1f);

            Renderer[] renderers = tree.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r.name.StartsWith("Foliage"))
                {
                    int tier;
                    int.TryParse(r.name.Substring(r.name.Length - 1), out tier);
                    Color c = Vary(baseGreen, 0.06f);
                    float lighter = 1f + tier * 0.07f; // the upper layers are a little brighter
                    Tint(r, new Color(Mathf.Clamp01(c.r * lighter), Mathf.Clamp01(c.g * lighter), Mathf.Clamp01(c.b * lighter), 1f));
                    leaves.Add(r.transform);
                }
                else if (r.name.StartsWith("Trunk"))
                {
                    Tint(r, trunk);
                    r.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
                }
            }

            TreeSway.Attach(tree.gameObject, leaves.ToArray(), 0.9f, Range(1.0f, 1.5f), Range(0f, 6.28f));
        }

        private void StyleRoundTree(Transform tree)
        {
            double roll = rng.NextDouble();
            bool autumn = roll < 0.15;
            bool cherry = roll >= 0.15 && roll < 0.45;
            bool apple = roll >= 0.45 && roll < 0.65;

            Color leafColor = autumn ? Pick(AutumnColors) : Pick(SpringGreens);
            Color trunk = Vary(Pick(TrunkBrowns), 0.1f);
            List<Transform> leaves = new List<Transform>();

            Renderer[] renderers = tree.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r.name.StartsWith("Foliage"))
                {
                    Tint(r, Vary(leafColor, 0.05f));
                    leaves.Add(r.transform);

                    if (cherry)
                    {
                        AddBlossoms(r.transform, r, new Color(1f, 0.62f, 0.78f), 14, 0.10f, 0.15f);
                        AddBlossoms(r.transform, r, new Color(1f, 0.90f, 0.94f), 8, 0.09f, 0.13f);
                    }
                    else if (apple)
                    {
                        AddBlossoms(r.transform, r, new Color(0.88f, 0.14f, 0.14f), 12, 0.09f, 0.12f);
                    }
                }
                else if (r.name.StartsWith("Trunk"))
                {
                    Tint(r, trunk);
                    r.transform.localScale = new Vector3(1.5f, 1f, 1.5f); // a thicker trunk, so it is clearly a tree
                }
            }

            TreeSway.Attach(tree.gameObject, leaves.ToArray(), 1.4f, Range(0.9f, 1.3f), Range(0f, 6.28f));
        }

        private void StyleBush(Transform bush)
        {
            Renderer r = bush.GetComponent<Renderer>();
            if (r == null) r = bush.GetComponentInChildren<Renderer>();
            if (r == null) return;

            Tint(r, Vary(Pick(BushGreens), 0.07f));

            // About half of the bushes carry berries or small flowers.
            if (rng.NextDouble() < 0.55)
            {
                AddBlossoms(bush, r, Pick(BerryColors), 9, 0.06f, 0.09f);
            }
        }

        private void StyleRock(Transform rock)
        {
            Renderer r = rock.GetComponent<Renderer>();
            if (r == null) r = rock.GetComponentInChildren<Renderer>();
            if (r == null) return;

            Tint(r, Vary(Pick(RockGrays), 0.06f));

            // A patch of moss on top.
            if (rng.NextDouble() < 0.55)
            {
                Bounds b = r.bounds;
                Vector3 ls = rock.lossyScale;

                GameObject moss = new GameObject("Style_Moss");
                moss.transform.SetParent(transform, false);
                moss.transform.position = new Vector3(b.center.x, b.max.y - b.extents.y * 0.3f, b.center.z);
                moss.transform.localScale = new Vector3(b.extents.x * 1.4f, b.extents.y * 0.7f, b.extents.z * 1.4f);
                AddMesh(moss, sphere, MakeMaterial(new Color(0.28f, 0.52f, 0.24f), 0.1f), false);
            }
        }

        private void StyleWood(Transform item)
        {
            float factor = Range(0.82f, 1.15f);
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                Material[] mats = r.sharedMaterials;
                if (mats.Length != 1 || mats[0] == null || !mats[0].HasProperty("_Color")) continue;

                Color c = mats[0].color;
                Tint(r, new Color(Mathf.Clamp01(c.r * factor), Mathf.Clamp01(c.g * factor), Mathf.Clamp01(c.b * factor), 1f));
            }
        }

        private void StyleLamp(Transform lamp)
        {
            Transform glow = FindChild(lamp, "LampGlow");
            if (glow == null) return;

            GameObject halo = new GameObject("Style_Halo");
            halo.transform.SetParent(glow, false);
            halo.transform.localPosition = Vector3.zero;

            Vector3 ls = glow.lossyScale;
            float avg = Mathf.Max(0.0001f, (Mathf.Abs(ls.x) + Mathf.Abs(ls.y) + Mathf.Abs(ls.z)) / 3f);
            halo.transform.localScale = Vector3.one * (1.4f / avg); // about 0.9 meters wide

            SpriteRenderer sr = halo.AddComponent<SpriteRenderer>();
            sr.sprite = UITheme.SoftCircleSprite();
            sr.color = new Color(1f, 0.88f, 0.55f, 0.5f);
            sr.sortingOrder = 3;

            halo.AddComponent<FaceCamera>();
        }

        private void StyleFountain(Transform fountain)
        {
            Renderer r = fountain.GetComponentInChildren<Renderer>();
            if (r == null) return;

            Bounds b = r.bounds;
            float s = Mathf.Max(0.0001f, fountain.lossyScale.x);

            // The fountain model is solid stone, so it has no water of its own: add a water surface
            // with ripples inside the rim, and a spray from the top bowl.
            FountainWater.Create(transform, b.center, b.min.y + 0.535f * s, 1.42f * s, cylinder, standard);

            GameObject spray = GameFX.Spray(new Vector3(b.center.x, b.max.y, b.center.z));
            if (spray != null) spray.transform.SetParent(transform, true);
        }

        // ── Blossoms, berries and flowers ───────────────────────────────
        /// <summary>
        /// Scatters small gem-shaped blossoms over the surface of a leaf shape, as ONE combined mesh
        /// (one draw call), attached to "parent" so it moves with it.
        /// </summary>
        private void AddBlossoms(Transform parent, Renderer shape, Color color, int count, float minSize, float maxSize)
        {
            Bounds b = shape.bounds;
            Vector3 ls = parent.lossyScale;
            float avg = Mathf.Max(0.0001f, (Mathf.Abs(ls.x) + Mathf.Abs(ls.y) + Mathf.Abs(ls.z)) / 3f);

            CombineInstance[] combine = new CombineInstance[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 world = b.center + Vector3.Scale(RandomDirection(), b.extents * 0.93f);
                float size = Range(minSize, maxSize);

                combine[i].mesh = gem;
                combine[i].transform = Matrix4x4.TRS(
                    parent.InverseTransformPoint(world),
                    Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f)),
                    Vector3.one * (size / avg));
            }

            Mesh mesh = new Mesh();
            mesh.CombineMeshes(combine, true, true);

            GameObject go = new GameObject("Style_Blossoms");
            go.transform.SetParent(parent, false);
            AddMesh(go, mesh, MakeMaterial(color, 0.3f), false);
        }

        private void BuildFlowers()
        {
            List<ParkAtmosphere.Blocker> blockers = ParkAtmosphere.CollectBlockers();

            List<Vector3> trash = new List<Vector3>();
            TrashItem[] items = FindObjectsOfType<TrashItem>();
            for (int i = 0; i < items.Length; i++) trash.Add(items[i].transform.position);

            List<CombineInstance>[] heads = new List<CombineInstance>[FlowerColors.Length];
            for (int i = 0; i < heads.Length; i++) heads[i] = new List<CombineInstance>();
            List<CombineInstance> stems = new List<CombineInstance>();

            int patches = 0;
            int attempts = 0;
            while (patches < 20 && attempts < 500)
            {
                attempts++;
                float cx = Range(-27f, 27f);
                float cz = Range(-27f, 27f);
                if (ParkAtmosphere.IsBlocked(blockers, cx, cz) || ParkAtmosphere.NearTrash(trash, cx, cz)) continue;

                int colorIndex = rng.Next(FlowerColors.Length);
                int flowers = rng.Next(7, 14);

                for (int f = 0; f < flowers; f++)
                {
                    float angle = Range(0f, 6.2832f);
                    float dist = Mathf.Sqrt((float)rng.NextDouble()) * 1.1f;
                    float x = cx + Mathf.Cos(angle) * dist;
                    float z = cz + Mathf.Sin(angle) * dist;
                    if (ParkAtmosphere.IsBlocked(blockers, x, z) || ParkAtmosphere.NearTrash(trash, x, z)) continue;

                    float height = Range(0.16f, 0.30f);

                    CombineInstance stem = new CombineInstance();
                    stem.mesh = cube;
                    stem.transform = Matrix4x4.TRS(new Vector3(x, height * 0.5f, z), Quaternion.identity, new Vector3(0.014f, height, 0.014f));
                    stems.Add(stem);

                    CombineInstance head = new CombineInstance();
                    head.mesh = gem;
                    head.transform = Matrix4x4.TRS(new Vector3(x, height + 0.01f, z),
                        Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), 0f), Vector3.one * Range(0.045f, 0.07f));
                    heads[colorIndex].Add(head);
                }
                patches++;
            }

            GameObject root = new GameObject("Style_Flowers");
            root.transform.SetParent(transform, false);

            BuildCombined(root.transform, "Stems", stems, new Color(0.25f, 0.55f, 0.22f));
            for (int i = 0; i < heads.Length; i++)
            {
                BuildCombined(root.transform, "Flowers" + i, heads[i], FlowerColors[i]);
            }
        }

        private void BuildCombined(Transform parent, string objectName, List<CombineInstance> list, Color color)
        {
            if (list.Count == 0) return;

            Mesh mesh = new Mesh();
            mesh.CombineMeshes(list.ToArray(), true, true);

            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            AddMesh(go, mesh, MakeMaterial(color, 0.15f), false);
        }

        private void BuildLilyPads()
        {
            GameObject pond = GameObject.Find("ParkPond");
            if (pond == null) return;

            Renderer pr = pond.GetComponent<Renderer>();
            if (pr == null) return;

            Bounds b = pr.bounds;
            float radius = Mathf.Min(b.extents.x, b.extents.z) * 0.82f;

            Color[] padGreens = { new Color(0.20f, 0.55f, 0.25f), new Color(0.26f, 0.62f, 0.28f), new Color(0.16f, 0.48f, 0.26f) };
            Material flowerMat = MakeMaterial(new Color(1f, 0.62f, 0.78f), 0.3f);

            for (int i = 0; i < 10; i++)
            {
                float angle = Range(0f, 6.2832f);
                float dist = Mathf.Sqrt((float)rng.NextDouble()) * radius * 0.85f;
                Vector3 pos = new Vector3(b.center.x + Mathf.Cos(angle) * dist, b.max.y + 0.012f, b.center.z + Mathf.Sin(angle) * dist);

                float diameter = Range(0.42f, 0.75f);
                GameObject pad = new GameObject("Style_LilyPad");
                pad.transform.SetParent(transform, false);
                pad.transform.position = pos;
                pad.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
                pad.transform.localScale = new Vector3(diameter, 0.01f, diameter);
                AddMesh(pad, cylinder, MakeMaterial(Pick(padGreens), 0.4f), false);

                if (rng.NextDouble() < 0.45)
                {
                    GameObject flower = new GameObject("Style_PadFlower");
                    flower.transform.SetParent(transform, false);
                    flower.transform.position = pos + Vector3.up * 0.06f;
                    flower.transform.localScale = Vector3.one * 0.07f;
                    AddMesh(flower, gem, flowerMat, false);
                }
            }
        }

        // ── Helpers ─────────────────────────────────────────────────────
        private static Transform FindChild(Transform root, string childName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == childName) return c;
                Transform found = FindChild(c, childName);
                if (found != null) return found;
            }
            return null;
        }

        private void Tint(Renderer r, Color c)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }

        private void AddMesh(GameObject go, Mesh mesh, Material mat, bool castShadow)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private Material MakeMaterial(Color color, float glossiness)
        {
            Material m = new Material(standard);
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", glossiness);
            return m;
        }

        private Vector3 RandomDirection()
        {
            float y = Range(-0.2f, 1f);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float angle = Range(0f, 6.2832f);
            return new Vector3(ring * Mathf.Cos(angle), y, ring * Mathf.Sin(angle));
        }

        private float Range(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private Color Pick(Color[] palette)
        {
            return palette[rng.Next(palette.Length)];
        }

        private Color Vary(Color c, float amount)
        {
            float k = 1f + Range(-amount, amount);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }
    }
}
