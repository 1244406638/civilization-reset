using System;
using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Copy into the isolated QA project's Assets/Editor. Never run in the client project.
[InitializeOnLoad]
public static class LoginHttpChecks
{
    static LoginHttpChecks(){EditorApplication.playModeStateChanged+=Entered;}
    public static void Run(){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA project required");
        PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="UI02HttpChecks";
        SessionState.SetBool("LoginHttpChecks",true);EditorApplication.isPlaying=true;
    }
    static void Entered(PlayModeStateChange state){
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("LoginHttpChecks",false))return;
        SessionState.SetBool("LoginHttpChecks",false);new GameObject("HTTP checks").AddComponent<LoginHttpRunner>();
    }
}
public sealed class LoginHttpRunner:MonoBehaviour
{
    HttpListener listener;volatile string scenario;int requests;
    string hierarchyError;
    const BindingFlags Fields=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    void Start(){Application.logMessageReceived+=CaptureError;StartCoroutine(Guard(Suite()));}
    void CaptureError(string message,string trace,LogType type){if(message.Contains("while activating or deactivating"))hierarchyError=message;}
    IEnumerator Guard(IEnumerator suite){while(true){object next;try{Check(hierarchyError==null,"Hierarchy error: "+hierarchyError);if(!suite.MoveNext())break;next=suite.Current;}catch(Exception e){Debug.LogException(e);StopServer();EditorApplication.Exit(1);yield break;}yield return next;}StopServer();Debug.Log("UI02 HTTP PASS: failures, success, pause/resume, success interruption, closed policy response; no activation hierarchy errors");EditorApplication.Exit(0);}
    void StopServer(){if(listener!=null){listener.Close();listener=null;}}
    void OnDestroy(){Application.logMessageReceived-=CaptureError;StopServer();}
    void Serve(){
        while(listener!=null){HttpListenerContext context;try{context=listener.GetContext();}catch{return;}
            var mode=scenario;ThreadPool.QueueUserWorkItem(_=>Reply(context,mode));
        }
    }
    void Reply(HttpListenerContext context,string mode){try{
        var path=context.Request.Url.AbsolutePath;string body;
        if(path=="/policies"){
            if(mode=="policy-close")Thread.Sleep(750);
            body="{\"is_production_document\":false,\"allow_publish\":false,\"version\":\"local-test-v1\",\"terms\":\"QA terms\",\"privacy\":\"QA privacy\"}";
        }
        else if(path=="/v1/servers")body="{\"data\":{\"servers\":[],\"last_server_id\":\"\",\"last_world_id\":\"\"}}";
        else if(path=="/dev/login"){
            Interlocked.Increment(ref requests);
            if(mode=="timeout")Thread.Sleep(10000);
            if(mode=="pause")Thread.Sleep(1000);
            if(mode=="disconnect"){context.Response.ContentLength64=1000;context.Response.OutputStream.WriteByte(123);context.Response.Abort();return;}
            if(mode=="conflict"){context.Response.StatusCode=409;body="{}";}else body="{\"mode\":\"local-test\",\"token\":\"qa-only\",\"access_token\":\"qa-only\",\"refresh_token\":\"qa-refresh\",\"session_id\":\"qa-session\",\"expires_in\":900,\"refresh_expires_in\":604800,\"account_id\":\"qa-http\"}";
        }else{context.Response.StatusCode=404;body="{}";}
        var bytes=Encoding.UTF8.GetBytes(body);context.Response.ContentType="application/json";context.Response.ContentLength64=bytes.Length;context.Response.OutputStream.Write(bytes,0,bytes.Length);context.Response.Close();
    }catch{/* Expected when the timed-out client closes its connection. */}}
    IEnumerator Suite(){
        Check(Application.persistentDataPath.Replace('\\','/').EndsWith("/CivilizationResetQA/UI02HttpChecks"),"QA identity isolation failed");
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18789/");listener.Start();new Thread(Serve){IsBackground=true}.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18789");
        foreach(var mode in new[]{"conflict","disconnect","timeout","pause","success-interrupt","policy-close","success"}){
            scenario=mode;requests=0;
            var root=new GameObject("QA canvas",typeof(RectTransform),typeof(Canvas));
            var go=Instantiate(Resources.Load<GameObject>("UI02/LoginPage"));go.transform.SetParent(root.transform,false);
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<LoginPage>();page.Prepare();yield return null;yield return null;
            var api=go.GetComponent<LocalApiTest>();float deadline=Time.realtimeSinceStartup+12;
            while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!api.IsBusy&&typeof(LocalApiTest).GetField("policy",Fields).GetValue(api)!=null,"Policy HTTP load failed");
            if(mode=="policy-close"){
                page.Handle("TermsLink");page.Handle("PolicyRetry");Check(api.IsBusy&&page.PolicyVisible,"Policy reload not started");
                page.Handle("PolicyClose");Check(!page.PolicyVisible,"Loading policy did not close");
                deadline=Time.realtimeSinceStartup+5;while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!api.IsBusy&&typeof(LocalApiTest).GetField("policy",Fields).GetValue(api)!=null,"Closed policy did not finish loading");
                Check(!page.PolicyVisible&&!api.HasConsent&&requests==0,"Policy response reopened modal or granted consent/login");
                Debug.Log("UI02 HTTP case PASS: "+mode);Destroy(root);yield return null;continue;
            }
            page.Handle("ConsentCheckbox");Check(api.HasConsent,"Consent not set");for(int click=0;click<20;click++)page.Handle("LoginButton");
            if(mode=="pause"){
                deadline=Time.realtimeSinceStartup+5;while(requests==0&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(requests==1&&api.IsBusy,"Delayed request not pending");string accountBefore=DevelopmentIdentity.AccountId;
                typeof(LocalApiTest).GetMethod("OnApplicationPause",Fields).Invoke(api,new object[]{true});
                Check(!api.IsBusy&&!api.HasConsent&&!page.IsWaiting,"Pause retained busy/consent");
                yield return new WaitForSecondsRealtime(1.25f);
                Check(root.GetComponentsInChildren<ServerSelectPage>(true).Length==0&&DevelopmentIdentity.AccountId==accountBefore,"Late response routed or changed account");
                typeof(LocalApiTest).GetMethod("OnApplicationPause",Fields).Invoke(api,new object[]{false});
                deadline=Time.realtimeSinceStartup+5;while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!api.IsBusy&&!api.HasConsent&&typeof(LocalApiTest).GetField("policy",Fields).GetValue(api)!=null,"Resume failed to reload without consent");
                Check(requests==1,"Resume automatically logged in");Debug.Log("UI02 HTTP case PASS: "+mode);Destroy(root);yield return null;continue;
            }
            if(mode=="success-interrupt"){
                deadline=Time.realtimeSinceStartup+5;
                while(go&&go.transform.Find("LoginLabel").GetComponentInChildren<Text>().text!="登录成功"&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(go&&page.IsWaiting&&go.transform.Find("LoginLabel").GetComponentInChildren<Text>().text=="登录成功","Success phase missing");
                string accountBefore=DevelopmentIdentity.AccountId;go.SetActive(false);yield return new WaitForSecondsRealtime(.75f);
                Check(root.GetComponentsInChildren<ServerSelectPage>(true).Length==0&&DevelopmentIdentity.AccountId==accountBefore,"Disabled success routed or changed account");
                Check(!api.IsBusy&&!api.HasConsent&&requests==1,"Disabled success retained state");Debug.Log("UI02 HTTP case PASS: "+mode);Destroy(root);yield return null;continue;
            }
            float started=Time.realtimeSinceStartup,successAt=-1;deadline=started+15;
            while(go&&api.IsBusy&&Time.realtimeSinceStartup<deadline){
                var label=go.transform.Find("LoginLabel").GetComponentInChildren<Text>().text;
                if(label=="登录成功"&&successAt<0)successAt=Time.realtimeSinceStartup;
                yield return null;
            }
            Check(requests==1,"Duplicate login request");
            if(mode=="success"){
                Check(successAt>=0&&Time.realtimeSinceStartup-successAt>=.48f,"Success delay missing");
                Check(root.GetComponentsInChildren<ServerSelectPage>(true).Length==1,"Single UI03 route missing");
            }else{
                Check(go&&!api.IsBusy&&!page.IsWaiting,"Failure left login locked");
                if(mode=="conflict")Check(!api.HasConsent&&typeof(LocalApiTest).GetField("policy",Fields).GetValue(api)==null,"409 retained agreement");
                else Check(page.PolicyVisible,"Network failure modal missing");
                if(mode=="timeout")Check(Time.realtimeSinceStartup-started>=7&&Time.realtimeSinceStartup-started<14,"8s timeout outside tolerance");
                Check(root.GetComponentsInChildren<ServerSelectPage>(true).Length==0,"Failure routed to UI03");
            }
            Debug.Log("UI02 HTTP case PASS: "+mode);Destroy(root);yield return null;
        }
    }
}
