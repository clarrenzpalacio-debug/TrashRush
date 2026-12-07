using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Makes the leaves of a tree sway gently in the wind. The leaf parts swing around the
    /// bottom of the tree; the trunk and its collider stay still.
    /// </summary>
    public class TreeSway : MonoBehaviour
    {
        private Transform[] parts;
        private Vector3[] basePosition;
        private Quaternion[] baseRotation;
        private float amplitude;
        private float speed;
        private float phase;

        public static void Attach(GameObject tree, Transform[] leafParts, float amplitudeDegrees, float speed, float phase)
        {
            if (tree == null || leafParts == null || leafParts.Length == 0) return;
            if (tree.GetComponent<TreeSway>() != null) return;

            TreeSway sway = tree.AddComponent<TreeSway>();
            sway.parts = leafParts;
            sway.amplitude = amplitudeDegrees;
            sway.speed = speed;
            sway.phase = phase;
            sway.basePosition = new Vector3[leafParts.Length];
            sway.baseRotation = new Quaternion[leafParts.Length];
            for (int i = 0; i < leafParts.Length; i++)
            {
                sway.basePosition[i] = leafParts[i].localPosition;
                sway.baseRotation[i] = leafParts[i].localRotation;
            }
        }

        private void Update()
        {
            float t = Time.time;
            Quaternion q = Quaternion.Euler(
                Mathf.Sin(t * speed + phase) * amplitude,
                0f,
                Mathf.Cos(t * speed * 0.83f + phase) * amplitude);

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                parts[i].localPosition = q * basePosition[i];
                parts[i].localRotation = q * baseRotation[i];
            }
        }
    }
}
