using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// Makes a button grow slightly when hovered and shrink when pressed.
    /// Uses unscaled time, so it also works while the game is paused.
    /// </summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float HoverScale = 1.07f;
        private const float PressScale = 0.95f;

        private Vector3 baseScale = Vector3.one;
        private float current = 1f;
        private bool hover;
        private bool pressed;
        private Selectable selectable;

        private void Awake()
        {
            baseScale = transform.localScale;
            selectable = GetComponent<Selectable>();
        }

        private void OnEnable()
        {
            hover = false;
            pressed = false;
            current = 1f;
            transform.localScale = baseScale;
        }

        private void OnDisable()
        {
            transform.localScale = baseScale;
        }

        private void Update()
        {
            float target = 1f;
            if (selectable == null || selectable.interactable)
            {
                if (pressed) target = PressScale;
                else if (hover) target = HoverScale;
            }

            if (Mathf.Abs(current - target) < 0.001f)
            {
                if (current != target)
                {
                    current = target;
                    transform.localScale = baseScale * current;
                }
                return;
            }

            current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = baseScale * current;
        }

        public void OnPointerEnter(PointerEventData eventData) { hover = true; }
        public void OnPointerExit(PointerEventData eventData) { hover = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    }
}
