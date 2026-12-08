using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Core;

namespace TrashRush.UI
{
    /// <summary>Creates the ParkBirds automatically every time the game scene loads.</summary>
    public static class ParkBirdsBootstrap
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
                if (roots[i].name == "ParkBirds") return;
            }

            new GameObject("ParkBirds").AddComponent<ParkBirds>();
        }
    }

    /// <summary>
    /// A few small low-poly birds that fly in lazy circles over the park, flapping and gliding.
    /// The bird calls of the Soundscape come from these birds (the sound is 3D, so you hear it from
    /// where the bird is). They never come near the ground, so they cannot get in the way.
    /// To have no birds (and no bird calls at all), set BirdCount to 0.
    /// </summary>
    public class ParkBirds : MonoBehaviour
    {
        private const int BirdCount = 6;

        private class Bird
        {
            public Transform root;
            public Transform wingLeft;
            public Transform wingRight;
            public AudioSource audio;

            public float centerX;
            public float centerZ;
            public float radiusX;
            public float radiusZ;
            public float height;
            public float angle;
            public float angularSpeed; // radians per second (the sign sets the direction)
            public float flapSpeed;
            public float phase;
        }

        private static readonly Color[] BirdColors =
        {
            new Color(0.25f, 0.50f, 0.95f), // blue
            new Color(0.90f, 0.25f, 0.25f), // red
            new Color(0.98f, 0.82f, 0.20f), // yellow
            new Color(0.95f, 0.95f, 0.97f), // white
            new Color(0.20f, 0.75f, 0.70f), // teal
            new Color(0.95f, 0.55f, 0.20f)  // orange
        };

        private readonly List<Bird> birds = new List<Bird>();
        private Shader standard;
        private Mesh cube;
        private Mesh sphere;

        private void Awake()
        {
            standard = Shader.Find("Standard");
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if (standard == null || cube == null || sphere == null) return;

            System.Random rng = new System.Random(9137);
            for (int i = 0; i < BirdCount; i++)
            {
                bool low = i < BirdCount / 2; // half of them fly low enough to be seen easily

                float height = low ? Range(rng, 5.5f, 7.5f) : Range(rng, 8.5f, 11f);
                float radius = low ? Range(rng, 8f, 18f) : Range(rng, 18f, 30f);
                float speed = low ? Range(rng, 3.5f, 5f) : Range(rng, 5f, 7f); // meters per second

                Bird b = BuildBird(BirdColors[i % BirdColors.Length]);
                b.height = height;
                b.centerX = Range(rng, -5f, 5f);
                b.centerZ = Range(rng, -5f, 5f);
                b.radiusX = radius;
                b.radiusZ = radius * Range(rng, 0.7f, 1f);
                b.angle = Range(rng, 0f, 6.28f);
                b.angularSpeed = (speed / radius) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                b.flapSpeed = Range(rng, 9f, 13f);
                b.phase = Range(rng, 0f, 6.28f);
                birds.Add(b);
            }
        }

        private void Update()
        {
            float t = Time.time;

            for (int i = 0; i < birds.Count; i++)
            {
                Bird b = birds[i];
                if (b.root == null) continue;

                b.angle += b.angularSpeed * Time.deltaTime;

                float cos = Mathf.Cos(b.angle);
                float sin = Mathf.Sin(b.angle);
                Vector3 position = new Vector3(
                    b.centerX + cos * b.radiusX,
                    b.height + 0.8f * Mathf.Sin(t * 0.7f + b.phase),
                    b.centerZ + sin * b.radiusZ);

                // Fly along the circle (the direction of travel follows the sign of the speed).
                float direction = Mathf.Sign(b.angularSpeed);
                Vector3 heading = new Vector3(-sin * b.radiusX, 0f, cos * b.radiusZ) * direction;
                if (heading.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(heading.normalized, Vector3.up);
                    b.root.rotation = look * Quaternion.Euler(0f, 0f, -direction * 12f); // leans into the turn
                }
                b.root.position = position;

                // Flap for a while, then glide for a while.
                float flapAmount = Mathf.Lerp(0.15f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 0.4f + b.phase));
                float flap = Mathf.Sin(t * b.flapSpeed + b.phase) * 40f * flapAmount;
                b.wingLeft.localRotation = Quaternion.Euler(0f, 0f, -flap);
                b.wingRight.localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }

        /// <summary>Plays a bird call from a random bird (3D sound: you hear it from where the bird is).</summary>
        public void Call(AudioClip clip, float volume)
        {
            if (birds.Count == 0 || clip == null) return;

            Bird b = birds[Random.Range(0, birds.Count)];
            if (b.audio == null) return;

            b.audio.pitch = Random.Range(0.9f, 1.15f);
            b.audio.PlayOneShot(clip, volume);
        }

        // ── Building a bird ─────────────────────────────────────────────
        private Bird BuildBird(Color color)
        {
            Material body = MakeMaterial(color, 0.2f);
            Material wing = MakeMaterial(new Color(color.r * 0.78f, color.g * 0.78f, color.b * 0.78f), 0.2f);
            Material beak = MakeMaterial(new Color(1f, 0.62f, 0.15f), 0.2f);

            GameObject root = new GameObject("Style_Bird");
            root.transform.SetParent(transform, false);
            root.transform.localScale = Vector3.one * 1.8f; // small birds would be hard to see from far away

            Part(root.transform, sphere, body, new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.15f, 0.34f), Vector3.zero);   // body
            Part(root.transform, sphere, body, new Vector3(0f, 0.05f, 0.18f), Vector3.one * 0.13f, Vector3.zero);          // head
            Part(root.transform, sphere, beak, new Vector3(0f, 0.04f, 0.265f), new Vector3(0.045f, 0.035f, 0.08f), Vector3.zero); // beak
            Part(root.transform, cube, wing, new Vector3(0f, 0.01f, -0.24f), new Vector3(0.10f, 0.02f, 0.16f), new Vector3(10f, 0f, 0f)); // tail

            // Wings: a pivot at the side of the body, so they flap up and down around the body.
            GameObject leftPivot = new GameObject("WingLeft");
            leftPivot.transform.SetParent(root.transform, false);
            leftPivot.transform.localPosition = new Vector3(-0.08f, 0.04f, 0f);
            Part(leftPivot.transform, cube, wing, new Vector3(-0.24f, 0f, 0f), new Vector3(0.48f, 0.025f, 0.22f), Vector3.zero);

            GameObject rightPivot = new GameObject("WingRight");
            rightPivot.transform.SetParent(root.transform, false);
            rightPivot.transform.localPosition = new Vector3(0.08f, 0.04f, 0f);
            Part(rightPivot.transform, cube, wing, new Vector3(0.24f, 0f, 0f), new Vector3(0.48f, 0.025f, 0.22f), Vector3.zero);

            AudioSource source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;                      // 3D sound
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = 70f;

            Bird bird = new Bird();
            bird.root = root.transform;
            bird.wingLeft = leftPivot.transform;
            bird.wingRight = rightPivot.transform;
            bird.audio = source;
            return bird;
        }

        private void Part(Transform parent, Mesh mesh, Material mat, Vector3 localPosition, Vector3 localScale, Vector3 localEuler)
        {
            GameObject go = new GameObject("Part");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private Material MakeMaterial(Color color, float glossiness)
        {
            Material m = new Material(standard);
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", glossiness);
            return m;
        }

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
