using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace CivilizationReset {
    public sealed class BootPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
        private RectTransform[] labels; private bool pressed;
        public void Bind(Text[] texts){labels=System.Array.ConvertAll(texts,t=>t.rectTransform);}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&GetComponent<Button>().IsInteractable())Set(true);}
        public void OnPointerUp(PointerEventData e){Set(false);}
        public void OnPointerExit(PointerEventData e){Set(false);}
        private void OnDisable(){Set(false);}
        private void Update(){if(pressed&&!GetComponent<Button>().IsInteractable())Set(false);}
        private void Set(bool value){if(value==pressed)return;foreach(var label in labels??new RectTransform[0])if(label)label.anchoredPosition+=new Vector2(0,value?-2:2);pressed=value;}
    }
}
