using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace CivilizationReset {
    public sealed class WechatLoginPage : MonoBehaviour {
        [Serializable] sealed class Policy {public WechatLoginClient.Agreements agreement_versions;public string terms,privacy;}
        [Serializable] sealed class Envelope {public Policy data;public string code;}
        [Serializable] sealed class Build {public int client_build;}
        LoginPage page;WechatLoginClient client;Policy policy;UnityWebRequest request;
        bool busy,consent,routed,paused,focused=true;int generation;string reading;
        public bool HasConsent=>consent;
        void Start(){
            page=GetComponent<LoginPage>();page.Prepare();
            var host=new GameObject("Wechat login "+Guid.NewGuid().ToString("N"));host.transform.SetParent(transform,false);client=host.AddComponent<WechatLoginClient>();
            page.SetWaiting(false);StartCoroutine(LoadPolicy());
        }
        IEnumerator LoadPolicy(){
            if(busy||routed||paused||!focused)yield break;
            int epoch=++generation;busy=true;policy=null;consent=false;page.SetConsentDisplay(false);page.TestHint("正在读取用户协议与隐私政策…");
            string url;if(!ServiceEndpoint.TryUrl("/v1/auth/policies",out url)){busy=false;page.TestHint(ServiceEndpoint.ConfigurationError);yield break;}
            using(var r=UnityWebRequest.Get(url)){
                request=r;r.timeout=8;r.redirectLimit=0;yield return DesktopTransport.Send(r);
                if(epoch!=generation)yield break;
                Envelope value=null;try{value=JsonUtility.FromJson<Envelope>(r.downloadHandler.text);}catch{}
                request=null;busy=false;
                if(r.result==UnityWebRequest.Result.Success&&value!=null&&value.data!=null&&value.data.agreement_versions!=null&&!string.IsNullOrWhiteSpace(value.data.terms)&&!string.IsNullOrWhiteSpace(value.data.privacy)&&!string.IsNullOrWhiteSpace(value.data.agreement_versions.terms)&&!string.IsNullOrWhiteSpace(value.data.agreement_versions.privacy))policy=value.data;
                if(policy==null){page.TestHint("正式协议暂不可用，请稍后重试。");if(reading!=null)page.ShowPolicyStatus(reading,false);yield break;}
                page.TestHint("请阅读并勾选用户协议与隐私政策，再使用微信登录。");if(reading!=null)OpenPolicy();
            }
        }
        void OpenPolicy(){page.TestPolicy(reading,reading=="隐私政策"?policy.privacy:policy.terms,reading=="隐私政策"?policy.agreement_versions.privacy:policy.agreement_versions.terms);}
        public bool Handle(string id){
            if(id!="ConsentCheckbox"&&id!="TermsLink"&&id!="PrivacyLink"&&id!="LoginButton"&&id!="PolicyRetry")return false;
            if(page==null||busy||routed||paused||!focused)return true;
            if(id=="TermsLink"||id=="PrivacyLink")reading=id=="PrivacyLink"?"隐私政策":"用户协议";
            if(policy==null||id=="PolicyRetry"){reading=reading??"用户协议";page.ShowPolicyStatus(reading,true);StartCoroutine(LoadPolicy());return true;}
            if(id=="TermsLink"||id=="PrivacyLink"){OpenPolicy();return true;}
            if(id=="ConsentCheckbox"){consent=!consent;page.SetConsentDisplay(consent);return true;}
            if(id=="LoginButton"){
                if(!consent){page.RequireConsent();return true;}
                int build=0;try{build=JsonUtility.FromJson<Build>(Resources.Load<TextAsset>("BootstrapConfig").text).client_build;}catch{}
                busy=true;page.SetWaiting(true,"awaiting_platform");int epoch=++generation;
                if(!client.Begin(policy.agreement_versions,build,(session,error)=>{
                    if(epoch!=generation||!isActiveAndEnabled)return;
                    busy=false;page.SetWaiting(false);
                    if(session==null){if(error=="AGREEMENT_REQUIRED"){policy=null;consent=false;page.SetConsentDisplay(false);page.ShowFailure("LEGAL_VERSION_CHANGED");}else page.ShowFailure(error=="UNSUPPORTED_PLATFORM"?error:error=="TIMEOUT"?error:"NETWORK");return;}
                    DevelopmentSession.AcceptWechat(session);routed=true;ServerSelectPage.Open(GetComponent<BootPage>(),session.token);
                })){busy=false;page.SetWaiting(false);}
            }
            return true;
        }
        void Suspend(){generation++;if(request!=null)request.Abort();request=null;if(client)client.Cancel();StopAllCoroutines();busy=false;consent=false;policy=null;if(page){page.SetWaiting(false);page.SetConsentDisplay(false);}}
        void OnDisable(){Suspend();}
        void OnApplicationPause(bool value){paused=value;Suspend();if(!paused&&focused&&isActiveAndEnabled&&!routed&&page)StartCoroutine(LoadPolicy());}
        void OnApplicationFocus(bool value){focused=value;Suspend();if(focused&&!paused&&isActiveAndEnabled&&!routed&&page)StartCoroutine(LoadPolicy());}
    }
}
