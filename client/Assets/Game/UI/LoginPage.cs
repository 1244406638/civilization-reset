using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    // Formal consent is supplied only by the platform controller after approved policies load.
    public sealed partial class LoginPage : MonoBehaviour
    {
        private bool prepared, policyOpen;
        private string utilityKind;
        public bool ReduceMotion {get;private set;}
        private bool errorOpen,waiting;private string errorCode;
        public bool IsWaiting=>waiting;
        public bool PolicyVisible=>policyOpen;
        public System.Action<string> PreviewAction;
        private Sprite consentVisual,loginDisabled,attention;private bool consentAttention;
        public void ClearConsentAttention(){consentAttention=false;}
        public void SetConsentDisplay(bool value){consentAttention=false;var image=transform.Find("ConsentCheckbox").GetComponentInChildren<Image>(true);if(consentVisual){if(Application.isPlaying)Destroy(consentVisual);else DestroyImmediate(consentVisual);}var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI02/checkbox_"+(value?"checked":"unchecked"));consentVisual=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);image.sprite=consentVisual;previewConsent=value;}
        private bool previewConsent;
        private void OnDestroy(){DisposeCompactArt();if(attention){if(Application.isPlaying)Destroy(attention);else DestroyImmediate(attention);}if(consentVisual){if(Application.isPlaying)Destroy(consentVisual);else DestroyImmediate(consentVisual);}}
        private string kind="用户协议";
        private void Start(){Prepare();
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            if(!GetComponent<LocalApiTest>())gameObject.AddComponent<LocalApiTest>();
#elif UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(!GetComponent<DesktopLoginPage>())gameObject.AddComponent<DesktopLoginPage>();
#elif UNITY_WEBGL
            if(!GetComponent<WechatLoginPage>())gameObject.AddComponent<WechatLoginPage>();
#endif
        }
        public void Prepare(){if(prepared)return;prepared=true;reader=new PolicyReader(transform,()=>Handle("PolicyBack"),()=>Handle("PolicyRetry"));SetPolicy(false);}
        private void SetText(string id,string value){var child=transform.Find(id);if(child){var text=child.GetComponentInChildren<Text>(true);if(text)text.text=value;}}
        private void SetPolicy(bool visible){
            policyOpen=visible;if(!visible)utilityKind=null;
            foreach(Transform child in transform){
                if(child==reader.Root||child==compactRoot)continue;
                if(child.name=="ModalScrim"||child.name.StartsWith("Policy")&&child.name!="PolicyConjunction")child.gameObject.SetActive(false);
                else foreach(var button in child.GetComponentsInChildren<Button>(true))button.interactable=!visible;
            }
            if(!visible)reader.Close();SyncInput();RefreshLayout();
        }
        public void TestPolicy(string title,string body,string version=""){
            Prepare();errorOpen=false;kind=title;SetPolicy(true);reader.Open(title,body,version,true);RefreshLayout();
        }
        public void TestHint(string value){SetText("StatusHint",value);var hint=transform.Find("StatusHint").GetComponentInChildren<Text>();hint.color=new Color(.34f,.46f,.56f);}
        public void RequireConsent(){consentAttention=true;if(!attention){var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI02/checkbox_attention");attention=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);}transform.Find("ConsentCheckbox").GetComponentInChildren<Image>().sprite=attention;TestHint("请先勾选下方协议");transform.Find("StatusHint").GetComponentInChildren<Text>().color=new Color(.65f,.27f,.18f);}
        public void SetWaiting(bool value,string phase="verifying",bool success=false){
            Prepare();waiting=value;var loginButton=transform.Find("LoginButton").GetComponentInChildren<Button>();var sprites=loginButton.spriteState;if(!loginDisabled)loginDisabled=sprites.disabledSprite;sprites.disabledSprite=value?((Image)loginButton.targetGraphic).sprite:loginDisabled;loginButton.spriteState=sprites;SetText("LoginLabel",success?"登录成功":value?"正在登录":GetComponent<WechatLoginPage>()?"微信登录":"测试登录");
            if(value)TestHint(success?"登录成功，正在进入服务器选择…":phase=="awaiting_platform"?"请完成平台授权…":phase=="restoring"?"正在恢复登录，请稍候…":"正在验证账号，请稍候…");
            SyncInput();
        }
        private void SyncInput(){foreach(Transform child in transform){if(child==reader.Root||child==compactRoot)continue;foreach(var button in child.GetComponentsInChildren<Button>(true))button.interactable=!waiting&&!policyOpen;}}
        public void ShowPolicyStatus(string title,bool loading){Prepare();errorOpen=false;kind=title;SetPolicy(true);reader.Open(title,loading?"正在加载协议，请稍候…":"协议加载失败，请检查连接后重试。","",false);reader.ConfigureStatus(GetComponent<WechatLoginPage>()?"正式协议未就绪时不能登录":"仅本地测试 · 非正式协议",!loading,"返回登录","重新加载",false,true);RefreshLayout();}
        public void ShowFailure(string code){
            Prepare();errorOpen=false;SetPolicy(false);SetWaiting(false);errorCode=code;
            if(code=="CANCELLED"){TestHint("已取消登录，可重新尝试。");return;}
            if(code=="LEGAL_VERSION_CHANGED"){TestHint("协议已有更新，请重新加载并勾选。");return;}
            string message=code=="SESSION_REPLACED"?"账号已在其他设备登录，请重新登录。":code=="NETWORK"?"网络连接中断，请稍后重试。":code=="TIMEOUT"?"连接超时，请稍后重试。":code=="AUTH_EXPIRED"?"登录状态已失效，请重新登录。":code=="ACCOUNT_RESTRICTED"?"当前账号暂时无法登录。":code=="UNSUPPORTED_PLATFORM"?"当前环境暂不支持此登录方式。":"暂时无法登录，请稍后重试。";
            SetPolicy(true);errorOpen=true;reader.Open("登录暂时未成功",message,"",false);reader.ConfigureStatus("你的角色资料不会因此丢失。",true,"返回登录",code=="ACCOUNT_RESTRICTED"||code=="UNSUPPORTED_PLATFORM"?"查看帮助":"重新登录",true);RefreshLayout();
        }
        public bool Handle(string id){
            Prepare();
            if(utilityKind!=null){
                if(id=="PolicyBack"||id=="PolicyClose"){utilityKind=null;SetPolicy(false);}
                else if(id=="PolicyRetry"&&utilityKind=="Toolbar_settings"){ReduceMotion=!ReduceMotion;reader.ConfigureStatus("仅本次登录页生效",true,"返回登录","减少动态："+(ReduceMotion?"开启":"关闭"));RefreshLayout();}
                return true;
            }
            if(errorOpen){if(id=="PolicyBack"||id=="PolicyClose"){errorOpen=false;SetPolicy(false);}else if(id=="PolicyRetry"){errorOpen=false;SetPolicy(false);if(errorCode=="ACCOUNT_RESTRICTED"||errorCode=="UNSUPPORTED_PLATFORM"){TestPolicy("登录帮助","请检查当前平台是否支持登录。账号问题请通过项目官方支持渠道处理。","help");}else Handle("LoginButton");}return true;}
            if(waiting&&id!="PolicyBack"&&id!="PolicyClose")return true;
            if(PreviewAction!=null&&(!policyOpen||id=="PolicyRetry")&&id!="PolicyBack"&&id!="PolicyClose"){PreviewAction(id);return true;}
            if(policyOpen && id!="PolicyClose" && id!="PolicyBack" && id!="PolicyRetry")return true;
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            var test=GetComponent<LocalApiTest>();
            if(test && test.Handle(id))return true;
#endif
            var desktop=GetComponent<DesktopLoginPage>();if(desktop&&desktop.Handle(id))return true;var platform=GetComponent<WechatLoginPage>();if(platform&&platform.Handle(id))return true;
            Prepare();
            if(id=="PolicyClose"||id=="PolicyBack"){SetPolicy(false);return true;}
            if(id=="PolicyRetry"){reader.Open(kind,"正式协议尚未配置，当前无法加载。请返回登录。","",false);RefreshLayout();return true;}
            if(policyOpen)return true;
            if(id=="Toolbar_settings"||id=="Toolbar_notice"||id=="Toolbar_help"){
                utilityKind=id;SetPolicy(true);bool settings=id=="Toolbar_settings";
                reader.Open(settings?"登录设置":id=="Toolbar_notice"?"公告":"登录帮助",settings?"减少动态可停止登录等待指示的旋转，不会停止登录请求。":id=="Toolbar_notice"?"登录后可查看最新公告。":"请先阅读协议并显式勾选，再进行登录。连接失败可重试；取消授权后可重新登录。当前测试身份不代表正式平台认证。","",false);
                reader.ConfigureStatus(settings?"仅本次登录页生效":"",settings,"返回登录","减少动态："+(ReduceMotion?"开启":"关闭"));RefreshLayout();return true;
            }
            if(id=="TermsLink"||id=="PrivacyLink"||id=="ConsentCheckbox"){
                kind=id=="PrivacyLink"?"隐私政策":"用户协议";SetPolicy(true);reader.Open(kind,"正式协议尚未配置，当前无法加载。请返回登录。","",false);RefreshLayout();return true;
            }
            if(id=="LoginButton"){
                RequireConsent();
                SetText("StatusHint","请先阅读并同意正式协议");
                var hint=transform.Find("StatusHint").GetComponentInChildren<Text>();hint.color=new Color(.65f,.27f,.18f);
                return true;
            }
            return false;
        }
    }
}
