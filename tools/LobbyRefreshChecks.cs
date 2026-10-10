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

[InitializeOnLoad] public static class LobbyRefreshChecks
{
    static LobbyRefreshChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("LobbyRefreshQA",false)){SessionState.SetBool("LobbyRefreshQA",false);new GameObject("Lobby refresh QA").AddComponent<LobbyRefreshRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");SessionState.SetBool("LobbyRefreshQA",true);EditorApplication.isPlaying=true;}
}
public sealed class LobbyRefreshRunner:MonoBehaviour
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    HttpListener listener;Thread worker;volatile string reply;volatile int code=200;int checks;
    object Field(object o,string n)=>o.GetType().GetField(n,F).GetValue(o);
    void Set(object o,string n,object v)=>o.GetType().GetField(n,F).SetValue(o,v);
    void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    string Body(string balance,int unread,string state="committed")=>"{\"data\":{\"server_id\":\"local-1\",\"profile\":{\"role_id\":\"qa-role\",\"player_id\":\"qa-player\",\"world_id\":\"development-main\",\"revision\":1},\"match_access\":{\"allowed\":false},\"development_summary\":{\"available\":true,\"scope\":\"development\",\"balance\":\""+balance+"\",\"codex_ids\":[],\"results\":[{\"match_id\":\"qa-match\",\"state\":\""+state+"\",\"outcome\":\"victory\",\"score\":1,\"collection_coin_delta\":\"0\"}]},\"development_notifications\":{\"available\":true,\"scope\":\"development\",\"unread_count\":"+unread+",\"items\":[]}}}";
    IEnumerator Refresh(TutorialEntryPage page)=> (IEnumerator)typeof(TutorialEntryPage).GetMethod("RefreshSummary",F).Invoke(page,null);
    IEnumerator Start(){var suite=Suite();while(true){bool next;try{next=suite.MoveNext();}catch(Exception e){Debug.LogError("FD08 refresh FAIL "+e);StopServer();EditorApplication.Exit(1);yield break;}if(!next)break;yield return suite.Current;}StopServer();Debug.Log("FD08 refresh HTTP PASS assertions="+checks);EditorApplication.Exit(0);}
    IEnumerator Suite(){
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18808/");listener.Start();
        worker=new Thread(()=>{try{while(listener.IsListening){var context=listener.GetContext();var bytes=Encoding.UTF8.GetBytes(reply??"{}");context.Response.StatusCode=code;context.Response.ContentType="application/json";context.Response.ContentLength64=bytes.Length;context.Response.OutputStream.Write(bytes,0,bytes.Length);context.Response.Close();}}catch(HttpListenerException){}catch(ObjectDisposedException){}});worker.IsBackground=true;worker.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18808");
        var go=new GameObject("Page",typeof(RectTransform));var page=go.AddComponent<TutorialEntryPage>();
        Set(page,"server","local-1");Set(page,"roleId","qa-role");Set(page,"token","qa-only");Set(page,"connected",true);
        var view=new LobbyView(go.transform,Resources.Load<Font>("GameUI/PrototypeChinese"),e=>{});view.Render("测试",1,"local-1","appearance_female_01","skipped",false);Set(page,"lobbyView",view);
        reply=Body("3",0,"pending");var parse=typeof(TutorialEntryPage).GetMethod("ParseAggregate",BindingFlags.Static|BindingFlags.NonPublic);Set(page,"snapshot",parse.Invoke(null,new object[]{reply,"local-1","qa-role"}));
        yield return Refresh(page);Check(go.transform.Find("ServerName").GetComponent<Text>().text.Contains("测试币 3"),"initial balance");
        Check((float)Field(page,"summaryExpires")-Time.realtimeSinceStartup<3,"pending settlement retry");
        reply=Body("12",1);yield return Refresh(page);
        Check(go.transform.Find("ServerName").GetComponent<Text>().text.Contains("测试币 12"),"settlement refreshes header");
        Check(((LobbyView.Notifications)Field(view,"notifications")).unread_count==1,"same refresh updates notifications");
        Check((bool)Field(page,"connected"),"refresh preserves matching connection");
        view.Handle("NotificationsRequested");reply=Body("99",0);yield return Refresh(page);
        Check(((LobbyView.Notifications)Field(view,"notifications")).unread_count==1&&view.HasModal,"background response preserves interactive notification");view.Handle("ModalClosed");
        code=503;yield return Refresh(page);Check(go.transform.Find("ServerName").GetComponent<Text>().text.Contains("测试币 —"),"failed wallet becomes unknown");Check((bool)Field(page,"connected"),"optional failure leaves match available");
        code=200;reply=Body("12",1);yield return Refresh(page);Check(go.transform.Find("ServerName").GetComponent<Text>().text.Contains("测试币 12"),"optional retry recovers");
        var request=Refresh(page);Check(request.MoveNext(),"refresh begins");typeof(TutorialEntryPage).GetMethod("CancelSummary",F).Invoke(page,null);while(request.MoveNext())yield return request.Current;
        Check(!((bool)Field(page,"summaryBusy")),"cancel clears busy");Check(go.transform.Find("ServerName").GetComponent<Text>().text.Contains("测试币 12"),"cancelled response cannot erase known wallet");
        Destroy(go);
    }
    void StopServer(){if(listener!=null){listener.Close();listener=null;}if(worker!=null)worker.Join(1000);}
}
