using System.Collections.Generic;
using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Soft low-poly clouds that drift slowly across the sky, in the color of the current sky look.
    /// They stay far away and high, so they only decorate the sky: they never cast shadows and
    /// never get in the way.
    /// </summary>
    public class ParkClouds : MonoBehaviour
    {
        private const float WrapDistance = 150f;

        private class Cloud
        {
            public Transform transform;
            public float speed;
        }

        private readonly List<Cloud> clouds = new List<Cloud>();

        public static void Create(Transform parent, SkyPreset preset)
        {
            GameObject go = new GameObject("Style_Clouds");
            go.transform.SetParent(parent, false);
            go.AddComponent<ParkClouds>().Build(preset);
        }

        private void Build(SkyPreset preset)
        {
            Shader standard = Shader.Find("Standard");
            Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if (standard == null || sphere == null) return;

            // A little self-lit, so the shaded side of a cloud is not dark.
            Material mat = new Material(standard);
            mat.color = preset.CloudColor;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", preset.CloudColor * 0.45f);

            System.Random rng = new System.Random(); // a different sky every game

            for (int i = 0; i < preset.CloudCount; i++)
            {
                float angle = Range(rng, 0f, 6.2832f);
                float distance = Range(rng, 75f, 120f);
                float height = Range(rng, preset.CloudHeightMin, preset.CloudHeightMax);
                float width = Range(rng, 22f, 40f);

                int puffs = rng.Next(6, 10);
                CombineInstance[] combine = new CombineInstance[puffs];
                for (int p = 0; p < puffs; p++)
                {
                    float size = Range(rng, width * 0.22f, width * 0.38f);
                    Vector3 offset = new Vector3(
                        Range(rng, -width * 0.5f, width * 0.5f),
                        size * 0.15f * Range(rng, 0f, 1f),
                        Range(rng, -width * 0.22f, width * 0.22f));

                    combine[p].mesh = sphere;
                    combine[p].transform = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(size, size * 0.5f, size * 0.8f));
                }

                Mesh mesh = new Mesh();
                mesh.CombineMeshes(combine, true, true);

                GameObject go = new GameObject("Cloud");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // clouds must not shadow the park
                mr.receiveShadows = false;

                Cloud cloud = new Cloud();
                cloud.transform = go.transform;
                cloud.speed = Range(rng, 1.0f, 2.5f);
                clouds.Add(cloud);
            }
        }

        private void Update()
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                Transform t = clouds[i].transform;
                if (t == null) continue;

                Vector3 pos = t.position;
                pos.x += clouds[i].speed * Time.deltaTime;
                if (pos.x > WrapDistance) pos.x = -WrapDistance;
                t.position = pos;
            }
        }

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
