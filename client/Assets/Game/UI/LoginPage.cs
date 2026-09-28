using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    // No production policy documents have been supplied. Consent must stay false.
    public sealed partial class LoginPage : MonoBehaviour
    {
        private bool prepared, policyOpen;
        private string kind="用户协议";
        private void Start(){Prepare();
#if UNITY_EDITOR
            if(!GetComponent<LocalApiTest>())gameObject.AddComponent<LocalApiTest>();
#endif
        }
        public void Prepare(){if(prepared)return;prepared=true;reader=new PolicyReader(transform,()=>Handle("PolicyBack"),()=>Handle("PolicyRetry"));SetPolicy(false);}
        private void SetText(string id,string value){var child=transform.Find(id);if(child){var text=child.GetComponentInChildren<Text>(true);if(text)text.text=value;}}
        private void SetPolicy(bool visible){
            policyOpen=visible;
            foreach(Transform child in transform){
                if(child==reader.Root||child==compactRoot)continue;
                if(child.name=="ModalScrim"||child.name.StartsWith("Policy")&&child.name!="PolicyConjunction")child.gameObject.SetActive(false);
                else foreach(var button in child.GetComponentsInChildren<Button>(true))button.interactable=!visible;
            }
            if(!visible)reader.Close();RefreshLayout();
        }
        public void TestPolicy(string title,string body,string version=""){
            Prepare();kind=title;SetPolicy(true);reader.Open(title,body,version,true);RefreshLayout();
        }
        public void TestHint(string value){SetText("StatusHint",value);}
        public bool Handle(string id){
            Prepare();
            if(policyOpen && id!="PolicyClose" && id!="PolicyBack" && id!="PolicyRetry")return true;
#if UNITY_EDITOR
            var test=GetComponent<LocalApiTest>();
            if(test && test.Handle(id))return true;
#endif
            Prepare();
            if(id=="PolicyClose"||id=="PolicyBack"){SetPolicy(false);return true;}
            if(id=="PolicyRetry"){reader.Open(kind,"正式协议尚未配置，当前无法加载。请返回登录。","",false);RefreshLayout();return true;}
            if(policyOpen)return true;
            if(id=="TermsLink"||id=="PrivacyLink"||id=="ConsentCheckbox"){
                kind=id=="PrivacyLink"?"隐私政策":"用户协议";SetPolicy(true);reader.Open(kind,"正式协议尚未配置，当前无法加载。请返回登录。","",false);RefreshLayout();return true;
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

