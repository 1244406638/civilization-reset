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
        private bool pendingPress,selectedTarget,visualReady;
        private float pressAge,selectionAge;
        private string visualId;
        private Sprite normal,selected;
        private GameObject marker;
        public bool ReduceMotion;
        public void BindVisual(Sprite normalSprite,Sprite selectedSprite,GameObject badge,bool value){
            normal=normalSprite;selected=selectedSprite;marker=badge;
            if(!visualReady||visualId!=BoundId){visualReady=true;visualId=BoundId;pendingPress=false;selectedTarget=value;selectionAge=.1f;ApplySelection();base.DoStateTransition(SelectionState.Normal,true);}
            else if(selectedTarget!=value){selectedTarget=value;selectionAge=0;if(ReduceMotion||!Application.isPlaying)ApplySelection();}
        }
        private void ApplySelection(){if(image)image.sprite=selectedTarget?selected:normal;if(marker)marker.SetActive(selectedTarget);}
        protected override void DoStateTransition(SelectionState state,bool instant){
            if(state==SelectionState.Pressed&&!instant&&!ReduceMotion){pendingPress=true;pressAge=0;return;}
            pendingPress=false;base.DoStateTransition(state,instant);
        }
        public void TickVisual(float delta){
            if(!IsActive()||!IsInteractable())return;
            if(pendingPress){pressAge+=Mathf.Max(0,delta);if(ReduceMotion||pressAge>=.08f){pendingPress=false;base.DoStateTransition(SelectionState.Pressed,true);}}
            if(visualReady&&selectionAge<.1f){selectionAge+=Mathf.Max(0,delta);if(ReduceMotion||selectionAge>=.1f)ApplySelection();}
        }
        protected override void OnDisable(){pendingPress=false;selectionAge=.1f;if(visualReady)ApplySelection();base.OnDisable();}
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
