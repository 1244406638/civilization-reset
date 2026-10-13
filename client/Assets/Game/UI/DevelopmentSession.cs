using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CivilizationReset
{
    // Development and WeChat credentials remain memory-only; acceptance and refresh enforce their mode.
    public sealed class DevelopmentSession : MonoBehaviour
    {
        [Serializable] public sealed class Data { public string token,access_token,refresh_token,session_id,account_id,mode;public int expires_in,refresh_expires_in; }
        [Serializable] sealed class Envelope { public Data data;public string code; }
        [Serializable] sealed class Refresh {public string refresh_token;}
        static DevelopmentSession instance;
        readonly HashSet<string> aliases=new HashSet<string>();
        Data session;float expires;bool busy;int generation;UnityWebRequest request;string pendingError;
        public static string LastError {get;private set;}
        public static string Mode=>instance&&instance.session!=null?instance.session.mode:null;
        public static bool HasSession=>instance&&instance.session!=null;
        public static IEnumerator Restore(Action<string> done){
            if(!HasSession){done(null);yield break;}
            var current=instance;string sid=current.session.session_id;
            if(!current.busy)current.StartCoroutine(current.Renew());
            while(current&&current.busy)yield return null;
            done(current&&current.session!=null&&current.session.session_id==sid?current.session.access_token:null);
        }
        public static bool Valid(Data value,string expectedMode="local-test")=>value!=null&&(expectedMode=="local-test"||expectedMode=="wechat-mini")&&value.mode==expectedMode&&!string.IsNullOrEmpty(value.account_id)&&!string.IsNullOrEmpty(value.session_id)&&!string.IsNullOrEmpty(value.refresh_token)&&!string.IsNullOrEmpty(value.access_token)&&value.access_token==value.token&&value.expires_in>0&&value.expires_in<=900&&value.refresh_expires_in>0&&value.refresh_expires_in<=604800;
        public static void AcceptWechat(Data value){AcceptMode(value,"wechat-mini");}
        public static void Accept(Data value){AcceptMode(value,"local-test");}
        static void AcceptMode(Data value,string mode){if(!Valid(value,mode))throw new ArgumentException("Invalid development session");if(!instance){var go=new GameObject("Development session");DontDestroyOnLoad(go);instance=go.AddComponent<DevelopmentSession>();}instance.Reset();instance.session=value;instance.aliases.Add(value.token);instance.expires=Time.realtimeSinceStartup+value.expires_in;LastError=null;DevelopmentIdentity.AccountId=value.account_id;}
        public static void Authorize(UnityWebRequest target,string original){
            string access=original;
            if(instance&&instance.aliases.Contains(original))access=instance.session!=null&&Time.realtimeSinceStartup<instance.expires?instance.session.access_token:"";
            target.SetRequestHeader("Authorization","Bearer "+access);
        }
        public static IEnumerator Ready(string original){
            if(!instance||!instance.aliases.Contains(original)||instance.session==null)yield break;
            if(!instance.busy&&Time.realtimeSinceStartup>=instance.expires-60)instance.StartCoroutine(instance.Renew());
            while(instance&&instance.aliases.Contains(original)&&instance.busy)yield return null;
        }
        public static void Observe(UnityWebRequest response,string original){if(instance&&instance.aliases.Contains(original)&&response.responseCode==401)instance.pendingError=response.downloadHandler.text.Contains("SESSION_REPLACED")?"SESSION_REPLACED":"AUTH_EXPIRED";}
        void Update(){if(pendingError!=null){string code=pendingError;pendingError=null;Fail(code);return;}if(session!=null&&!busy&&Time.realtimeSinceStartup>=expires-60)StartCoroutine(Renew());}
        IEnumerator Renew(){
            int stamp=++generation;busy=true;string url;
            if(!ServiceEndpoint.TryUrl("/v1/auth/refresh",out url)){Fail("AUTH_EXPIRED");yield break;}
            using(var r=new UnityWebRequest(url,"POST")){
                request=r;r.timeout=8;r.redirectLimit=0;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Refresh{refresh_token=session.refresh_token})));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");yield return DesktopTransport.Send(r);
                if(stamp!=generation)yield break;
                Envelope value=null;try{value=JsonUtility.FromJson<Envelope>(r.downloadHandler.text);}catch{}
                request=null;
                if(r.result!=UnityWebRequest.Result.Success||value==null||!Valid(value.data,session.mode)||value.data.session_id!=session.session_id||value.data.account_id!=session.account_id){Fail(value!=null&&value.code=="SESSION_REPLACED"?"SESSION_REPLACED":"AUTH_EXPIRED");yield break;}
                session=value.data;aliases.Add(session.token);expires=Time.realtimeSinceStartup+session.expires_in;busy=false;
            }
        }
        void Fail(string error){Reset(false);LastError=error;DevelopmentIdentity.AccountId=null;foreach(var page in FindObjectsOfType<BootPage>())if(page.isActiveAndEnabled&&page.ResourceFolder!="UI01"&&page.ResourceFolder!="UI02"){page.ShowLogin();break;}}
        void Reset(bool clearAliases=true){generation++;if(request!=null)request.Abort();request=null;session=null;busy=false;pendingError=null;if(clearAliases)aliases.Clear();}
        public static IEnumerator Logout(string original,Action<bool> done){
            if(!instance){var go=new GameObject("Development session");DontDestroyOnLoad(go);instance=go.AddComponent<DevelopmentSession>();}
            bool complete=false;instance.StartCoroutine(LogoutRequest(original,ok=>{complete=true;done(ok);}));
            while(!complete)yield return null;
        }
        static IEnumerator LogoutRequest(string original,Action<bool> done){
            if(instance){instance.generation++;if(instance.request!=null)instance.request.Abort();instance.busy=true;}
            int stamp=instance.generation;
            string url;if(!ServiceEndpoint.TryUrl("/v1/auth/session",out url)){if(instance)instance.busy=false;done(false);yield break;}
            using(var r=new UnityWebRequest(url,"DELETE")){r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;r.redirectLimit=0;string access=instance&&instance.aliases.Contains(original)&&instance.session!=null?instance.session.access_token:original;r.SetRequestHeader("Authorization","Bearer "+access);yield return DesktopTransport.Send(r);
                if(!instance||instance.generation!=stamp){done(false);yield break;}
                bool ok=r.result==UnityWebRequest.Result.Success||r.responseCode==401;
                if(ok){if(instance)instance.Reset(false);DevelopmentIdentity.AccountId=null;LastError=null;}else if(instance)instance.busy=false;
                done(ok);
            }
        }
        void OnDestroy(){Reset();if(instance==this)instance=null;}
    }
}
