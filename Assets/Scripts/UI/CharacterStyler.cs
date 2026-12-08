using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Inventory;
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
    /// Dresses the blocky character, from the outside (no model, prefab or scene file is edited).
    /// Every piece is attached to the existing body parts (Head, Torso, ArmL, ArmR, LegL, LegR),
    /// so it moves with the existing walking animation.
    ///
    /// Both:   simple friendly face (two round eyes that blink, a small smile), hair, neck scarf,
    ///         high-visibility vest with a recycling badge, backpack details, work gloves, boots.
    /// Male:   short hair, belt with a buckle, knee pads.
    /// Female: long hair with side locks, a ponytail with a bow, a skirt.
    /// Trash sack: a black sack on the character's back that grows as the bag fills up.
    ///
    /// The scarf, bow and skirt take the color of the skin chosen in the Characters menu.
    /// The male / female choice is made in the Characters menu too (see CharacterProfile).
    /// </summary>
    public class CharacterStyler : MonoBehaviour
    {
        private const string StylePrefix = "Style_";

        private Shader standard;
        private Mesh cube;
        private Mesh sphere;

        private Transform head;
        private Transform torso;
        private Transform armL;
        private Transform armR;
        private Transform legL;
        private Transform legR;
        private Renderer headRenderer;

        private readonly List<GameObject> built = new List<GameObject>();
        private readonly List<Transform> eyeRoots = new List<Transform>();

        private Material capMaterial;
        private Material brimMaterial;
        private Material accentMaterial;
        private Material skirtMaterial;

        private Color lastSkinColor;
        private bool hasSkinColor;
        private float nextSkinCheck;

        private float nextBlink;
        private float blinkEnd;

        // Trash sack on the back
        private TrashBagInventory bag;
        private float nextBagFind;
        private Transform sack;
        private float sackScale = 0.45f;

        private bool ready;

        private void Awake()
        {
            standard = Shader.Find("Standard");
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if (standard == null || cube == null || sphere == null) return;

            head = FindBone("Head");
            torso = FindBone("Torso");
            armL = FindBone("ArmL");
            armR = FindBone("ArmR");
            legL = FindBone("LegL");
            legR = FindBone("LegR");
            if (head == null || torso == null || armL == null || armR == null || legL == null || legR == null) return;

            headRenderer = head.GetComponent<Renderer>();
            ready = true;

            Build();
            RefreshSkinColor(true);
            nextBlink = Time.time + 2f;

            CharacterProfile.Changed += OnGenderChanged;
        }

        private void OnDestroy()
        {
            CharacterProfile.Changed -= OnGenderChanged;
        }

        private void OnGenderChanged()
        {
            if (!ready) return;

            for (int i = 0; i < built.Count; i++)
            {
                if (built[i] != null) Destroy(built[i]);
            }
            built.Clear();
            eyeRoots.Clear();
            sack = null;

            Build();
            RefreshSkinColor(true);
        }

        private void Update()
        {
            if (!ready) return;

            // Blink every few seconds.
            if (Time.time >= nextBlink)
            {
                blinkEnd = Time.time + 0.12f;
                nextBlink = Time.time + Random.Range(2.5f, 5.5f);
            }
            float k = Time.time < blinkEnd ? 0.1f : 1f;
            for (int i = 0; i < eyeRoots.Count; i++)
            {
                if (eyeRoots[i] != null) eyeRoots[i].localScale = new Vector3(1f, k, 1f);
            }

            // Follow the skin chosen in the Characters menu.
            if (Time.unscaledTime >= nextSkinCheck)
            {
                nextSkinCheck = Time.unscaledTime + 0.5f;
                RefreshSkinColor(false);
            }

            UpdateSack();
        }

        // ── Trash sack ──────────────────────────────────────────────────
        private void UpdateSack()
        {
            if (sack == null) return;

            if (bag == null && Time.unscaledTime >= nextBagFind)
            {
                nextBagFind = Time.unscaledTime + 0.5f;
                bag = FindObjectOfType<TrashBagInventory>();
            }

            float target = 0.45f; // a small, empty sack
            if (bag != null && bag.ItemCount > 0)
            {
                float fill = bag.ItemCount / (float)Mathf.Max(1, bag.Capacity);
                target = Mathf.Lerp(0.7f, 1.4f, Mathf.Clamp01(fill));
            }

            sackScale = Mathf.Lerp(sackScale, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            sack.localScale = Vector3.one * sackScale;
        }

        // ── Skin color ──────────────────────────────────────────────────
        private void RefreshSkinColor(bool force)
        {
            ShopManager shop = ShopManager.Instance;
            ShopItemData item = shop != null ? shop.GetEquippedItemData(ShopItemCategory.Skin) : null;
            if (item == null) item = ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);
            if (item == null) return;

            Color c = item.PreviewColor;
            if (!force && hasSkinColor && c == lastSkinColor) return;

            hasSkinColor = true;
            lastSkinColor = c;

            if (capMaterial != null) capMaterial.color = c;
            if (brimMaterial != null) brimMaterial.color = Shade(c, 0.72f);
            if (accentMaterial != null) accentMaterial.color = Shade(c, 0.85f);
            if (skirtMaterial != null) skirtMaterial.color = Shade(c, 0.6f);
        }

        private static Color Shade(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        private Color GetSkinTone()
        {
            if (headRenderer != null && headRenderer.sharedMaterial != null && headRenderer.sharedMaterial.HasProperty("_Color"))
            {
                return headRenderer.sharedMaterial.color;
            }
            return new Color(0.95f, 0.78f, 0.62f);
        }

        // ── Build everything ────────────────────────────────────────────
        private void Build()
        {
            bool female = CharacterProfile.Gender == CharacterGender.Female;

            capMaterial = MakeMaterial(new Color(0.20f, 0.52f, 0.95f), 0.25f, 0f);
            brimMaterial = MakeMaterial(new Color(0.14f, 0.38f, 0.70f), 0.25f, 0f);
            accentMaterial = MakeMaterial(new Color(0.17f, 0.44f, 0.80f), 0.1f, 0f);
            skirtMaterial = MakeMaterial(new Color(0.12f, 0.31f, 0.57f), 0.1f, 0f);

            BuildHead(female);
            BuildTorso(female);
            BuildArm(armL);
            BuildArm(armR);
            BuildLeg(legL, female);
            BuildLeg(legR, female);
            BuildSack();
        }

        private void BuildHead(bool female)
        {
            Material hairMat = MakeMaterial(female ? new Color(0.36f, 0.17f, 0.10f) : new Color(0.27f, 0.18f, 0.11f), 0.25f, 0f);
            Material eyeMat = MakeMaterial(new Color(0.10f, 0.08f, 0.12f), 0.6f, 0f);
            Material shineMat = MakeMaterial(Color.white, 0.5f, 0.9f);
            Material mouthMat = MakeMaterial(new Color(0.55f, 0.18f, 0.18f), 0.3f, 0f);

            // Hair: a snug dome over the top of the head (it also covers the flat plate of the base model).
            Part("Hair", head, ProceduralShapes.Dome(), hairMat, new Vector3(0f, 0.07f, 0f), new Vector3(0.250f, 0.175f, 0.250f), Vector3.zero, true);

            // Simple face: two round dark eyes with a small shine (they blink), and a small smile.
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject eyeGo = new GameObject(StylePrefix + "Eye");
                eyeGo.transform.SetParent(head, false);
                eyeGo.transform.localPosition = new Vector3(0.08f * side, -0.005f, 0.212f);
                built.Add(eyeGo);
                eyeRoots.Add(eyeGo.transform);

                Part("EyeBall", eyeGo.transform, sphere, eyeMat, Vector3.zero, new Vector3(0.045f, 0.055f, 0.03f), Vector3.zero, false);
                Part("EyeShine", eyeGo.transform, sphere, shineMat, new Vector3(0.008f, 0.014f, 0.014f), Vector3.one * 0.014f, Vector3.zero, false);
            }

            Part("Mouth", head, cube, mouthMat, new Vector3(0f, -0.075f, 0.218f), new Vector3(0.05f, 0.012f, 0.02f), Vector3.zero, false);
            Part("Mouth", head, cube, mouthMat, new Vector3(-0.03f, -0.066f, 0.216f), new Vector3(0.03f, 0.012f, 0.02f), new Vector3(0f, 0f, -25f), false);
            Part("Mouth", head, cube, mouthMat, new Vector3(0.03f, -0.066f, 0.216f), new Vector3(0.03f, 0.012f, 0.02f), new Vector3(0f, 0f, 25f), false);

            if (!female)
            {
                // Short hair that hugs the back of the head (nothing sticks out, so it does not look like a ponytail).
                Part("HairBack", head, ProceduralShapes.Dome(), hairMat, new Vector3(0f, 0.03f, 0f), new Vector3(0.250f, 0.250f, 0.250f), new Vector3(-90f, 0f, 0f), false);
            }
            else
            {
                // Hair that hugs the head (no big ball behind it), locks framing the face, and a ponytail with a bow.
                Part("HairBack", head, ProceduralShapes.Dome(), hairMat, new Vector3(0f, 0.03f, 0f), new Vector3(0.250f, 0.250f, 0.250f), new Vector3(-90f, 0f, 0f), false);
                Part("HairLock", head, cube, hairMat, new Vector3(0.218f, -0.09f, 0.075f), new Vector3(0.05f, 0.22f, 0.10f), new Vector3(0f, 0f, -6f), false);
                Part("HairLock", head, cube, hairMat, new Vector3(-0.218f, -0.09f, 0.075f), new Vector3(0.05f, 0.22f, 0.10f), new Vector3(0f, 0f, 6f), false);
                Part("Ponytail", head, sphere, hairMat, new Vector3(0f, -0.115f, -0.30f), new Vector3(0.10f, 0.26f, 0.10f), new Vector3(-12f, 0f, 0f), false);

                Part("BowLeft", head, sphere, accentMaterial, new Vector3(-0.04f, 0.035f, -0.262f), new Vector3(0.06f, 0.04f, 0.03f), new Vector3(0f, 0f, 20f), false);
                Part("BowRight", head, sphere, accentMaterial, new Vector3(0.04f, 0.035f, -0.262f), new Vector3(0.06f, 0.04f, 0.03f), new Vector3(0f, 0f, -20f), false);
                Part("BowKnot", head, sphere, accentMaterial, new Vector3(0f, 0.035f, -0.262f), Vector3.one * 0.035f, Vector3.zero, false);
            }
        }

        private void BuildTorso(bool female)
        {
            Material vestMat = MakeMaterial(new Color(0.80f, 1f, 0.12f), 0.2f, 0.45f);
            Material stripeMat = MakeMaterial(new Color(0.88f, 0.92f, 1f), 0.4f, 0.25f);
            Material packMat = MakeMaterial(new Color(0.20f, 0.22f, 0.26f), 0.15f, 0f);
            Material buckleMat = MakeMaterial(new Color(1f, 0.82f, 0.18f), 0.5f, 0f);
            Material beltMat = MakeMaterial(new Color(0.34f, 0.22f, 0.12f), 0.3f, 0f);

            // Scarf between the head and the body.
            Part("Scarf", torso, cube, accentMaterial, new Vector3(0f, 0.32f, 0f), new Vector3(0.30f, 0.08f, 0.20f), Vector3.zero, true);

            // High-visibility vest: two straps and a reflective stripe.
            Part("VestStrap", torso, cube, vestMat, new Vector3(0.125f, 0f, 0f), new Vector3(0.075f, 0.60f, 0.275f), Vector3.zero, true);
            Part("VestStrap", torso, cube, vestMat, new Vector3(-0.125f, 0f, 0f), new Vector3(0.075f, 0.60f, 0.275f), Vector3.zero, true);
            Part("VestStripe", torso, cube, stripeMat, new Vector3(0f, female ? -0.06f : -0.10f, 0f), new Vector3(0.455f, 0.05f, 0.275f), Vector3.zero, true);

            // Belt.
            float beltY = female ? -0.235f : -0.245f;
            Part("Belt", torso, cube, beltMat, new Vector3(0f, beltY, 0f), new Vector3(0.455f, 0.045f, 0.275f), Vector3.zero, false);
            Part("BeltBuckle", torso, cube, buckleMat, new Vector3(0f, beltY, 0.14f), new Vector3(0.06f, 0.05f, 0.012f), Vector3.zero, false);

            // Recycling badge on the chest (a sprite; rotated so it reads correctly from the front).
            GameObject badge = new GameObject(StylePrefix + "Badge");
            badge.transform.SetParent(torso, false);
            badge.transform.localPosition = new Vector3(0f, 0.13f, 0.1335f);
            badge.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            badge.transform.localScale = Vector3.one * 0.17f;
            SpriteRenderer sr = badge.AddComponent<SpriteRenderer>();
            sr.sprite = UITheme.BadgeSprite();
            sr.sortingOrder = 1;
            built.Add(badge);

            // Backpack details.
            Part("PackFlap", torso, cube, packMat, new Vector3(0f, 0.13f, -0.268f), new Vector3(0.30f, 0.10f, 0.02f), Vector3.zero, false);
            Part("PackBuckle", torso, cube, buckleMat, new Vector3(0f, 0.09f, -0.282f), new Vector3(0.05f, 0.04f, 0.012f), Vector3.zero, false);
            Part("PackStripe", torso, cube, stripeMat, new Vector3(0f, -0.06f, -0.264f), new Vector3(0.345f, 0.04f, 0.012f), Vector3.zero, false);

            // Skirt (female): flares out from the hips, in a darker shade of the skin color.
            if (female)
            {
                Part("Skirt", torso, ProceduralShapes.Frustum(0.215f, 0.30f, 0.19f, 14), skirtMaterial,
                    new Vector3(0f, -0.27f, 0f), new Vector3(1f, 1f, 0.85f), Vector3.zero, true);
            }
        }

        private void BuildArm(Transform arm)
        {
            Material gloveMat = MakeMaterial(new Color(0.95f, 0.95f, 0.95f), 0.2f, 0f);
            Material cuffMat = MakeMaterial(new Color(0.88f, 0.92f, 1f), 0.4f, 0.25f);

            Part("Glove", arm, cube, gloveMat, new Vector3(0f, -0.43f, 0f), new Vector3(0.145f, 0.115f, 0.145f), Vector3.zero, false);
            Part("Cuff", arm, cube, cuffMat, new Vector3(0f, -0.36f, 0f), new Vector3(0.13f, 0.03f, 0.13f), Vector3.zero, false);
        }

        private void BuildLeg(Transform leg, bool female)
        {
            Material bootMat = MakeMaterial(new Color(0.34f, 0.22f, 0.12f), 0.2f, 0f);
            Material soleMat = MakeMaterial(new Color(0.10f, 0.10f, 0.11f), 0.1f, 0f);

            if (!female)
            {
                Material padMat = MakeMaterial(new Color(0.22f, 0.25f, 0.30f), 0.3f, 0f);
                Part("KneePad", leg, cube, padMat, new Vector3(0f, -0.19f, 0f), new Vector3(0.17f, 0.10f, 0.18f), Vector3.zero, false);
            }

            Part("Boot", leg, cube, bootMat, new Vector3(0f, -0.445f, 0.045f), new Vector3(0.185f, 0.15f, 0.26f), Vector3.zero, false);
            Part("Sole", leg, cube, soleMat, new Vector3(0f, -0.515f, 0.045f), new Vector3(0.19f, 0.035f, 0.27f), Vector3.zero, false);
        }

        /// <summary>
        /// A black trash sack on the character's back (with a recycling badge, bulging sides,
        /// a tied knot and two ears). It is small when empty and grows as the bag fills.
        /// </summary>
        private void BuildSack()
        {
            Material bagMat = MakeMaterial(new Color(0.10f, 0.11f, 0.14f), 0.55f, 0f);
            Material darkMat = MakeMaterial(new Color(0.21f, 0.22f, 0.26f), 0.45f, 0f); // a lighter gray-black, so the shapes show
            Material tieMat = MakeMaterial(new Color(1f, 0.82f, 0.18f), 0.3f, 0f);

            GameObject root = new GameObject(StylePrefix + "Sack");
            root.transform.SetParent(torso, false);
            root.transform.localPosition = new Vector3(0f, -0.10f, -0.35f);
            root.transform.localScale = Vector3.one * sackScale;
            built.Add(root);
            sack = root.transform;
            Transform r = root.transform;

            // Body with bulging sides and a heavy bottom (so it does not look like a plain ball).
            Part("SackBody", r, sphere, bagMat, Vector3.zero, new Vector3(0.30f, 0.34f, 0.24f), Vector3.zero, true);
            Part("SackBulgeL", r, sphere, bagMat, new Vector3(-0.10f, -0.05f, 0f), new Vector3(0.16f, 0.20f, 0.15f), Vector3.zero, true);
            Part("SackBulgeR", r, sphere, bagMat, new Vector3(0.10f, -0.05f, 0f), new Vector3(0.16f, 0.20f, 0.15f), Vector3.zero, true);
            Part("SackBottom", r, sphere, darkMat, new Vector3(0f, -0.14f, 0f), new Vector3(0.22f, 0.12f, 0.19f), Vector3.zero, false);

            // Tied top: a knot, a yellow tie and two ears.
            Part("SackKnot", r, ProceduralShapes.Frustum(0.02f, 0.07f, 0.10f, 10), darkMat, new Vector3(0f, 0.27f, 0f), Vector3.one, Vector3.zero, true);
            Part("SackTie", r, cube, tieMat, new Vector3(0f, 0.215f, 0f), new Vector3(0.09f, 0.02f, 0.09f), Vector3.zero, false);
            Part("SackEarL", r, sphere, darkMat, new Vector3(-0.035f, 0.305f, 0f), new Vector3(0.05f, 0.09f, 0.04f), new Vector3(0f, 0f, 25f), false);
            Part("SackEarR", r, sphere, darkMat, new Vector3(0.035f, 0.305f, 0f), new Vector3(0.05f, 0.09f, 0.04f), new Vector3(0f, 0f, -25f), false);

            // Recycling badge on the back of the sack (seen when the character walks away from the camera).
            GameObject badge = new GameObject(StylePrefix + "SackBadge");
            badge.transform.SetParent(r, false);
            badge.transform.localPosition = new Vector3(0f, 0.01f, -0.128f);
            badge.transform.localScale = Vector3.one * 0.22f;
            SpriteRenderer sr = badge.AddComponent<SpriteRenderer>();
            sr.sprite = UITheme.BadgeSprite();
            sr.sortingOrder = 1;
            built.Add(badge);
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

            built.Add(go);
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
    }
}
