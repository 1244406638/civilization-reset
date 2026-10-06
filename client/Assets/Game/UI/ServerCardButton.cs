using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationReset
{
    // A pooled card may change identity during a drag. Only click the card actually pressed.
    public sealed class ServerCardButton : Button
    {
        public string BoundId;
        public System.Action<MoveDirection> Navigate;
        public override void OnMove(AxisEventData data){if(IsActive()&&IsInteractable()&&Navigate!=null){Navigate(data.moveDir);data.Use();}else base.OnMove(data);}
        private string pressedId;
        private Vector2 pressedPosition;
        public override void OnPointerDown(PointerEventData data){pressedId=BoundId;pressedPosition=data.position;base.OnPointerDown(data);}
        public override void OnPointerClick(PointerEventData data)
        {
            float threshold=EventSystem.current?EventSystem.current.pixelDragThreshold:10;
            if(pressedId!=BoundId||data.dragging||(data.position-pressedPosition).sqrMagnitude>threshold*threshold)return;
            base.OnPointerClick(data);
        }
    }
}
