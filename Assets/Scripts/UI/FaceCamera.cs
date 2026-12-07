using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>Keeps an object (like a glow sprite) turned toward the camera.</summary>
    public class FaceCamera : MonoBehaviour
    {
        private Camera cam;

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
