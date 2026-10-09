using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationReset
{
    public sealed class PrototypeJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        public RectTransform Knob;
        public RectTransform Center;
        private bool inputEnabled=true;
        public bool InputEnabled { get { return inputEnabled; } set { inputEnabled=value;if(!value)ResetInput(); } }
        public Vector2 Value { get; private set; }
        private int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e) { if (!InputEnabled || pointer != int.MinValue) return; pointer = e.pointerId; OnDrag(e); }
        public void OnDrag(PointerEventData e)
        {
            if (!InputEnabled || pointer != e.pointerId) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Center?Center:(RectTransform)transform, e.position, e.pressEventCamera, out local);
            Value = Vector2.ClampMagnitude(local / 75f, 1);
            Knob.anchoredPosition = Value * 75;
        }
        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) ResetInput(); }
        public void OnCancel(BaseEventData e) { ResetInput(); }
        public void ResetInput() { pointer = int.MinValue; Value = Vector2.zero; if (Knob) Knob.anchoredPosition = Vector2.zero; }
        private void OnApplicationFocus(bool focus){if(!focus)ResetInput();}
        private void OnApplicationPause(bool paused){if(paused)ResetInput();}
        private void OnDisable() { ResetInput(); }
    }
}
