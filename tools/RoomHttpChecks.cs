using System;
using System.Collections;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

[InitializeOnLoad] public static class RoomHttpChecks
{
    static RoomHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("RoomHttpChecks",false)){SessionState.SetBool("RoomHttpChecks",false);new GameObject("Room QA").AddComponent<RoomHttpRunner>();}};}
    public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Show();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool("RoomResultClock",false);SessionState.SetBool("RoomHttpChecks",true);EditorApplication.isPlaying=true;}
    public static void RunContent(){PlayerSettings.productName="ContentSignedRun"+Guid.NewGuid().ToString("N");Run();SessionState.SetBool("RoomContentChecks",true);}
    public static void RunResult(){Run();SessionState.SetBool("RoomResultClock",true);}
}
public sealed class RoomHttpRunner:MonoBehaviour
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    string body;long status;int checks;
    [Serializable] sealed class Login{public string token;}
    [Serializable] sealed class Context{public string session_handle;}
    [Serializable] sealed class Role{public string role_id;}
    [Serializable] sealed class Created{public Role role;}
    IEnumerator Call(string path,string token,string payload){using(var r=new UnityWebRequest("http://127.0.0.1:18793"+path,"POST")){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");if(token!=null)r.SetRequestHeader("Authorization","Bearer "+token);r.timeout=5;yield return r.SendWebRequest();status=r.responseCode;body=r.downloadHandler.text;}}
    void Check(bool value,string label){if(!value){Debug.LogError("FD09 FAIL: "+label);EditorApplication.Exit(1);throw new Exception(label);}checks++;}
    object Field(object obj,string key){return obj.GetType().GetField(key,F).GetValue(obj);}
    IEnumerator MoveTo(RoomPreviewPage page,RoomMapView map,Vector2 destination){
        typeof(RoomPreviewPage).GetField("nextInput",F).SetValue(page,Time.realtimeSinceStartup+20);
        for(int step=0;step<150&&Vector2.Distance(new Vector2(map.State.self.x,map.State.self.y),destination)>700;step++){
            while((bool)Field(page,"sending"))yield return null;
            var direction=(destination-new Vector2(map.State.self.x,map.State.self.y)).normalized;
            typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{direction,(int)Field(page,"socketGeneration")});yield return new WaitForSecondsRealtime(.05f);
        }
        while((bool)Field(page,"sending"))yield return null;
        typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{Vector2.zero,(int)Field(page,"socketGeneration")});yield return new WaitForSecondsRealtime(.3f);
    }
    IEnumerator Start()
    {
        Debug.Log("ROOM HTTP START: isolated real network checks");Application.runInBackground=true;
        typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18793");
        bool signedContent=SessionState.GetBool("RoomContentChecks",false);SessionState.SetBool("RoomContentChecks",false);
        if(signedContent){
            foreach(var existing in FindObjectsOfType<BootPage>())Destroy(existing.gameObject);yield return null;
            var canvas=new GameObject("Signed startup QA",typeof(RectTransform),typeof(Canvas));var boot=Instantiate(Resources.Load<GameObject>("UI01/BootPage"),canvas.transform).GetComponent<BootPage>();boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var api=boot.GetComponent<BootstrapClient>();float startupDeadline=Time.realtimeSinceStartup+90;while(api.IsBusy&&Time.realtimeSinceStartup<startupDeadline)yield return null;
            var runtime=CivilizationReset.Content.ContentRuntime.Instance;
            Check(boot.GetComponent<BootStatusPage>().Current==BootStatusPage.Stage.Ready&&runtime.GroupLoaded("entry")&&!runtime.GroupLoaded("lobby")&&!runtime.GroupLoaded("map:M001"),"actual UI01 signed startup prepares entry only");Destroy(canvas);yield return null;
            yield return runtime.Prepare("lobby");Check(runtime.Success,"signed lobby group");
        }
        yield return Call("/dev/login",null,"{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\"}");Check(status==200,"login");var token=JsonUtility.FromJson<Login>(body).token;
        yield return Call("/character/context",token,"{\"server_id\":\"local-1\"}");var context=JsonUtility.FromJson<Context>(body);
        yield return Call("/characters",token,"{\"server_id\":\"local-1\",\"session_handle\":\""+context.session_handle+"\",\"mutation_id\":\""+Guid.NewGuid().ToString("N")+"\",\"appearance_id\":\"appearance_male_01\",\"normalized_name\":\"房间"+(DateTime.UtcNow.Ticks%1000000)+"\"}");Check(status==200,"create role");
        string roleId=JsonUtility.FromJson<Created>(body).role.role_id;
        yield return Call("/v1/tutorial/skip",token,"{\"tutorial_version\":\"fd07-v1\"}");Check(status==200,"tutorial skip");
        var owner=new GameObject("QA lobby",typeof(RectTransform)).AddComponent<TutorialEntryPage>();
        foreach(var pair in new[]{new[]{"token",token},new[]{"server","local-1"},new[]{"roleId",roleId}})typeof(TutorialEntryPage).GetField(pair[0],F).SetValue(owner,pair[1]);
        typeof(TutorialEntryPage).GetField("font",F).SetValue(owner,Resources.Load<Font>("GameUI/PrototypeChinese"));
        RoomPreviewPage.Open(owner,token,"验收角色","appearance_male_01");var page=FindObjectOfType<RoomPreviewPage>();
        float queueDeadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<queueDeadline&&!((MatchView)Field(page,"matchingView")).CanCancel)yield return null;
        var matchView=(MatchView)Field(page,"matchingView");Check(matchView.CanCancel&&matchView.Current!=null&&matchView.Current.Humans==1&&matchView.Current.Bots==0,"UI07 shows actual waiting population");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../ui07-runtime-waiting.png");yield return new WaitForEndOfFrame();yield return null;
        matchView.Handle("HelpRequested");Check(matchView.HasModal,"runtime help opens");matchView.Handle("ModalClosed");matchView.Handle("CancelRequested");Check(matchView.HasModal,"runtime cancellation requires confirmation");matchView.Handle("CancelConfirmed");
        queueDeadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<queueDeadline&&page!=null)yield return null;
        Check(page==null&&owner.gameObject.activeSelf,"server-confirmed cancellation returns to lobby and destroys UI07");
        // Persist intent, destroy the page without sending DELETE, then reconstruct from disk.
        RoomPreviewPage.Open(owner,token,"验收角色","appearance_male_01");page=FindObjectOfType<RoomPreviewPage>();
        queueDeadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<queueDeadline&&Field(page,"ticket")==null)yield return null;
        var recoveryTicket=Field(page,"ticket");Check(recoveryTicket!=null,"second queue created");
        string recoveryId=(string)recoveryTicket.GetType().GetField("ticket_id").GetValue(recoveryTicket);
        Check(((MatchCancelJournal)Field(page,"cancelJournal")).Save(recoveryId),"cancel intent saved before transport");
        Destroy(page.gameObject);yield return null;
        RoomPreviewPage.Open(owner,token,"验收角色","appearance_male_01");page=FindObjectOfType<RoomPreviewPage>();
        queueDeadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<queueDeadline&&page!=null)yield return null;
        Check(page==null&&owner.gameObject.activeSelf,"persisted cancellation restored after page recreation");
        string pending;Check(new MatchCancelJournal(Application.persistentDataPath,owner.MatchRecoveryScope).Read(out pending)&&pending==null,"confirmed recovery clears record");
        RoomPreviewPage.Open(owner,token,"验收角色","appearance_male_01");page=FindObjectOfType<RoomPreviewPage>();
        queueDeadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<queueDeadline&&Field(page,"ticket")==null)yield return null;
        string originalJoin=JsonUtility.ToJson(Field(page,"ticket"));
        var savedJoin=(MatchJoinJournal.Record)Field(page,"joinRecord");Check(savedJoin!=null,"join receipt persisted while waiting");
        string operation=savedJoin.payload.operation_id;Destroy(page.gameObject);yield return null;
        RoomPreviewPage.Open(owner,token,"验收角色","appearance_male_01");page=FindObjectOfType<RoomPreviewPage>();
        queueDeadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<queueDeadline&&Field(page,"ticket")==null)yield return null;
        Check(((MatchJoinJournal.Record)Field(page,"joinRecord")).payload.operation_id==operation,"page recreation retains original operation");
        Check(JsonUtility.ToJson(Field(page,"ticket")).Contains(originalJoin.Split(new[]{"\"ticket_id\":\""},StringSplitOptions.None)[1].Split('"')[0]),"join lookup recovers original ticket");
        var phases=new System.Collections.Generic.HashSet<string>();
        float deadline=Time.realtimeSinceStartup+15;string first=null;
        while(Time.realtimeSinceStartup<deadline){yield return null;var activeView=(MatchView)Field(page,"matchingView");if(activeView!=null){var phase=(string)Field(activeView,"presentationStage");if(phase!=null)phases.Add(phase);}
            var snapshot=Field(page,"snapshot");if(snapshot!=null){first=JsonUtility.ToJson(snapshot);if(first.Contains("\"status\":\"started\"")&&first.Contains("\"timeline\":{")&&!first.Contains("\"remaining_ms\":0"))break;}}
        Check(first!=null&&first.Contains("\"status\":\"started\""),"actual page reaches server started: "+Field(page,"message"));Check((bool)Field(page,"connected"),"actual ClientWebSocket connected");Check(first.Contains("\"isBot\":true"),"server supplies explicit bot seats");
        Check(Field(page,"resultPreview")==null,"active round has no premature computed result");
        Check(phases.Contains("locked")&&phases.Contains("loading")&&phases.Contains("syncing"),"real flow presents lock, load and sync stages: "+string.Join(",",phases));
        yield return null;Check(Field(page,"matchingView")==null,"authoritative started snapshot hands off UI07 to actual room");
        string lockedTicket=JsonUtility.ToJson(Field(page,"ticket"));
        typeof(RoomPreviewPage).GetMethod("MatchingEvent",F).Invoke(page,new object[]{"CancelConfirmed"});
        deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&((bool)Field(page,"cancelMatchBusy")||(bool)Field(page,"enteringMatch")||!(bool)Field(page,"connected")))yield return null;
        var raceMap=(RoomMapView)Field(page,"mapView");
        string lockedId=lockedTicket.Split(new[]{"\"ticket_id\":\""},StringSplitOptions.None)[1].Split('"')[0];
        Check((bool)Field(page,"connected")&&raceMap.Gameplay.self.alive&&JsonUtility.ToJson(Field(page,"ticket")).Contains(lockedId),"late cancellation restores same started match without abandoning actor");
        var ticket=JsonUtility.ToJson(Field(page,"ticket"));
        typeof(RoomPreviewPage).GetMethod("CloseSocket",F).Invoke(page,null);Check(!(bool)Field(page,"connected"),"disconnect stops rendering progression");
        page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Enter",F).Invoke(page,null));deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&!(bool)Field(page,"connected"))yield return null;
        Check((bool)Field(page,"connected"),"reconnect actual page: "+Field(page,"message"));
        string before=ticket.Split(new[]{"\"ticket_id\":\""},StringSplitOptions.None)[1].Split('"')[0];
        Check(JsonUtility.ToJson(Field(page,"ticket")).Contains(before),"reconnect same ticket");
        var map=(RoomMapView)Field(page,"mapView");Check(map.Valid("fd10-development-1"),"generated map loaded before ready");
        Check(map.ActorArt(map.State.self.actor_id)=="sprite_male","server seat appearance selects actual player sprite");
        Check(map.Art("sprite_male")&&map.Art("sprite_female")&&map.Art("sprite_sentry"),"bundled world characters load");
        Check(map.ActorArt("unknown-actor")==null,"missing appearance is not guessed");
        // Bot motion can legitimately leave the local visibility radius; content admission does not require a nearby actor.
        if(!signedContent)Check(map.State.visible.Length>0,"server exposes nearby visible actors");foreach(var actor in map.State.visible)Check(map.ActorArt(actor.actor_id)!=null,"visible actor has server supplied portrait");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../room-visual-live.png");yield return new WaitForEndOfFrame();yield return null;
        if(signedContent){
            var runtime=CivilizationReset.Content.ContentRuntime.Instance;Check(runtime.Enabled&&runtime.ContentVersion=="qa-assets-v1"&&runtime.GroupLoaded("map:M001")&&runtime.HasPinnedMatch,"actual signed map admitted and pinned");
            typeof(RoomPreviewPage).GetField("confirmLeave",F).SetValue(page,true);yield return (IEnumerator)typeof(RoomPreviewPage).GetMethod("Leave",F).Invoke(page,null);yield return null;
            Check(page==null&&!runtime.HasPinnedMatch,"server confirmed leave releases real match pin");Destroy(owner.gameObject);Debug.Log("CONTENT ROOM HTTP PASS: "+checks+" assertions; actual signed lobby/map, queue cancellation, reconnect, ready, confirmed leave");EditorApplication.Exit(0);yield break;
        }
        float x=map.State.self.x;
        typeof(RoomPreviewPage).GetField("nextInput",F).SetValue(page,Time.realtimeSinceStartup+2);
        while((bool)Field(page,"sending"))yield return null;
        typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{Vector2.right,(int)Field(page,"socketGeneration")});
        yield return new WaitForSecondsRealtime(.7f);
        Check(map.State.self.x>x,"editor sends direction and receives server movement");
        float stopped=map.State.self.x;yield return new WaitForSecondsRealtime(.4f);Check(map.State.self.x==stopped,"server input timeout stops movement");
        typeof(RoomPreviewPage).GetField("nextInput",F).SetValue(page,Time.realtimeSinceStartup+20);
        for(int step=0;step<50&&Vector2.Distance(new Vector2(map.State.self.x,map.State.self.y),new Vector2(3000,3000))>850;step++){
            while((bool)Field(page,"sending"))yield return null;
            Vector2 direction=(new Vector2(3000,3000)-new Vector2(map.State.self.x,map.State.self.y)).normalized;
            typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{direction,(int)Field(page,"socketGeneration")});yield return new WaitForSecondsRealtime(.05f);
        }
        while((bool)Field(page,"sending"))yield return null;
        typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{Vector2.zero,(int)Field(page,"socketGeneration")});yield return new WaitForSecondsRealtime(.3f);
        Check(map.Gameplay!=null&&map.Gameplay.self.context!=null&&map.Gameplay.self.context.id=="A-1","server supplies contextual hiding target");
        typeof(RoomPreviewPage).GetMethod("QueueInteract",F).Invoke(page,null);yield return new WaitForSecondsRealtime(.7f);
        Check(map.Gameplay.self.hide_state=="hidden","actual client interaction completes hiding");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd11-hidden.png");yield return new WaitForEndOfFrame();yield return null;
        typeof(RoomPreviewPage).GetMethod("QueueInteract",F).Invoke(page,null);yield return new WaitForSecondsRealtime(.3f);
        Check(map.Gameplay.self.hide_state=="none"&&map.Gameplay.self.action_ack>=2,"actual client exits hiding with acknowledged intent");
        yield return MoveTo(page,map,new Vector2(4500,9000));
        Check(map.Gameplay.self.context!=null&&map.Gameplay.self.context.kind=="memory","actual contextual ground memory: "+JsonUtility.ToJson(map.Gameplay));
        typeof(RoomPreviewPage).GetMethod("QueueInteract",F).Invoke(page,null);yield return new WaitForSecondsRealtime(.8f);
        deadline=Time.realtimeSinceStartup+3; while(Time.realtimeSinceStartup<deadline&&map.Gameplay.self.memory!=2)yield return null;
        Check(map.Gameplay.self.memory==2,"actual memory pickup adds exactly two: "+JsonUtility.ToJson(map.Gameplay.self));
        yield return MoveTo(page,map,new Vector2(9000,9000));
        Check(map.Gameplay.self.context!=null&&map.Gameplay.self.context.id=="Q001","actual public task target");
        typeof(RoomPreviewPage).GetMethod("QueueInteract",F).Invoke(page,null);yield return new WaitForSecondsRealtime(2.3f);
        deadline=Time.realtimeSinceStartup+3;while(Time.realtimeSinceStartup<deadline&&map.Gameplay.self.alive&&(map.Gameplay.public_progress!=10||map.Gameplay.self.memory!=6))yield return null;
        Check(map.Gameplay.public_progress==10&&map.Gameplay.self.memory==6,"actual task completes once and grants four memory: "+JsonUtility.ToJson(map.Gameplay));
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd16-public.png");yield return new WaitForEndOfFrame();yield return null;
        yield return MoveTo(page,map,new Vector2(3000,3000));
        deadline=Time.realtimeSinceStartup+25;
        while(Time.realtimeSinceStartup<deadline&&map.Gameplay.self.role_epoch<1)yield return null;
        Check(map.Gameplay.self.role_epoch==1&&(map.Gameplay.self.role=="pursuer"||map.Gameplay.self.role=="survivor"),"actual client receives first private identity rotation");
        Check(map.Gameplay.self.objective!=null&&!string.IsNullOrEmpty(map.Gameplay.self.objective.type),"actual client receives own objective");
        Check(map.Gameplay.submit_points==null||map.Gameplay.submit_points.Length==0,"submit locations are hidden before180s");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd15-objective.png");yield return new WaitForEndOfFrame();yield return null;
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd10-room.png");yield return new WaitForEndOfFrame();yield return null;
        typeof(RoomMapView).GetProperty("FullMap").SetValue(map,true,null);yield return null;
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd10-full-map.png");yield return new WaitForEndOfFrame();yield return null;
        typeof(RoomMapView).GetProperty("FullMap").SetValue(map,false,null);
        typeof(RoomPreviewPage).GetField("nextInput",F).SetValue(page,Time.realtimeSinceStartup+30);
        for(int step=0;step<100&&map.Gameplay.self.alive&&Vector2.Distance(new Vector2(map.State.self.x,map.State.self.y),new Vector2(9000,9000))>500;step++){
            while((bool)Field(page,"sending"))yield return null;
            var direction=(new Vector2(9000,9000)-new Vector2(map.State.self.x,map.State.self.y)).normalized;
            typeof(RoomPreviewPage).GetMethod("SendMove",F).Invoke(page,new object[]{direction,(int)Field(page,"socketGeneration")});yield return new WaitForSecondsRealtime(.05f);
        }
        bool sawNpc=map.Gameplay.npcs!=null&&map.Gameplay.npcs.Length>0,captured=false;
        deadline=Time.realtimeSinceStartup+15;
        while(Time.realtimeSinceStartup<deadline&&map.Gameplay.self.alive){
            sawNpc|=map.Gameplay.npcs!=null&&map.Gameplay.npcs.Length>0;
            if(!captured&&Array.Exists(map.Gameplay.npcs??new RoomGameplay.Npc[0],n=>n.state=="telegraph")){captured=true;ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd14-patrol.png");yield return new WaitForEndOfFrame();}
            yield return null;
        }
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd14-eliminated.png");yield return new WaitForEndOfFrame();yield return null;
        Check(sawNpc,"actual client receives visible patrols");
        Check(!map.Gameplay.self.alive&&map.Gameplay.self.health==0,"actual server patrol eliminates stationary client");
        Check(!string.IsNullOrEmpty(map.Gameplay.self.elimination_reason),"actual client displays server elimination reason");
        typeof(RoomPreviewPage).GetMethod("CloseSocket",F).Invoke(page,null);
        page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Enter",F).Invoke(page,null));deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline&&!(bool)Field(page,"connected"))yield return null;
        Check((bool)Field(page,"connected")&&!map.Gameplay.self.alive,"actual reconnect endpoint cannot revive eliminated actor");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd17-eliminated.png");yield return new WaitForEndOfFrame();yield return null;
        typeof(RoomPreviewPage).GetMethod("CycleSpectate",F).Invoke(page,new object[]{1});
        var observed=(RoomMapView)Field(page,"spectatorMap");deadline=Time.realtimeSinceStartup+5;
        while(Time.realtimeSinceStartup<deadline&&observed.State==null)yield return null;
        Check(observed.State!=null&&observed.State.self.actor_id!=map.State.self.actor_id,"actual server spectator camera belongs to selected actor");
        Check(observed.Gameplay.self.objective==null&&string.IsNullOrEmpty(observed.Gameplay.self.role),"spectator render model has no private objective or identity");
        Check(observed.Gameplay.self.health>0&&observed.Gameplay.self.health<=3,"spectator health bar receives living target's public health");
        string watched=observed.State.self.actor_id;typeof(RoomPreviewPage).GetMethod("CycleSpectate",F).Invoke(page,new object[]{1});deadline=Time.realtimeSinceStartup+5;
        while(Time.realtimeSinceStartup<deadline&&(observed.State==null||observed.State.self.actor_id==watched))yield return null;
        Check(observed.State!=null&&observed.State.self.actor_id!=watched,"actual client switches spectator target");
        ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd17-spectating.png");yield return new WaitForEndOfFrame();yield return null;
        typeof(RoomPreviewPage).GetMethod("QueueSpectate",F).Invoke(page,new object[]{""});deadline=Time.realtimeSinceStartup+5;
        while(Time.realtimeSinceStartup<deadline&&observed.State!=null)yield return null;
        Check(observed.State==null,"stop spectating clears camera");
        if(SessionState.GetBool("RoomResultClock",false)){
            SessionState.SetBool("RoomResultClock",false);System.IO.File.WriteAllText(Application.dataPath+"/../../fd18-offset.txt","300000");
            deadline=Time.realtimeSinceStartup+8;while(Time.realtimeSinceStartup<deadline&&map.Gameplay.result_preview==null)yield return null;
            Check(map.Gameplay.result_preview!=null&&map.Gameplay.result_preview.outcome=="eliminated","actual frozen outcome respects prior elimination");
            Check(map.Gameplay.result_preview.score_breakdown.public_task==4,"actual completed public task remains scored after death");
            string digest=map.Gameplay.result_preview.digest;
            yield return (IEnumerator)typeof(RoomPreviewPage).GetMethod("QueryResult",F).Invoke(page,null);
            var result=(RoomGameplay.ResultPreview)Field(page,"resultPreview");Check(result!=null&&result.digest==digest,"actual authenticated result query matches frozen socket digest");
            deadline=Time.realtimeSinceStartup+10;while(Time.realtimeSinceStartup<deadline&&!(bool)Field(page,"developmentCommitted"))yield return null;
            Check((bool)Field(page,"developmentCommitted"),"actual client observes atomic development settlement");
            Check((string)Field(page,"settledCoins")=="0","eliminated player receives no test coins");
            typeof(RoomPreviewPage).GetField("scroll",F).SetValue(page,new Vector2(0,10000));yield return null;
            ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd18-result.png");yield return new WaitForEndOfFrame();yield return null;
        }
        Destroy(page.gameObject);Destroy(owner.gameObject);yield return null;
        Debug.Log("FD18 ROOM HTTP PASS: "+checks+" assertions; actual editor socket/movement, no game build");EditorApplication.Exit(0);
    }
}
