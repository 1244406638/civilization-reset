using System;
using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class ServerHttpChecks
{
    static ServerHttpChecks(){EditorApplication.playModeStateChanged+=Entered;}
    public static void Run(){
        if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA project required");
        PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="UI03HttpChecks";
        SessionState.SetBool("ServerHttpChecks",true);EditorApplication.isPlaying=true;
    }
    static void Entered(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("ServerHttpChecks",false))return;SessionState.SetBool("ServerHttpChecks",false);new GameObject("Server HTTP checks").AddComponent<ServerHttpRunner>();}
}
public sealed class ServerHttpRunner:MonoBehaviour
{
    HttpListener listener;volatile string scenario;int requests;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
    static object Get(object o,string key)=>o.GetType().GetField(key,F).GetValue(o);
    static void Set(object o,string key,object value)=>o.GetType().GetField(key,F).SetValue(o,value);
    static object Call(object o,string key,params object[] args)=>o.GetType().GetMethod(key,F).Invoke(o,args);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    void Start(){StartCoroutine(Guard(Suite()));}
    IEnumerator Guard(IEnumerator suite){while(true){object next;try{if(!suite.MoveNext())break;next=suite.Current;}catch(Exception e){Debug.LogException(e);Stop();EditorApplication.Exit(1);yield break;}yield return next;}Stop();Debug.Log("UI03 HTTP PASS: empty/invalid/401/failure, refresh maintenance/deletion, pause, single UI04 route");EditorApplication.Exit(0);}
    void Stop(){if(listener!=null){listener.Close();listener=null;}}
    void OnDestroy(){Stop();}
    void Serve(){while(listener!=null){HttpListenerContext c;try{c=listener.GetContext();}catch{return;}var mode=scenario;ThreadPool.QueueUserWorkItem(_=>Reply(c,mode));}}
    void Reply(HttpListenerContext c,string mode){try{
        string body="{}";if(c.Request.Url.AbsolutePath=="/v1/servers"){
            Interlocked.Increment(ref requests);if(mode=="pause"||mode=="back")Thread.Sleep(1000);
            if(mode=="timeout")Thread.Sleep(10000);
            if(mode=="disconnect"){c.Response.ContentLength64=1000;c.Response.OutputStream.WriteByte(123);c.Response.Abort();return;}
            if(mode=="unauthorized")c.Response.StatusCode=401;
            else if(mode=="failure")c.Response.StatusCode=503;
            else if(mode=="invalid")body="{\"servers\":[{\"server_id\":\"duplicate\",\"name\":\"QA\"},{\"server_id\":\"duplicate\",\"name\":\"QA\"}]}";
            else if(mode=="empty"||mode=="removed")body="{\"servers\":[]}";
            else body="{\"servers\":[{\"server_id\":\"local-1\",\"name\":\"QA server\",\"world_id\":\"development-main\",\"recommended\":true,\"min_client_build\":1,\"status\":\""+(mode=="maintenance"?"maintenance":"normal")+"\"}]}";
        if(mode=="resume")body=body.Insert(1,"\"resume_server_id\":\"local-1\",");
        body="{\"data\":"+body+"}";
        }else if(c.Request.Url.AbsolutePath=="/v1/servers/enter"){
            if(mode=="admission-denied"){scenario="maintenance";c.Response.StatusCode=409;body="{\"code\":\"SERVER_UNAVAILABLE\"}";}
            else body="{\"data\":{\"server_id\":\"local-1\",\"world_id\":\"development-main\"}}";
        }else if(c.Request.Url.AbsolutePath=="/v1/auth/session")body="{\"data\":{\"logged_out\":true}}";
        else c.Response.StatusCode=503; // UI04 owns context failures; no invented role contract.
        var bytes=Encoding.UTF8.GetBytes(body);c.Response.ContentLength64=bytes.Length;c.Response.ContentType="application/json";c.Response.OutputStream.Write(bytes,0,bytes.Length);c.Response.Close();
    }catch{/* Client cancellation is intentional. */}}
    IEnumerator Suite(){
        if(!EventSystem.current)new GameObject("QA EventSystem",typeof(EventSystem));
        Check(Application.persistentDataPath.Replace('\\','/').EndsWith("/CivilizationResetQA/UI03HttpChecks"),"Identity isolation failed");
        listener=new HttpListener();listener.Prefixes.Add("http://127.0.0.1:18790/");listener.Start();new Thread(Serve){IsBackground=true}.Start();
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18790");
        foreach(string mode in new[]{"resume","empty","invalid","unauthorized","failure","disconnect","timeout","stale","maintenance","removed","pause","back","admission-denied","route"}){
            scenario=mode=="maintenance"||mode=="removed"?"valid":mode;requests=0;DevelopmentIdentity.AccountId="qa-ui03";
            var root=new GameObject("QA canvas",typeof(RectTransform),typeof(Canvas));
            var go=mode=="route"?Instantiate(Resources.Load<GameObject>("UI03/ServerSelectPage")):new GameObject("UI03",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));go.transform.SetParent(root.transform,false);
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI03";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.GetComponent<ServerSelectPage>();page.Prepare();Set(page,"account","qa-ui03");Set(page,"token","qa-only");
            page.Handle("ListRetry");page.Handle("ListRetry");float deadline=Time.realtimeSinceStartup+12;
            if(mode=="back"){
                while(requests==0&&Time.realtimeSinceStartup<deadline)yield return null;Check(requests==1,"Back case request missing");
                page.Handle("Help");Check(EventSystem.current.currentSelectedGameObject==go.transform.Find("Policy reader/Panel/Return").gameObject,"PlayMode modal focus missing");page.Handle("SystemBack");Check(!(bool)Get(page,"modalOpen"),"PlayMode system back failed to close modal");page.Handle("SystemBack");page.Handle("SystemBack");
                while(Time.realtimeSinceStartup<deadline&&root.GetComponentsInChildren<LoginPage>(true).Length==0)yield return null;Check(root.GetComponentsInChildren<LoginPage>(true).Length==1,"System back duplicated login");yield return new WaitForSecondsRealtime(1.25f);
                Check(root.GetComponentsInChildren<ServerSelectPage>(true).Length==0&&root.GetComponentsInChildren<CharacterPage>(true).Length==0,"Late response recreated server/character page");
                Debug.Log("UI03 HTTP case PASS: back");Destroy(root);yield return null;continue;
            }
            if(mode=="pause"){
                while(requests==0&&Time.realtimeSinceStartup<deadline)yield return null;Check(requests==1,"Pending request missing");Call(page,"OnApplicationPause",true);yield return new WaitForSecondsRealtime(1.25f);
                Check(!(bool)Get(page,"listReady")&&!(bool)Call(page,"CanEnter"),"Late list reenabled entry");Call(page,"OnApplicationFocus",false);Call(page,"OnApplicationPause",false);Check(!(bool)Get(page,"foreground")&&requests==1,"Pause resumed before focus");scenario="valid";Call(page,"OnApplicationFocus",true);
            }
            while((bool)Get(page,"busy")&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!(bool)Get(page,"busy"),"List remained busy");Check(requests==(mode=="pause"?2:1),"Duplicate/missing list requests");
            if(mode=="stale"){
                Set(page,"listLoadedAt",Time.realtimeSinceStartup-31);page.Handle("EnterServer");Check(!(bool)Get(page,"listReady")&&!(bool)Call(page,"CanEnter")&&root.GetComponentsInChildren<CharacterPage>(true).Length==0,"Stale list allowed entry");
                scenario="valid";page.Handle("ListRetry");deadline=Time.realtimeSinceStartup+12;while((bool)Get(page,"busy")&&Time.realtimeSinceStartup<deadline)yield return null;
                Check((bool)Call(page,"CanEnter")&&requests==2,"Explicit refresh did not restore freshness");Debug.Log("UI03 HTTP case PASS: stale");Destroy(root);yield return null;continue;
            }
            if(mode=="maintenance"||mode=="removed"){
                Check((bool)Call(page,"CanEnter"),"Initial server not selectable");scenario=mode;page.Handle("ListRetry");deadline=Time.realtimeSinceStartup+12;while((bool)Get(page,"busy")&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!(bool)Get(page,"busy")&&!(bool)Call(page,"CanEnter")&&!string.IsNullOrEmpty((string)Get(page,"message")),"Refresh failed to invalidate selection");
                var catalog=(ServerListCatalog)Get(page,"catalog");Check(mode=="removed"?catalog.Selected==null:catalog.Selected=="local-1","Refresh silently changed server");
            }else if(mode=="admission-denied"){
                page.Handle("EnterServer");page.Handle("EnterServer");deadline=Time.realtimeSinceStartup+12;
                while((bool)Get(page,"busy")&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(root.GetComponentsInChildren<CharacterPage>(true).Length==0&&!(bool)Call(page,"CanEnter")&&requests==2,"Stale admission did not refuse and refresh");
            }else if(mode=="route"){
                var action=go.transform.Find("Help").GetComponentInChildren<ServerActionButton>();Check(action!=null,"Prefab/dynamic button migration missing");
                var actionPointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};var actionImage=(UnityEngine.UI.Image)action.targetGraphic;
                action.OnPointerEnter(actionPointer);action.OnPointerDown(actionPointer);action.TickFeedback(.04f);Check(actionImage.overrideSprite!=action.spriteState.pressedSprite,"Action pressed before 80ms");action.TickFeedback(.04f);Check(actionImage.overrideSprite==action.spriteState.pressedSprite,"Action missing 80ms sprite");action.OnPointerUp(actionPointer);action.OnPointerExit(actionPointer);
                action.OnPointerDown(actionPointer);action.OnPointerUp(actionPointer);action.TickFeedback(.1f);Check(actionImage.overrideSprite!=action.spriteState.pressedSprite,"Short action click left pending sprite");
                page.ReduceMotion=true;action.OnPointerDown(actionPointer);Check(actionImage.overrideSprite==action.spriteState.pressedSprite,"Action reduced motion delayed");action.OnPointerUp(actionPointer);page.ReduceMotion=false;
                int actionClicks=0;action.onClick.AddListener(()=>actionClicks++);action.OnSubmit(new BaseEventData(EventSystem.current));Check(actionClicks==1&&(bool)Get(page,"modalOpen"),"Upgrade lost or duplicated click listener");page.Handle("SystemBack");
                var card=go.GetComponentInChildren<ServerCardButton>();var badge=card.transform.Find("Selected marker").gameObject;
                var normal=(UnityEngine.Sprite)Call(page,"Art","server_card_normal");var selected=(UnityEngine.Sprite)Call(page,"Art","server_card_selected");
                card.BindVisual(normal,selected,badge,false);card.TickVisual(.05f);Check(badge.activeSelf,"Selection changed before 100ms");card.TickVisual(.05f);Check(!badge.activeSelf&&card.image.sprite==normal,"Selection did not change at 100ms");
                card.ReduceMotion=true;card.BindVisual(normal,selected,badge,true);Check(badge.activeSelf&&card.image.sprite==selected,"Reduced motion selection not immediate");card.ReduceMotion=false;
                var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};card.OnPointerEnter(pointer);card.OnPointerDown(pointer);card.TickVisual(.04f);Check(card.image.overrideSprite!=card.spriteState.pressedSprite,"Pressed sprite changed before 80ms");card.TickVisual(.04f);Check(card.image.overrideSprite==card.spriteState.pressedSprite,"Pressed sprite missing at 80ms");card.OnPointerUp(pointer);card.OnPointerExit(pointer);
                card.OnPointerDown(pointer);card.enabled=false;card.TickVisual(.2f);Check(card.image.overrideSprite!=card.spriteState.pressedSprite,"Disabled card retained pressed state");card.enabled=true;string oldId=card.BoundId;card.OnPointerDown(pointer);card.BoundId="qa-recycled";card.BindVisual(normal,selected,badge,false);card.TickVisual(.2f);Check(!badge.activeSelf&&card.image.overrideSprite!=card.spriteState.pressedSprite,"Recycled card inherited old feedback");card.BoundId=oldId;card.BindVisual(normal,selected,badge,true);
                Check((bool)Call(page,"CanEnter"),"Valid server blocked");page.Handle("EnterServer");page.Handle("EnterServer");deadline=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<deadline&&root.GetComponentsInChildren<CharacterPage>(true).Length==0)yield return null;Check(root.GetComponentsInChildren<CharacterPage>(true).Length==1,"Duplicate/missing UI04 route");
            }else if(mode=="resume")Check((string)Get(page,"message")=="存在未结束对局，请优先进入原服务器恢复；维护期间请稍后重试。"&&((ServerListCatalog)Get(page,"catalog")).Selected=="local-1","Active match guidance missing");
            else if(mode=="pause")Check((bool)Call(page,"CanEnter"),"Resume did not reload valid list");
            else{
                Check(!(bool)Call(page,"CanEnter"),"Failure/empty list permits entry");if(mode=="unauthorized")Check(Get(page,"token")==null,"401 kept credential");
                string before=(string)Get(page,"message");page.Handle("Tab_recent");if(mode!="empty")Check((string)Get(page,"message")==before&&!string.IsNullOrEmpty(before),"Tab erased error");
                if(mode=="timeout")Check(before.Contains("超时"),"Timeout did not use timeout message");
                if(mode=="failure"||mode=="timeout"||mode=="disconnect"){
                    page.Handle("Tab_all");scenario="valid";page.Handle("ListRetry");deadline=Time.realtimeSinceStartup+12;while((bool)Get(page,"busy")&&Time.realtimeSinceStartup<deadline)yield return null;
                    Check((bool)Call(page,"CanEnter")&&requests==2,"Failure retry did not recover");
                }
            }
            Debug.Log("UI03 HTTP case PASS: "+mode);Destroy(root);yield return null;
        }
    }
}
