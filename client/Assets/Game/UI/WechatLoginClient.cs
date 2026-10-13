using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
namespace CivilizationReset {
    // Runtime-only credentials. AppSecret is never present in this component.
    public sealed class WechatLoginClient : MonoBehaviour {
        [Serializable] public sealed class Agreements {public string terms,privacy;}
        [Serializable] sealed class CodeReply {public string request_id,code,error;}
        [Serializable] sealed class Request {public string platform_code;public int client_build;public Agreements agreement_versions;}
        [Serializable] sealed class Reply {public DevelopmentSession.Data data;public string code;}
        public bool Busy {get;private set;}
        string requestId,code,platformError;UnityWebRequest active;
        Action<DevelopmentSession.Data,string> completion;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void CR_WechatLogin(string target,string request);
#endif
        public bool Begin(Agreements agreements,int build,Action<DevelopmentSession.Data,string> done){
            if(Busy||!isActiveAndEnabled)return false;
            if(agreements==null||string.IsNullOrWhiteSpace(agreements.terms)||string.IsNullOrWhiteSpace(agreements.privacy)||build<1){done(null,"AGREEMENT_REQUIRED");return false;}
            Busy=true;completion=done;requestId=Guid.NewGuid().ToString("N");code=null;platformError=null;
            StartCoroutine(Login(new Agreements{terms=agreements.terms,privacy=agreements.privacy},build,requestId));return true;
        }
        IEnumerator Login(Agreements agreements,int build,string id){
#if UNITY_WEBGL && !UNITY_EDITOR
            CR_WechatLogin(gameObject.name,id);
#else
            platformError="UNSUPPORTED_PLATFORM";
#endif
            float deadline=Time.realtimeSinceStartup+10;
            while(id==requestId&&code==null&&platformError==null&&Time.realtimeSinceStartup<deadline)yield return null;
            if(id!=requestId)yield break;
            if(code==null){Finish(null,platformError??"TIMEOUT");yield break;}
            string url;if(!ServiceEndpoint.TryUrl("/v1/auth/mini-session",out url)){Finish(null,"SERVICE_UNAVAILABLE");yield break;}
            using(var r=new UnityWebRequest(url,"POST")){
                active=r;r.timeout=10;r.redirectLimit=0;r.downloadHandler=new DownloadHandlerBuffer();
                r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Request{platform_code=code,client_build=build,agreement_versions=agreements})));code=null;
                r.SetRequestHeader("Content-Type","application/json");yield return DesktopTransport.Send(r);
                if(id!=requestId)yield break;
                Reply reply=null;try{reply=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
                active=null;
                if(r.result!=UnityWebRequest.Result.Success){Finish(null,reply!=null?reply.code??"NETWORK":"NETWORK");yield break;}
                if(reply==null||!DevelopmentSession.Valid(reply.data,"wechat-mini")){Finish(null,"INVALID_SESSION");yield break;}
                Finish(reply.data,null);
            }
        }
        public void OnWechatCode(string value){
            if(!Busy||string.IsNullOrEmpty(value)||value.Length>4096)return;
            CodeReply reply=null;try{reply=JsonUtility.FromJson<CodeReply>(value);}catch{}
            if(reply==null||reply.request_id!=requestId||code!=null||platformError!=null)return;
            if(!string.IsNullOrEmpty(reply.error)){platformError="PLATFORM_LOGIN_FAILED";if(reply.error=="UNSUPPORTED_PLATFORM")platformError=reply.error;return;}
            if(string.IsNullOrWhiteSpace(reply.code)||reply.code.Length>512){platformError="PLATFORM_CODE_INVALID";return;}
            foreach(char c in reply.code)if(char.IsWhiteSpace(c)||char.IsControl(c)){platformError="PLATFORM_CODE_INVALID";return;}
            code=reply.code;
        }
        void Finish(DevelopmentSession.Data data,string error){var done=completion;completion=null;Busy=false;requestId=null;code=null;platformError=null;done?.Invoke(data,error);}
        public void Cancel(){requestId=null;completion=null;code=null;platformError=null;Busy=false;if(active!=null)active.Abort();active=null;StopAllCoroutines();}
        void OnDisable(){Cancel();}
    }
}
