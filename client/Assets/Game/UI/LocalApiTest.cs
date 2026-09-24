#if UNITY_EDITOR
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
        [Serializable] private class Session { public string token,mode; }
        [Serializable] private class Entry { public string id,name,status; }
        [Serializable] private class Servers { public Entry[] servers; }
        private Policy policy;
        private bool consent,busy;
        private UnityWebRequest active;
        private LoginPage page;
        private Sprite check;
        private Sprite uncheckedSprite;
        private const string BaseUrl="http://127.0.0.1:8787";
        private void Start(){
            page=GetComponent<LoginPage>();
            transform.Find("LoginLabel").GetComponentInChildren<Text>().text="测试登录";
            uncheckedSprite=transform.Find("ConsentCheckbox").GetComponentInChildren<Image>().sprite;
            StartCoroutine(LoadPolicy());
        }
        private IEnumerator LoadPolicy(){
            if(busy)yield break;busy=true;consent=false;UpdateCheck();page.TestHint("正在获取本地测试协议…");
            using(var r=UnityWebRequest.Get(BaseUrl+"/policies")){
                active=r;r.timeout=8;yield return r.SendWebRequest();
                if(r.result==UnityWebRequest.Result.Success){
                    try{policy=JsonUtility.FromJson<Policy>(r.downloadHandler.text);}catch{policy=null;}
                }else policy=null;
                if(policy==null||policy.is_production_document||policy.allow_publish||string.IsNullOrEmpty(policy.version)||string.IsNullOrEmpty(policy.terms)||string.IsNullOrEmpty(policy.privacy))policy=null;
            }
            active=null;busy=false;page.TestHint(policy==null?"本地协议加载失败，点击勾选框重试":"本地测试：请阅读并勾选测试协议");
        }
        public bool Handle(string id){
            if(id!="ConsentCheckbox"&&id!="TermsLink"&&id!="PrivacyLink"&&id!="LoginButton"&&id!="PolicyRetry")return false;
            if(busy)return true;
            if(policy==null){StartCoroutine(LoadPolicy());return true;}
            if(id=="TermsLink"||id=="PrivacyLink"){
                page.TestPolicy(id=="TermsLink"?"测试用户协议":"测试隐私说明",id=="TermsLink"?policy.terms:policy.privacy);return true;
            }
            if(id=="ConsentCheckbox"){consent=!consent;UpdateCheck();page.TestHint(consent?"已勾选测试协议，可以测试登录":"本地测试：请阅读并勾选测试协议");return true;}
            if(id=="LoginButton"){
                if(!consent)page.TestHint("请先勾选测试协议");else StartCoroutine(Login());return true;
            }
            return true;
        }
        private void UpdateCheck(){
            var image=transform.Find("ConsentCheckbox").GetComponentInChildren<Image>();
            if(consent&&!check){var t=Resources.Load<Texture2D>("UI02/checkbox_checked");check=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);}
            image.sprite=consent?check:uncheckedSprite;
        }
        private IEnumerator Login(){
            busy=true;page.TestHint("正在登录本地测试服务…");
            using(var r=new UnityWebRequest(BaseUrl+"/dev/login","POST")){
                active=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"acknowledge_test_mode\":true,\"policy_version\":\""+policy.version+"\"}"));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");r.timeout=8;
                yield return r.SendWebRequest();
                if(r.result!=UnityWebRequest.Result.Success){if(r.responseCode==409){policy=null;consent=false;UpdateCheck();}Fail();yield break;}
                Session session=null;try{session=JsonUtility.FromJson<Session>(r.downloadHandler.text);}catch{}
                if(session==null||session.mode!="local-test"||string.IsNullOrEmpty(session.token)){Fail();yield break;}
                using(var list=UnityWebRequest.Get(BaseUrl+"/servers")){
                    active=list;list.SetRequestHeader("Authorization","Bearer "+session.token);list.timeout=8;yield return list.SendWebRequest();
                    if(list.result!=UnityWebRequest.Result.Success){Fail();yield break;}
                    Servers data=null;try{data=JsonUtility.FromJson<Servers>(list.downloadHandler.text);}catch{}
                    if(data==null||data.servers==null){Fail();yield break;}
                    string body=data.servers.Length==0?"暂无测试服务器。":"";
                    foreach(var entry in data.servers)body+=entry.name+"  ["+entry.id+"]\n状态：仅接口联调，房间尚未实现\n";
                    page.TestPolicy("本地测试服务器列表",body);
                    transform.Find("PolicySubtitle").GetComponentInChildren<Text>().text="已通过本地测试登录 · 非正式服务器";
                    page.TestHint("已取得本地服务器列表");
                }
            }
            active=null;busy=false;
        }
        private void Fail(){active=null;busy=false;page.TestHint("请求失败，请检查本地服务后重试");}
        private void OnDisable(){if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;}
        private void OnDestroy(){if(check)Destroy(check);}
    }
}
#endif
