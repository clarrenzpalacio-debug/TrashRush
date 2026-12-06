using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Player;
using TrashRush.Shop;

namespace TrashRush.UI
{
    /// <summary>Adds the character styling to the player automatically (no scene setup needed).</summary>
    public static class CharacterStyleBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply();
        }

        private static void Apply()
        {
            PlayerController pc = Object.FindObjectOfType<PlayerController>();
            if (pc == null) return;
            if (pc.GetComponent<CharacterStyler>() != null) return;
            pc.gameObject.AddComponent<CharacterStyler>();
        }
    }

    /// <summary>
    /// Gives the plain blocky character a friendlier, more finished look, from the outside
    /// (no model, prefab or scene file is edited):
    ///   head:   face with eyes (they blink), cheeks and a smile, a cap with a brim, hair at the back
    ///   body:   neck scarf, high-visibility vest with reflective stripes, recycling badge, pack flap
    ///   arms:   work gloves with silver cuffs
    ///   legs:   boots with soles and knee pads
    /// Every piece is attached to the existing body parts (Head, Torso, ArmL, ArmR, LegL, LegR),
    /// so it moves with the existing walking animation. The cap and scarf take the color of the
    /// skin chosen in the Characters menu.
    /// </summary>
    public class CharacterStyler : MonoBehaviour
    {
        private const string StylePrefix = "Style_";

        private Shader standard;
        private Mesh cube;
        private Mesh sphere;

        private Material capMaterial;
        private Material brimMaterial;
        private Material scarfMaterial;

        private readonly List<Transform> eyes = new List<Transform>();
        private readonly List<Vector3> eyeBaseScale = new List<Vector3>();
        private float nextBlink;
        private float blinkEnd;

        private Color lastSkinColor;
        private bool hasSkinColor;
        private float nextSkinCheck;

        private static Mesh domeMesh;

        private void Awake()
        {
            standard = Shader.Find("Standard");
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if (standard == null || cube == null || sphere == null) return;

            Transform head = FindBone("Head");
            Transform torso = FindBone("Torso");
            Transform armL = FindBone("ArmL");
            Transform armR = FindBone("ArmR");
            Transform legL = FindBone("LegL");
            Transform legR = FindBone("LegR");
            if (head == null || torso == null || armL == null || armR == null || legL == null || legR == null) return;

            // Already styled (for example the player object was reused).
            if (head.Find(StylePrefix + "Cap") != null) return;

            capMaterial = MakeMaterial(new Color(0.20f, 0.52f, 0.95f), 0.25f, 0f);
            brimMaterial = MakeMaterial(new Color(0.14f, 0.38f, 0.70f), 0.25f, 0f);
            scarfMaterial = MakeMaterial(new Color(0.17f, 0.44f, 0.80f), 0.1f, 0f);

            BuildHead(head);
            BuildTorso(torso);
            BuildArm(armL);
            BuildArm(armR);
            BuildLeg(legL);
            BuildLeg(legR);

            nextBlink = Time.time + 2f;
            RefreshSkinColor();
        }

        private void Update()
        {
            if (eyes.Count == 0) return;

            // Blink every few seconds.
            if (Time.time >= nextBlink)
            {
                blinkEnd = Time.time + 0.12f;
                nextBlink = Time.time + Random.Range(2.5f, 5.5f);
            }

            float k = Time.time < blinkEnd ? 0.12f : 1f;
            for (int i = 0; i < eyes.Count; i++)
            {
                if (eyes[i] == null) continue;
                Vector3 b = eyeBaseScale[i];
                eyes[i].localScale = new Vector3(b.x, b.y * k, b.z);
            }

            // Follow the skin chosen in the Characters menu.
            if (Time.unscaledTime >= nextSkinCheck)
            {
                nextSkinCheck = Time.unscaledTime + 0.5f;
                RefreshSkinColor();
            }
        }

        // ── Skin color ──────────────────────────────────────────────────
        private void RefreshSkinColor()
        {
            ShopManager shop = ShopManager.Instance;
            ShopItemData item = shop != null ? shop.GetEquippedItemData(ShopItemCategory.Skin) : null;
            if (item == null) item = ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);
            if (item == null) return;

            Color c = item.PreviewColor;
            if (hasSkinColor && c == lastSkinColor) return;

            hasSkinColor = true;
            lastSkinColor = c;

            capMaterial.color = c;
            brimMaterial.color = c * 0.72f;
            scarfMaterial.color = c * 0.85f;
        }

        // ── Head ────────────────────────────────────────────────────────
        private void BuildHead(Transform head)
        {
            Material hairMat = MakeMaterial(new Color(0.42f, 0.27f, 0.14f), 0.1f, 0f);
            Material eyeMat = MakeMaterial(new Color(0.05f, 0.06f, 0.09f), 0.7f, 0f);
            Material shineMat = MakeMaterial(Color.white, 0.5f, 0.8f);
            Material cheekMat = MakeMaterial(new Color(1f, 0.55f, 0.55f), 0.1f, 0f);
            Material mouthMat = MakeMaterial(new Color(0.30f, 0.08f, 0.08f), 0.1f, 0f);

            // Cap: a dome on top of the head, with a brim at the front.
            Part("Cap", head, GetDome(), capMaterial, new Vector3(0f, 0.035f, 0f), new Vector3(0.265f, 0.225f, 0.265f), Vector3.zero, true);
            Part("CapBrim", head, cube, brimMaterial, new Vector3(0f, 0.04f, 0.215f), new Vector3(0.30f, 0.022f, 0.17f), new Vector3(10f, 0f, 0f), true);

            // Hair peeking out at the back.
            Part("Hair", head, sphere, hairMat, new Vector3(0f, -0.01f, -0.17f), new Vector3(0.30f, 0.20f, 0.17f), Vector3.zero, false);

            // Eyes (they blink) with a small shine.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 eyeScale = new Vector3(0.05f, 0.062f, 0.034f);
                Transform eye = Part("Eye", head, sphere, eyeMat, new Vector3(0.085f * side, -0.012f, 0.208f), eyeScale, Vector3.zero, false);
                eyes.Add(eye);
                eyeBaseScale.Add(eyeScale);

                Transform shine = Part("EyeShine", eye, sphere, shineMat, Vector3.zero, Vector3.one * 0.3f, Vector3.zero, false);
                shine.localPosition = new Vector3(0.011f * side / eyeScale.x, 0.014f / eyeScale.y, 0.014f / eyeScale.z);
            }

            // Cheeks.
            Part("Cheek", head, sphere, cheekMat, new Vector3(0.14f, -0.07f, 0.17f), new Vector3(0.06f, 0.04f, 0.03f), Vector3.zero, false);
            Part("Cheek", head, sphere, cheekMat, new Vector3(-0.14f, -0.07f, 0.17f), new Vector3(0.06f, 0.04f, 0.03f), Vector3.zero, false);

            // Smile: three small bars forming a "U".
            Part("Mouth", head, cube, mouthMat, new Vector3(0f, -0.085f, 0.217f), new Vector3(0.06f, 0.012f, 0.02f), Vector3.zero, false);
            Part("Mouth", head, cube, mouthMat, new Vector3(-0.036f, -0.074f, 0.214f), new Vector3(0.04f, 0.012f, 0.02f), new Vector3(0f, 0f, -28f), false);
            Part("Mouth", head, cube, mouthMat, new Vector3(0.036f, -0.074f, 0.214f), new Vector3(0.04f, 0.012f, 0.02f), new Vector3(0f, 0f, 28f), false);
        }

        // ── Torso ───────────────────────────────────────────────────────
        private void BuildTorso(Transform torso)
        {
            Material vestMat = MakeMaterial(new Color(0.80f, 1f, 0.12f), 0.2f, 0.45f);
            Material stripeMat = MakeMaterial(new Color(0.88f, 0.92f, 1f), 0.4f, 0.25f);
            Material packMat = MakeMaterial(new Color(0.20f, 0.22f, 0.26f), 0.15f, 0f);
            Material buckleMat = MakeMaterial(new Color(1f, 0.82f, 0.18f), 0.4f, 0f);

            // Scarf between the head and the body.
            Part("Scarf", torso, cube, scarfMaterial, new Vector3(0f, 0.32f, 0f), new Vector3(0.30f, 0.08f, 0.20f), Vector3.zero, true);

            // High-visibility vest: two straps and a reflective stripe around the middle.
            Part("VestStrap", torso, cube, vestMat, new Vector3(0.125f, 0f, 0f), new Vector3(0.075f, 0.60f, 0.275f), Vector3.zero, true);
            Part("VestStrap", torso, cube, vestMat, new Vector3(-0.125f, 0f, 0f), new Vector3(0.075f, 0.60f, 0.275f), Vector3.zero, true);
            Part("VestStripe", torso, cube, stripeMat, new Vector3(0f, -0.10f, 0f), new Vector3(0.455f, 0.05f, 0.275f), Vector3.zero, true);

            // Recycling badge on the chest (a sprite; rotated so it reads correctly from the front).
            GameObject badge = new GameObject(StylePrefix + "Badge");
            badge.transform.SetParent(torso, false);
            badge.transform.localPosition = new Vector3(0f, 0.13f, 0.1335f);
            badge.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            badge.transform.localScale = Vector3.one * 0.17f;
            SpriteRenderer sr = badge.AddComponent<SpriteRenderer>();
            sr.sprite = UITheme.BadgeSprite();
            sr.sortingOrder = 1;

            // Backpack details.
            Part("PackFlap", torso, cube, packMat, new Vector3(0f, 0.13f, -0.268f), new Vector3(0.30f, 0.10f, 0.02f), Vector3.zero, false);
            Part("PackBuckle", torso, cube, buckleMat, new Vector3(0f, 0.09f, -0.282f), new Vector3(0.05f, 0.04f, 0.012f), Vector3.zero, false);
            Part("PackStripe", torso, cube, stripeMat, new Vector3(0f, -0.06f, -0.264f), new Vector3(0.345f, 0.04f, 0.012f), Vector3.zero, false);
        }

        // ── Arms and legs ───────────────────────────────────────────────
        private void BuildArm(Transform arm)
        {
            Material gloveMat = MakeMaterial(new Color(0.95f, 0.95f, 0.95f), 0.2f, 0f);
            Material cuffMat = MakeMaterial(new Color(0.88f, 0.92f, 1f), 0.4f, 0.25f);

            Part("Glove", arm, cube, gloveMat, new Vector3(0f, -0.43f, 0f), new Vector3(0.145f, 0.115f, 0.145f), Vector3.zero, false);
            Part("Cuff", arm, cube, cuffMat, new Vector3(0f, -0.36f, 0f), new Vector3(0.13f, 0.03f, 0.13f), Vector3.zero, false);
        }

        private void BuildLeg(Transform leg)
        {
            Material bootMat = MakeMaterial(new Color(0.34f, 0.22f, 0.12f), 0.2f, 0f);
            Material soleMat = MakeMaterial(new Color(0.10f, 0.10f, 0.11f), 0.1f, 0f);
            Material padMat = MakeMaterial(new Color(0.22f, 0.25f, 0.30f), 0.3f, 0f);

            Part("KneePad", leg, cube, padMat, new Vector3(0f, -0.19f, 0f), new Vector3(0.17f, 0.10f, 0.18f), Vector3.zero, false);
            Part("Boot", leg, cube, bootMat, new Vector3(0f, -0.445f, 0.045f), new Vector3(0.185f, 0.15f, 0.26f), Vector3.zero, false);
            Part("Sole", leg, cube, soleMat, new Vector3(0f, -0.515f, 0.045f), new Vector3(0.19f, 0.035f, 0.27f), Vector3.zero, false);
        }

        // ── Helpers ─────────────────────────────────────────────────────
        private Transform FindBone(string boneName)
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == boneName) return all[i];
            }
            return null;
        }

        private Transform Part(string partName, Transform parent, Mesh mesh, Material mat,
            Vector3 localPosition, Vector3 localScale, Vector3 localEuler, bool castShadow)
        {
            GameObject go = new GameObject(StylePrefix + partName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go.transform;
        }

        private Material MakeMaterial(Color color, float glossiness, float emission)
        {
            Material m = new Material(standard);
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", glossiness);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", color * emission);
            }
            return m;
        }

        /// <summary>A half sphere (radius 1, height 1), visible from both sides.</summary>
        private static Mesh GetDome()
        {
            if (domeMesh != null) return domeMesh;

            const int segments = 18;
            const int rings = 7;

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI * 0.5f;
                float y = Mathf.Cos(phi);
                float radius = Mathf.Sin(phi);

                for (int s = 0; s <= segments; s++)
                {
                    float theta = s / (float)segments * Mathf.PI * 2f;
                    Vector3 p = new Vector3(radius * Mathf.Cos(theta), y, radius * Mathf.Sin(theta));
                    verts.Add(p);
                    normals.Add(p.normalized);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + segments + 1;

                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);

                    // same triangles the other way round, so it can be seen from any side
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "StyleDome";
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            domeMesh = mesh;
            return mesh;
        }
    }
}
