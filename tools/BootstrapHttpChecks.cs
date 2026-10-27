using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class BootstrapHttpChecks
{
    static BootstrapHttpChecks(){EditorApplication.playModeStateChanged+=Entered;}
    public static void Run(){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA project required");
        var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/BootstrapHttpChecks.unity");
        PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="BootstrapHttpChecks";
        SessionState.SetBool("BootstrapHttpChecks",true);EditorApplication.isPlaying=true;
    }
    static void Entered(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BootstrapHttpChecks",false)){SessionState.SetBool("BootstrapHttpChecks",false);new GameObject("Bootstrap QA").AddComponent<BootstrapHttpRunner>();}}
}
public sealed class BootstrapHttpRunner:MonoBehaviour
{
    HttpListener listener;volatile string scenario;int requests;string engineError;
    readonly List<double> times=new List<double>();
    static readonly BindingFlags Fields=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool condition,string text){if(!condition)throw new Exception(text);}
    void OnEnable(){Application.logMessageReceived+=Log;}
    void OnDisable(){Application.logMessageReceived-=Log;if(listener!=null){listener.Close();listener=null;}}
    void Log(string message,string trace,LogType type){if(type==LogType.Exception||message.Contains("while activating or deactivating"))engineError=message;}
    IEnumerator Start(){var suite=Suite();while(true){bool next=false;try{next=suite.MoveNext();}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);yield break;}if(!next)break;yield return suite.Current;}Check(engineError==null,"Engine error: "+engineError);Debug.Log("FD01 HTTP ALL PASS");EditorApplication.Exit(0);}
    static string Body(string mode){
        string message=mode=="maintenance"?"测试维护":"";
        string maintenance=mode=="missing-maintenance-flag"?"{\"message\":\"\",\"estimated_end_at\":\"\"}":"{\"enabled\":"+(mode=="maintenance"?"true":"false")+",\"message\":\""+message+"\",\"estimated_end_at\":\"\"}";
        return "{\"request_id\":\"qa\",\"server_time\":\"2026-10-07T00:00:00Z\",\"data\":{\"maintenance\":"+maintenance+",\"min_client_build\":"+(mode=="old"?2:1)+",\"recommended_client_build\":2,\"manifest_version\":\""+(mode=="content"?"unknown":"local-bundled-v1")+"\",\"feature_flags\":{\"supported_environment\":"+(mode=="unsupported"?"false":"true")+",\"development_environment\":true,\"bundled_resources_allowed\":true,\"matching_available\":false},\"required_agreements\":[{\"id\":\"terms\",\"version\":\"local-test-v1\"},{\"id\":\"privacy\",\"version\":\"local-test-v1\"}],\"server_time\":\"2026-10-07T00:00:00Z\"}}";
    }
    void Serve(){while(listener!=null){HttpListenerContext ctx;try{ctx=listener.GetContext();}catch{return;}string mode=scenario;ThreadPool.QueueUserWorkItem(_=>Reply(ctx,mode));}}
    void Reply(HttpListenerContext ctx,string mode){try{
        string body="{}";
        if(ctx.Request.Url.AbsolutePath=="/v1/bootstrap"){
            int count=Interlocked.Increment(ref requests);lock(times)times.Add(System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency);
            if(mode=="timeout"&&count==1)Thread.Sleep(9500);
            if(mode=="suspend"||mode=="disable")Thread.Sleep(500);
            if(mode=="failure"||mode=="retry"&&count<3){ctx.Response.StatusCode=503;body="{}";}
            else if(mode=="missing"){ctx.Response.StatusCode=404;body="{}";}
            else {body=mode=="invalid"?"{}":Body(mode);if(mode=="production")body=body.Replace("\"development_environment\":true","\"development_environment\":false");if(mode=="agreements")body=body.Replace("local-test-v1","next-policy");}
        }else if(ctx.Request.Url.AbsolutePath=="/policies")body="{\"is_production_document\":false,\"allow_publish\":false,\"version\":\"local-test-v1\",\"terms\":\"test\",\"privacy\":\"test\"}";
        else ctx.Response.StatusCode=404;
        var bytes=Encoding.UTF8.GetBytes(body);ctx.Response.ContentLength64=bytes.Length;ctx.Response.ContentType="application/json";ctx.Response.OutputStream.Write(bytes,0,bytes.Length);ctx.Response.Close();
    }catch{/* Client cancellation/timeouts are expected. */}}
    IEnumerator Suite(){
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18791/");listener.Start();new Thread(Serve){IsBackground=true}.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18791");
        foreach(string mode in new[]{"success","retry","failure","timeout","missing","invalid","maintenance","old","unsupported","content","missing-maintenance-flag","production","agreements","suspend","disable"}){
            scenario=mode;requests=0;lock(times)times.Clear();
            var root=new GameObject("Bootstrap canvas",typeof(RectTransform),typeof(Canvas));
            var go=Instantiate(Resources.Load<GameObject>("UI01/BootPage"));go.transform.SetParent(root.transform,false);
            var boot=go.GetComponent<BootPage>();boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var api=go.GetComponent<BootstrapClient>();var page=go.GetComponent<BootStatusPage>();
            Check(api&&api.IsBusy,"Startup didn't begin");boot.ShowLogin();Check(root.GetComponentsInChildren<LoginPage>(true).Length==0,"Direct login bypassed bootstrap");
            api.Begin();api.Begin();page.Handle("EnterButton");
            float start=Time.realtimeSinceStartup;float deadline=start+18;
            if(mode=="suspend"||mode=="disable"){
                while(requests==0&&Time.realtimeSinceStartup<deadline)yield return null;
                if(mode=="suspend"){
                    typeof(BootstrapClient).GetMethod("OnApplicationPause",Fields).Invoke(api,new object[]{true});
                    typeof(BootstrapClient).GetMethod("OnApplicationFocus",Fields).Invoke(api,new object[]{false});
                    typeof(BootstrapClient).GetMethod("OnApplicationPause",Fields).Invoke(api,new object[]{false});
                }else go.SetActive(false);
                yield return new WaitForSecondsRealtime(.7f);
                Check(!api.IsBusy&&api.LastBootstrap==null&&requests==1,"Late response survived suspension");
                Check(root.GetComponentsInChildren<LoginPage>(true).Length==0,"Suspension routed login");
                scenario="success";
                if(mode=="suspend")typeof(BootstrapClient).GetMethod("OnApplicationFocus",Fields).Invoke(api,new object[]{true});else go.SetActive(true);
            }
            while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!api.IsBusy,"Startup remained busy: "+mode);
            int expected=mode=="retry"||mode=="failure"?3:mode=="timeout"||mode=="suspend"||mode=="disable"?2:1;
            Check(requests==expected,"Unexpected request count: "+mode+" "+requests);
            if(mode=="retry"||mode=="failure"){lock(times){Check(times[1]-times[0]>=.95&&times[2]-times[1]>=2.95,"Retry timing not 1s/3s");}}
            if(mode=="timeout")Check(Time.realtimeSinceStartup-start>=8.5f&&Time.realtimeSinceStartup-start<14,"Timeout isn't 8 seconds plus retry");
            bool ready=mode=="success"||mode=="retry"||mode=="timeout"||mode=="suspend"||mode=="disable";
            if(ready){Check(page.Current==BootStatusPage.Stage.Ready,"Expected ready: "+mode);page.Handle("EnterButton");page.Handle("EnterButton");Check(root.GetComponentsInChildren<LoginPage>(true).Length==1,"Single UI02 handoff failed");}
            else {
                var target=mode=="maintenance"||mode=="missing-maintenance-flag"?BootStatusPage.Stage.Maintenance:mode=="old"?BootStatusPage.Stage.UpgradeRequired:mode=="unsupported"?BootStatusPage.Stage.Unsupported:mode=="content"||mode=="production"||mode=="agreements"?BootStatusPage.Stage.ContentRequired:BootStatusPage.Stage.Offline;
                Check(page.Current==target,"Wrong failure stage: "+mode+" "+page.Current);page.Handle("EnterButton");Check(root.GetComponentsInChildren<LoginPage>(true).Length==0,"Failure entered login");
                if(mode=="maintenance"){page.Handle("Primary");yield return new WaitForSecondsRealtime(.2f);Check(page.Current==target&&requests==1&&!api.IsBusy,"Notice unexpectedly restarted bootstrap");Check(go.transform.Find("Boot state view/Panel/Title").GetComponent<Text>().text=="维护公告","Maintenance notice missing");go.transform.Find("Boot state view/Panel/Close help").GetComponent<Button>().onClick.Invoke();scenario="success";api.Begin();deadline=Time.realtimeSinceStartup+5;while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;Check(page.Current==BootStatusPage.Stage.Ready&&requests==2,"Explicit maintenance recheck failed");}
                if(mode=="failure"){scenario="success";page.Handle("Primary");deadline=Time.realtimeSinceStartup+5;while(api.IsBusy&&Time.realtimeSinceStartup<deadline)yield return null;Check(page.Current==BootStatusPage.Stage.Ready&&requests==4,"Manual retry did not recover");}
                if(mode=="old"){page.Handle("Primary");page.Handle("Primary");Check(page.Current==target&&requests==1,"Missing update adapter bypassed gate");}
            }
            Check(engineError==null,"Engine error: "+engineError);Debug.Log("FD01 HTTP PASS: "+mode);Destroy(root);yield return null;
        }
        var probe=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);probe.Start();int closedPort=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:"+closedPort);
        var offlineRoot=new GameObject("Offline canvas",typeof(RectTransform),typeof(Canvas));
        var offlineGo=Instantiate(Resources.Load<GameObject>("UI01/BootPage"));offlineGo.transform.SetParent(offlineRoot.transform,false);
        offlineGo.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
        var offlineApi=offlineGo.GetComponent<BootstrapClient>();var offlinePage=offlineGo.GetComponent<BootStatusPage>();
        float offlineDeadline=Time.realtimeSinceStartup+32;
        while(offlineApi.IsBusy&&Time.realtimeSinceStartup<offlineDeadline)yield return null;
        Check(!offlineApi.IsBusy&&offlineApi.Attempts==3&&offlinePage.Current==BootStatusPage.Stage.Offline,"Disconnected startup did not terminate");
        Check(offlineGo.GetComponentsInChildren<Text>(true).Any(t=>t.text=="重新连接"),"Retry entry missing");
        yield return new WaitForSecondsRealtime(1);
        Check(!offlineApi.IsBusy&&offlineApi.Attempts==3,"Offline startup loops automatically");
        scenario="success";requests=0;
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18791");
        offlinePage.Handle("Primary");offlinePage.Handle("Primary");offlineDeadline=Time.realtimeSinceStartup+5;
        while(offlineApi.IsBusy&&Time.realtimeSinceStartup<offlineDeadline)yield return null;
        Check(offlinePage.Current==BootStatusPage.Stage.Ready&&requests==1,"Manual reconnect duplicated or failed");
        Check(engineError==null,"Engine error: "+engineError);Destroy(offlineRoot);Debug.Log("FD01 HTTP PASS: disconnected endpoint and manual retry");
    }
}
