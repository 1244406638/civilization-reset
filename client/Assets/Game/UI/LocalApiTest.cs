#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed class LocalApiTest : MonoBehaviour
    {
        [Serializable] private class Policy { public bool is_production_document,allow_publish; public string version,terms,privacy; }
        [Serializable] private class LoginRequest { public bool acknowledge_test_mode=true;public string policy_version,resume_key; }
        private Policy policy;
        private bool consent,busy,foreground=true,routeIssued;
        private int generation;private string pendingPolicy;private bool focused=true,paused;
        private UnityWebRequest active;
        private LoginPage page;
        private Sprite check;
        private Sprite uncheckedSprite;
        public bool IsBusy=>busy;
        public bool HasConsent=>consent;
        private void Start(){
            page=GetComponent<LoginPage>();
            transform.Find("LoginLabel").GetComponentInChildren<Text>().text="测试登录";
            uncheckedSprite=transform.Find("ConsentCheckbox").GetComponentInChildren<Image>().sprite;
            if(DevelopmentSession.HasSession)StartCoroutine(RestoreSession());else StartCoroutine(LoadPolicy());
            if(!string.IsNullOrEmpty(DevelopmentSession.LastError))page.ShowFailure(DevelopmentSession.LastError);
        }
        private IEnumerator RestoreSession(){
            int stamp=++generation;busy=true;page.SetWaiting(true,"restoring");string access=null;
            yield return DevelopmentSession.Restore(value=>access=value);
            if(!IsCurrent(stamp))yield break;busy=false;page.SetWaiting(false);
            if(access!=null){routeIssued=true;ServerSelectPage.Open(GetComponent<BootPage>(),access);yield break;}
            yield return LoadPolicy();if(IsCurrent(generation))page.ShowFailure(DevelopmentSession.LastError??"AUTH_EXPIRED");
        }
        private IEnumerator LoadPolicy(){
            if(!isActiveAndEnabled||busy||!foreground||routeIssued)yield break;int request=++generation;busy=true;policy=null;consent=false;UpdateCheck();page.TestHint("正在获取本地测试协议…");
            string url;if(!ServiceEndpoint.TryUrl("/policies",out url)){busy=false;if(pendingPolicy!=null&&page.PolicyVisible)page.ShowPolicyStatus(pendingPolicy,false);page.TestHint(ServiceEndpoint.ConfigurationError);yield break;}
            using(var r=UnityWebRequest.Get(url)){
                active=r;r.timeout=8;r.redirectLimit=0;yield return DesktopTransport.Send(r);
                if(!IsCurrent(request))yield break;
                if(r.result==UnityWebRequest.Result.Success){
                    try{policy=JsonUtility.FromJson<Policy>(r.downloadHandler.text);}catch{policy=null;}
                }else policy=null;
                if(policy==null||policy.is_production_document||policy.allow_publish||string.IsNullOrWhiteSpace(policy.version)||string.IsNullOrWhiteSpace(policy.terms)||string.IsNullOrWhiteSpace(policy.privacy))policy=null;
            }
            active=null;busy=false;if(pendingPolicy!=null&&page.PolicyVisible){if(policy==null)page.ShowPolicyStatus(pendingPolicy,false);else page.TestPolicy(pendingPolicy,pendingPolicy=="测试隐私说明"?policy.privacy:policy.terms,policy.version);}page.TestHint(policy==null?"本地协议加载失败，点击勾选框重试":"本地测试：请阅读并勾选测试协议");
        }
        public bool Handle(string id){
            if(id!="ConsentCheckbox"&&id!="TermsLink"&&id!="PrivacyLink"&&id!="LoginButton"&&id!="PolicyRetry")return false;
            if(!isActiveAndEnabled||busy||!foreground||routeIssued)return true;
            if(policy==null||id=="PolicyRetry"){pendingPolicy=ResolvePolicyTitle(id,pendingPolicy);page.ShowPolicyStatus(pendingPolicy,true);StartCoroutine(LoadPolicy());return true;}
            if(id=="TermsLink"||id=="PrivacyLink"){
                pendingPolicy=id=="TermsLink"?"测试用户协议":"测试隐私说明";page.TestPolicy(id=="TermsLink"?"测试用户协议":"测试隐私说明",id=="TermsLink"?policy.terms:policy.privacy,policy.version);return true;
            }
            if(id=="ConsentCheckbox"){consent=!consent;UpdateCheck();page.TestHint(consent?"已勾选测试协议，可以测试登录":"本地测试：请阅读并勾选测试协议");return true;}
            if(id=="LoginButton"){
                if(!consent)page.RequireConsent();else StartCoroutine(Login());return true;
            }
            return true;
        }
        private static string ResolvePolicyTitle(string id,string previous)=>id=="PrivacyLink"?"测试隐私说明":id=="TermsLink"?"测试用户协议":previous??"测试用户协议";
        private void UpdateCheck(){
            page.ClearConsentAttention();
            var image=transform.Find("ConsentCheckbox").GetComponentInChildren<Image>();
            if(consent&&!check){var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI02/checkbox_checked");check=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);}
            image.sprite=consent?check:uncheckedSprite;
        }
        private IEnumerator Login(){
            if(!isActiveAndEnabled||busy||!foreground||routeIssued||!consent||policy==null)yield break;
            int request=++generation;string acceptedVersion=policy.version;
            busy=true;page.SetWaiting(true);
            string url;if(!ServiceEndpoint.TryUrl("/dev/login",out url)){busy=false;page.SetWaiting(false);page.TestHint(ServiceEndpoint.ConfigurationError);yield break;}
            using(var r=new UnityWebRequest(url,"POST")){
                string key;try{key=DevelopmentIdentity.ResumeKey();}catch{busy=false;page.SetWaiting(false);page.TestHint("无法读取开发身份，请检查本机存储。");yield break;}
                active=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new LoginRequest{policy_version=acceptedVersion,resume_key=key})));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");r.timeout=8;r.redirectLimit=0;
                yield return DesktopTransport.Send(r);
                if(!IsCurrent(request))yield break;
                if(r.result!=UnityWebRequest.Result.Success){if(r.responseCode==409){policy=null;consent=false;UpdateCheck();active=null;busy=false;page.SetWaiting(false);page.ShowFailure("LEGAL_VERSION_CHANGED");}else Fail(ClassifyNetworkFailure(r.responseCode,r.error));yield break;}
                DevelopmentSession.Data session=null;try{session=JsonUtility.FromJson<DevelopmentSession.Data>(r.downloadHandler.text);}catch{}
                if(!DevelopmentSession.Valid(session)){Fail();yield break;}
                active=null;page.SetWaiting(true,success:true);yield return new WaitForSecondsRealtime(.5f);if(!IsCurrent(request))yield break;busy=false;routeIssued=true;
                DevelopmentSession.Accept(session);
                ServerSelectPage.Open(GetComponent<BootPage>(),session.token);
                yield break;
            }
        }
        private void Fail(string code="UNKNOWN"){active=null;busy=false;page.ShowFailure(code);}
        private static string ClassifyNetworkFailure(long status,string error){
            if(status==401)return "AUTH_EXPIRED";
            if(error!=null&&(error.IndexOf("timeout",StringComparison.OrdinalIgnoreCase)>=0||error.IndexOf("timed out",StringComparison.OrdinalIgnoreCase)>=0))return "TIMEOUT";
            return "NETWORK";
        }
        private bool IsCurrent(int request)=>request==generation&&foreground&&isActiveAndEnabled&&!routeIssued;
        private void Suspend(){generation++;if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;consent=false;policy=null;if(page){page.SetWaiting(false);UpdateCheck();page.Handle("PolicyClose");}}
        private void OnApplicationPause(bool value){paused=value;ForegroundChanged();}
        private void OnApplicationFocus(bool value){focused=value;ForegroundChanged();}
        private void ForegroundChanged(){bool next=focused&&!paused;if(next==foreground)return;foreground=next;Suspend();if(!page||routeIssued)return;if(!foreground)page.TestHint("登录已暂停，返回前台后重新读取测试协议。");else if(DevelopmentSession.HasSession)StartCoroutine(RestoreSession());else StartCoroutine(LoadPolicy());}
        private void OnDisable(){Suspend();}
        private void OnDestroy(){if(check)Destroy(check);}
    }
}
#endif
