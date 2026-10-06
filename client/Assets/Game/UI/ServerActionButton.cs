using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    // UI03 only. Preserve the original Button events and styling when upgrading prefab instances.
    public sealed class ServerActionButton : Button
    {
        private bool pending;
        private float age;
        private ServerSelectPage page;
        public static ServerActionButton Upgrade(Button source)
        {
            var existing=source as ServerActionButton;if(existing)return existing;
            var go=source.gameObject;var click=source.onClick;var graphic=source.targetGraphic;
            var colors=source.colors;var sprites=source.spriteState;var triggers=source.animationTriggers;
            var navigation=source.navigation;var transition=source.transition;bool interactable=source.interactable,enabled=source.enabled;
            // The UI03 prefab uses automatic navigation; listeners target page actions, not Button components.
            Object.DestroyImmediate(source);
            var button=go.AddComponent<ServerActionButton>();button.targetGraphic=graphic;button.colors=colors;button.spriteState=sprites;button.animationTriggers=triggers;
            button.navigation=navigation;button.transition=transition;button.onClick=click;button.interactable=interactable;button.enabled=enabled;
            return button;
        }
        protected override void DoStateTransition(SelectionState state,bool instant)
        {
            if(!page)page=GetComponentInParent<ServerSelectPage>();
            if(state==SelectionState.Pressed&&!instant&&page&&!page.ReduceMotion){pending=true;age=0;return;}
            pending=false;base.DoStateTransition(state,instant);
        }
        public void TickFeedback(float delta)
        {
            if(!pending)return;
            if(!page||!page.FeedbackActive||!IsActive()||!IsInteractable()){pending=false;base.DoStateTransition(SelectionState.Normal,true);return;}
            age+=Mathf.Max(0,delta);if(page.ReduceMotion||age>=.08f){pending=false;base.DoStateTransition(SelectionState.Pressed,true);}
        }
        private void Update(){TickFeedback(Time.unscaledDeltaTime);}
        protected override void OnDisable(){pending=false;base.OnDisable();}
    }
}
