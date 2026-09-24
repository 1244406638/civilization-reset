using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    // No production policy documents have been supplied. Consent must stay false.
    public sealed class LoginPage : MonoBehaviour
    {
        private bool prepared, policyOpen;
        private string kind="用户协议";
        private void Start(){Prepare();
#if UNITY_EDITOR
            if(!GetComponent<LocalApiTest>())gameObject.AddComponent<LocalApiTest>();
#endif
        }
        public void Prepare(){if(prepared)return;prepared=true;SetPolicy(false);}
        private void SetText(string id,string value){var child=transform.Find(id);if(child){var text=child.GetComponentInChildren<Text>(true);if(text)text.text=value;}}
        private void SetPolicy(bool visible){
            policyOpen=visible;
            foreach(Transform child in transform){
                if(child.name=="ModalScrim"||child.name.StartsWith("Policy")&&child.name!="PolicyConjunction")child.gameObject.SetActive(visible);
                else foreach(var button in child.GetComponentsInChildren<Button>(true))button.interactable=!visible;
            }
            SetText("PolicyTitle",kind);
        }
        public void TestPolicy(string title,string body){
            kind=title;SetPolicy(true);
            SetText("PolicySubtitle","仅本地测试 · 非正式协议");
            SetText("PolicyErrorTitle",body);
            var text=transform.Find("PolicyErrorTitle").GetComponentInChildren<Text>();text.fontSize=25;
            text.rectTransform.sizeDelta=new Vector2(820,200);
            text.rectTransform.anchoredPosition=new Vector2(550,-390);
            transform.Find("PolicyErrorIcon").gameObject.SetActive(false);
            transform.Find("PolicyErrorHint").gameObject.SetActive(false);
            transform.Find("PolicyRetry").gameObject.SetActive(false);
        }
        public void TestHint(string value){SetText("StatusHint",value);}
        public bool Handle(string id){
#if UNITY_EDITOR
            var test=GetComponent<LocalApiTest>();
            if(test && test.Handle(id))return true;
#endif
            Prepare();
            if(id=="PolicyClose"||id=="PolicyBack"){SetPolicy(false);return true;}
            if(id=="PolicyRetry"){SetText("PolicyErrorHint","正式协议尚未配置，当前无法加载。");return true;}
            if(policyOpen)return true;
            if(id=="TermsLink"||id=="PrivacyLink"||id=="ConsentCheckbox"){
                kind=id=="PrivacyLink"?"隐私政策":"用户协议";SetPolicy(true);return true;
            }
            if(id=="LoginButton"){
                SetText("StatusHint","请先阅读并同意正式协议");
                var hint=transform.Find("StatusHint").GetComponentInChildren<Text>();hint.color=new Color(.65f,.27f,.18f);
                return true;
            }
            return false;
        }
    }
}

