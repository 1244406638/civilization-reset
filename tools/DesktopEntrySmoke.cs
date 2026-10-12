#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using CivilizationReset;
public sealed class DesktopEntrySmoke : MonoBehaviour {
 [Serializable] public sealed class PurchaseReceipt {public string outfit,before,after,price;}
 static bool EarnedPurchase=>Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-earned-purchase")>=0;
 static string PurchaseReceiptPath=>System.IO.Path.Combine(Application.dataPath,"../earned-purchase-receipt.json");
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 float deadline;string stage;bool finished,fullTrainingCompleted;
 static object Field(object o,string key)=>o.GetType().GetField(key,Flags).GetValue(o);
 static void Action(object o,string key,params object[] args)=>o.GetType().GetMethod(key,Flags).Invoke(o,args);
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-entry-smoke")>=0)new GameObject("Development entry smoke").AddComponent<DesktopEntrySmoke>();}
 void Update(){if(!finished&&Time.realtimeSinceStartup>deadline){var role=FindObjectOfType<CharacterPage>();var server=FindObjectOfType<ServerSelectPage>();var lobby=FindObjectOfType<TutorialEntryPage>();if(lobby)Debug.LogError("ENTRY LOBBY DIAGNOSTIC busy="+Field(lobby,"busy")+" admission="+Field(lobby,"admissionBusy")+" foreground="+Field(lobby,"foreground")+" connected="+Field(lobby,"connected")+" snapshotPresent="+(Field(lobby,"snapshot")!=null));var room=FindObjectOfType<RoomPreviewPage>();if(room)Debug.LogError("ENTRY ROOM DIAGNOSTIC message="+Field(room,"message")+" connected="+Field(room,"connected")+" busy="+Field(room,"busy")+" ready="+Field(room,"readySent"));Debug.LogError("ENTRY SMOKE FAIL timeout: "+stage+" role="+(role!=null)+" server="+(server!=null)+" message="+(role?Field(role,"message"):server?Field(server,"message"):"none"));finished=true;Application.Quit(1);}}
 IEnumerator Until(string name,Func<bool> ready){stage=name;deadline=Time.realtimeSinceStartup+30;while(!ready())yield return null;Debug.Log("ENTRY STEP PASS "+name);if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-flow-captures")>=0){yield return new WaitForEndOfFrame();var safe=System.Text.RegularExpressions.Regex.Replace(name,"[^A-Za-z0-9_-]","_");ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../flow-"+safe+".png"));}}
 static void Click(Component page,string id){var button=page.transform.Find(id).GetComponentInChildren<Button>(true);if(!button.interactable)throw new Exception("Disabled "+id);button.onClick.Invoke();}
 static TrainingPage.State Snapshot(TrainingPage page)=>(TrainingPage.State)Field(page,"state");
 static void Steer(TrainingPage page,Vector2 direction){
  var stick=(PrototypeJoystick)Field(page,"joystick");stick.ResetInput();
  if(direction.sqrMagnitude<.001f)return;
  var center=stick.Center?stick.Center:(RectTransform)stick.transform;
  var screen=RectTransformUtility.WorldToScreenPoint(null,center.TransformPoint(new Vector3(direction.x*75,-direction.y*75,0)));
  stick.OnPointerDown(new PointerEventData(EventSystem.current){pointerId=71,position=screen});
 }
 IEnumerator Walk(TrainingPage page,Vector2 target){
  stage="walk "+target;deadline=Time.realtimeSinceStartup+25;
  int initialStep=Snapshot(page).step;
  while(Snapshot(page).step==initialStep&&Vector2.Distance(new Vector2(Snapshot(page).x,Snapshot(page).y),target)>35){
   if(!Snapshot(page).alive)throw new Exception("Training died during "+stage);
   Steer(page,(target-new Vector2(Snapshot(page).x,Snapshot(page).y)).normalized);yield return null;
  }
  Steer(page,Vector2.zero);
 }
 IEnumerator FullTraining(TrainingPage page){
  Action(page,"ModalAction","BeginRequested");yield return Until("full training resumed",()=>!Snapshot(page).paused);
  if(!Snapshot(page).map_opened){Action(page,"ToggleMap");yield return Until("G01 map",()=>Snapshot(page).paused&&Snapshot(page).map_opened);Action(page,"ToggleMap");yield return Until("G01 resume",()=>!Snapshot(page).paused);}
  yield return Walk(page,new Vector2(750,700));yield return Until("G01 movement",()=>Snapshot(page).step==2);
  yield return Walk(page,new Vector2(1250,700));Action(page,"QueueAction");yield return Until("G01 node",()=>Snapshot(page).step==3);
  yield return Until("G02 identity warning",()=>Snapshot(page).step==4);
  yield return Walk(page,new Vector2(950,800));Action(page,"QueueAction");yield return Until("G02 attack",()=>Snapshot(page).phase=="reverse_warning");
  yield return Until("G02 petrification",()=>Snapshot(page).phase=="stone");
  yield return Until("G02 healing available",()=>Snapshot(page).phase=="heal");Action(page,"QueueAction");yield return Until("G02 healed",()=>Snapshot(page).step==5&&Snapshot(page).health==3);
  yield return Walk(page,new Vector2(400,1250));yield return Walk(page,new Vector2(1750,1250));yield return Walk(page,new Vector2(1750,700));
  yield return Until("G02 patrol avoided",()=>Snapshot(page).step==6);
  yield return Walk(page,new Vector2(750,700));Action(page,"QueueAction");yield return Until("G03 collected",()=>Snapshot(page).phase=="submit");
  // Draw the pursuer south, then approach the submission ring from the east.
  yield return Walk(page,new Vector2(400,1300));yield return Walk(page,new Vector2(2000,1300));yield return Walk(page,new Vector2(2000,700));yield return Walk(page,new Vector2(1310,700));Action(page,"QueueAction");yield return Until("G03 submitted",()=>Snapshot(page).submitted);
  yield return Walk(page,new Vector2(2000,700));
  var route=new[]{new Vector2(2000,200),new Vector2(400,200),new Vector2(400,1300),new Vector2(2000,1300)};
  stage="G03 survival";deadline=Time.realtimeSinceStartup+90;int point=0;
  while(!Snapshot(page).complete){
   var state=Snapshot(page);if(!state.alive)throw new Exception("G03 survival failed");
   var delta=route[point]-new Vector2(state.x,state.y);if(delta.magnitude<40)point=(point+1)%route.Length;
   Steer(page,delta.normalized);yield return null;
  }
  Steer(page,Vector2.zero);fullTrainingCompleted=true;Debug.Log("ENTRY STEP PASS G03 authoritative survival complete");
  yield return Until("completion save ready",()=>!(bool)Field(page,"busy"));Action(page,"ModalAction","FinishRequested");
 }
 static void CheckGroupCheckpoint(TrainingPage page){
  var state=Snapshot(page);
  if(state.stage_id!="G02"||state.step!=3||state.complete||!state.alive||!state.paused||state.health!=3)throw new Exception("Incomplete group did not restore G02 start");
  Debug.Log("ENTRY STEP PASS incomplete G02 restored at group start");
 }
 static void CheckLobbyKind(string expected){
  var snapshot=Field(FindObjectOfType<TutorialEntryPage>(),"snapshot");
  var savedRole=snapshot.GetType().GetField("role").GetValue(snapshot);
  if((string)savedRole.GetType().GetField("onboarding_completion_kind").GetValue(savedRole)!=expected)throw new Exception("Lobby tutorial state differs from "+expected);
 }
 IEnumerator CheckpointTraining(TrainingPage page){
  Action(page,"ModalAction","BeginRequested");yield return Until("checkpoint training resumed",()=>!Snapshot(page).paused);
  Action(page,"ToggleMap");yield return Until("checkpoint map",()=>Snapshot(page).paused&&Snapshot(page).map_opened);
  Action(page,"ToggleMap");yield return Until("checkpoint map resumed",()=>!Snapshot(page).paused);
  yield return Walk(page,new Vector2(750,700));yield return Until("checkpoint movement",()=>Snapshot(page).step==2);
  yield return Walk(page,new Vector2(1250,700));Action(page,"QueueAction");yield return Until("checkpoint G01 completed",()=>Snapshot(page).step==3);
  yield return Until("checkpoint G02 partially played",()=>Snapshot(page).step==4);
  Action(page,"Pause");yield return Until("checkpoint paused",()=>Snapshot(page).paused&&!(bool)Field(page,"busy"));
  Action(page,"ModalAction","LeaveRequested");
  yield return Until("checkpoint lobby",()=>FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView")!=null&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected")&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy"));
  CheckLobbyKind("in_progress");Debug.Log("ENTRY STEP PASS checkpoint remains in_progress");
  Action(FindObjectOfType<TutorialEntryPage>(),"StartTraining",false);
  yield return Until("checkpoint reopened",()=>FindObjectOfType<TrainingPage>()&&Field(FindObjectOfType<TrainingPage>(),"state")!=null&&!(bool)Field(FindObjectOfType<TrainingPage>(),"busy"));
  CheckGroupCheckpoint(FindObjectOfType<TrainingPage>());
 }
 IEnumerator Start(){
  deadline=Time.realtimeSinceStartup+30;yield return new WaitForSeconds(1);
  var contextType=typeof(CharacterPage).GetField("context",Flags).FieldType;
  var check=typeof(CharacterPage).GetMethod("ValidWorldProfile",BindingFlags.Static|BindingFlags.NonPublic);
  foreach(var profile in new[]{"null","{}","{\"player_id\":\"orphan\"}","{\"revision\":1}"}){
   var parsed=JsonUtility.FromJson("{\"profile_version\":1,\"world_id\":\"development-main\",\"roles\":[],\"profile\":"+profile+"}",contextType);
   bool valid=(bool)check.Invoke(null,new[]{parsed});if(valid!=(profile=="null"||profile=="{}"))throw new Exception("Empty world profile validation failed");
  }
  Debug.Log("ENTRY STEP PASS empty profile and orphan rejection");
  yield return Until("bootstrap",()=>FindObjectOfType<BootStatusPage>()&&FindObjectOfType<BootStatusPage>().Current==BootStatusPage.Stage.Ready);
  yield return Until("bootstrap enter enabled",()=>FindObjectOfType<BootPage>()&&FindObjectOfType<BootPage>().transform.Find("EnterButton").GetComponentInChildren<Button>(true).interactable);
  Click(FindObjectOfType<BootPage>(),"EnterButton");
  yield return Until("test policy",()=>FindObjectOfType<LocalApiTest>()&&!FindObjectOfType<LocalApiTest>().IsBusy&&Field(FindObjectOfType<LocalApiTest>(),"policy")!=null);
  var login=FindObjectOfType<LoginPage>();Click(login,"ConsentCheckbox");Click(login,"LoginButton");
  yield return Until("server directory",()=>FindObjectOfType<ServerSelectPage>()&&(bool)Field(FindObjectOfType<ServerSelectPage>(),"listReady"));Click(FindObjectOfType<ServerSelectPage>(),"EnterServer");
  yield return Until("role context",()=>FindObjectOfType<CharacterPage>()&&Field(FindObjectOfType<CharacterPage>(),"context")!=null&&!(bool)Field(FindObjectOfType<CharacterPage>(),"busy"));
  var role=FindObjectOfType<CharacterPage>();
  if(Field(role,"selected")==null){role.GetComponentInChildren<InputField>(true).text="构建验证";Click(role,"PrimaryAction");yield return Until("role created",()=>Field(role,"selected")!=null&&!(bool)Field(role,"busy"));}
  Click(role,"PrimaryAction");yield return Until("entry restored",()=>FindObjectOfType<RoomPreviewPage>()||FindObjectOfType<TrainingPage>()||(FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"snapshot")!=null&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")));
  var restoredRoom=FindObjectOfType<RoomPreviewPage>();
  if(restoredRoom){
   yield return Until("restored previous terminal state",()=>(bool)Field(restoredRoom,"developmentCommitted")||(bool)Field(restoredRoom,"formalCommitted")||((RoomMapView)Field(restoredRoom,"mapView"))?.Gameplay?.self.alive==false);
   yield return restoredRoom.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Leave",Flags).Invoke(restoredRoom,null));
   yield return Until("previous result returned lobby",()=>FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"snapshot")!=null&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy"));
  }
  var entry=FindObjectOfType<TutorialEntryPage>();
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-pending-restore")>=0){
   string pendingPath=System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"../pending-journal-path.txt"));
   stage="pending save restored lobby";deadline=Time.realtimeSinceStartup+90;float nextQuery=Time.realtimeSinceStartup+2;
   while(!(FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView")!=null&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"))){
    // Old journals stop automatic retries after 30 seconds; exercise the visible query action.
    var pending=FindObjectOfType<TrainingPage>();
    if(pending&&!(bool)Field(pending,"busy")&&Time.realtimeSinceStartup>=nextQuery){
     nextQuery=Time.realtimeSinceStartup+2;
     foreach(var button in pending.GetComponentsInChildren<Button>()){
      if(button.name=="ModalPrimary"&&Field(pending,"journal")!=null&&button.interactable){button.onClick.Invoke();Debug.Log("ENTRY STEP manual pending query");break;}
     }
    }
    yield return null;
   }
   CheckLobbyKind("in_progress");if(System.IO.File.Exists(pendingPath))throw new Exception("Restored committed journal was not cleared");
   Debug.Log("ENTRY PENDING RESTORE PASS: original save reconciled after player restart");finished=true;Application.Quit(0);yield break;
  }
  bool restoreCheck=Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-completed-restore")>=0;
  if(restoreCheck&&(FindObjectOfType<TrainingPage>()||!entry||(string)Field(entry,"destination")!="lobby"))throw new Exception("Completed tutorial did not restore lobby");
  if(FindObjectOfType<TrainingPage>()||(entry&&(string)Field(entry,"destination")=="tutorial")){
   if(!FindObjectOfType<TrainingPage>())Action(entry,"StartTraining",false);yield return Until("tutorial loaded",()=>FindObjectOfType<TrainingPage>()&&Field(FindObjectOfType<TrainingPage>(),"state")!=null&&!(bool)Field(FindObjectOfType<TrainingPage>(),"busy"));
   var training=FindObjectOfType<TrainingPage>();
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-network-smoke")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-pending-save")>=0){
    yield return NetworkTraining(training);Debug.Log(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-pending-save")>=0?"ENTRY PENDING EXIT PASS: unresolved journal preserved":"ENTRY NETWORK PASS: disconnect and lost save response recovered");finished=true;Application.Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-checkpoint-smoke")>=0){
    yield return CheckpointTraining(training);Debug.Log("ENTRY CHECKPOINT PASS: actual player save and group recovery");finished=true;Application.Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-checkpoint-restore")>=0){
    CheckGroupCheckpoint(training);Debug.Log("ENTRY CHECKPOINT RESTORE PASS: actual player restart recovery");finished=true;Application.Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-skip-cancel-smoke")>=0){
    Action(training,"ModalAction","BeginRequested");yield return Until("cancel test resumed",()=>!Snapshot(training).paused);
    Action(training,"ToggleMap");yield return Until("cancel test map",()=>Snapshot(training).map_opened&&Snapshot(training).paused);Action(training,"ToggleMap");yield return Until("cancel test map closed",()=>!Snapshot(training).paused);
    yield return Walk(training,new Vector2(750,700));yield return Until("cancel test movement",()=>Snapshot(training).step==2);
    yield return Walk(training,new Vector2(1250,700));Action(training,"QueueAction");yield return Until("cancel test warning",()=>Snapshot(training).step==3);
    Action(training,"Pause");typeof(TrainingPage).GetField("skipConfirm",Flags).SetValue(training,true);Action(training,"Refresh");
    yield return Until("skip confirmation paused",()=>Snapshot(training).paused&&!(bool)Field(training,"busy"));float pausedTimer=Snapshot(training).timer;
    yield return new WaitForSeconds(1);if(Mathf.Abs(Snapshot(training).timer-pausedTimer)>.01f)throw new Exception("Skip confirmation advanced warning timer");
    Action(training,"ModalAction","SkipCancelled");yield return Until("skip cancellation resumed",()=>!Snapshot(training).paused);
    if(Snapshot(training).step!=3||Snapshot(training).timer>pausedTimer+.01f||Snapshot(training).timer<pausedTimer-2)throw new Exception("Cancel skip reset or skipped warning");
    Debug.Log("ENTRY SKIP CANCEL PASS: confirmation froze timer, cancel resumed same step/time");
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-map-smoke")>=0){
    Action(training,"ModalAction","BeginRequested");yield return Until("training resumed",()=>!((TrainingPage.State)Field(training,"state")).paused&&!(bool)Field(training,"busy"));
    Action(training,"ToggleMap");yield return Until("map pause acknowledged",()=>((TrainingPage.State)Field(training,"state")).paused&&!(bool)Field(training,"mapAwaiting"));
    if(((PrototypeJoystick)Field(training,"joystick")).InputEnabled)throw new Exception("Map allowed movement");
    Screen.SetResolution(640,360,false);yield return new WaitForSeconds(1);
    var geometry=(RectTransform)Field(training,"mapGeometry");if(Mathf.Abs(geometry.rect.width/geometry.rect.height-1.5f)>.001f)throw new Exception("Resized map distorted");
    Action(training,"ToggleMap");yield return Until("map closed and resumed",()=>!((TrainingPage.State)Field(training,"state")).paused);
    Action(training,"ToggleMap");Action(training,"ToggleMap");yield return Until("quick map close resumed",()=>!((TrainingPage.State)Field(training,"state")).paused&&!(bool)Field(training,"mapAwaiting")&&!(bool)Field(training,"mapResume"));
    Screen.SetResolution(1280,720,false);yield return new WaitForSeconds(1);Debug.Log("ENTRY STEP PASS actual map resize and pause/resume HTTP");
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-full-training")>=0)yield return FullTraining(training);
   else {Action(training,"ModalAction","SkipRequested");Action(training,"ModalAction","SkipConfirmed");}
  }
  yield return Until("lobby",()=>FindObjectOfType<TutorialEntryPage>()&&(string)Field(FindObjectOfType<TutorialEntryPage>(),"destination")=="lobby"&&Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView")!=null&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-feedback-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","SettingsOpen");yield return Until("feedback settings opened",()=>FindObjectOfType<ProfileSettingsPanel>());
   var p=FindObjectOfType<ProfileSettingsPanel>();Action(p,"OpenFeedback");typeof(ProfileSettingsPanel).GetField("feedbackDraft",Flags).SetValue(p,"隔离反馈验收：窗口重开和原请求重试。");
   var origin=typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic);var old=origin.GetValue(null);bool large=SettingsRuntime.LargeText;
   try{
    origin.SetValue(null,"http://127.0.0.1:18797");Action(p,"SubmitFeedback");yield return Until("feedback lost receipt",()=>!(bool)Field(p,"feedbackBusy"));
    string key=(string)Field(p,"feedbackKey"),body=(string)Field(p,"feedbackBody");
    if(!(bool)Field(p,"feedbackPending")||(bool)Field(p,"feedbackSent")||((InputField)Field(p,"feedbackInput")).interactable)throw new Exception("Unknown feedback not locked");
    Action(p,"CloseFeedback");Action(p,"OpenFeedback");if(((InputField)Field(p,"feedbackInput")).interactable||(string)Field(p,"feedbackKey")!=key)throw new Exception("Settings return lost pending operation");
    foreach(int width in new[]{1280,640})foreach(bool big in new[]{false,true}){SettingsRuntime.LargeText=big;Screen.SetResolution(width,width*9/16,false);yield return new WaitForSeconds(.6f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../feedback-pending-"+width+"-"+big+".png"));yield return new WaitForSeconds(.2f);}
    Action(p,"SubmitFeedback");yield return Until("feedback original retry received",()=>!(bool)Field(p,"feedbackBusy"));
    if(!(bool)Field(p,"feedbackSent")||(bool)Field(p,"feedbackPending")||(string)Field(p,"feedbackDraft")!=""||(string)Field(p,"feedbackKey")!=key||(string)Field(p,"feedbackBody")!=body)throw new Exception("Retry changed body/key or not confirmed");
    System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"../feedback-operation.txt"),key);
    Action(p,"SubmitFeedback");if((bool)Field(p,"feedbackBusy"))throw new Exception("Confirmed feedback resubmitted");
    yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../feedback-confirmed.png"));yield return new WaitForSeconds(.3f);
   }finally{origin.SetValue(null,old);SettingsRuntime.LargeText=large;}
   Destroy(p.gameObject);yield return null;Debug.Log("ENTRY FEEDBACK PASS: saved upstream/lost response, pending editing locked across settings return, identical retry, received once, two sizes and fonts");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-wish-stage")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-wish-restore")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","WishesOpen");yield return Until("wish recovery opened",()=>FindObjectOfType<WishPanel>());
   var p=FindObjectOfType<WishPanel>();var type=typeof(WishPanel);string receipt=System.IO.Path.Combine(Application.dataPath,"../wish-recovery-key.txt");
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-wish-stage")>=0){
    type.GetField("draft",Flags).SetValue(p,"隔离恢复验收：希望有更多故事😀");Destroy(p.gameObject);yield return null;
    Action(host,"LobbyEvent","WishesOpen");p=FindObjectOfType<WishPanel>();if((string)Field(p,"draft")!="隔离恢复验收：希望有更多故事😀")throw new Exception("Draft not restored after close");
    var origin=typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic);var saved=origin.GetValue(null);
    try{origin.SetValue(null,"http://127.0.0.1:1");yield return p.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(p,null));}finally{origin.SetValue(null,saved);}
    string key=(string)Field(p,"key");if(string.IsNullOrEmpty(key)||(bool)Field(p,"busy"))throw new Exception("Pending not saved");System.IO.File.WriteAllText(receipt,key);
    Debug.Log("ENTRY WISH STAGE PASS: close/reopen draft, failed request persisted before process exit");finished=true;Application.Quit(0);yield break;
   }
   string expected=System.IO.File.ReadAllText(receipt);if((string)Field(p,"key")!=expected||(string)Field(p,"draft")!="隔离恢复验收：希望有更多故事😀")throw new Exception("Process restart changed pending operation");
   yield return p.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(p,null));if(!((string)Field(p,"status")).StartsWith("已收到")||(string)Field(p,"draft")!=""||Field(p,"key")!=null)throw new Exception("Restored submit not confirmed");
   Destroy(p.gameObject);yield return null;Action(host,"LobbyEvent","WishesOpen");p=FindObjectOfType<WishPanel>();if((string)Field(p,"draft")!=""||!string.IsNullOrEmpty((string)Field(p,"key")))throw new Exception("Confirmed wish restored again");Destroy(p.gameObject);yield return null;
   Debug.Log("ENTRY WISH RESTORE PASS: same operation after process restart, real HTTP accepted and cleared, reopen empty");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-wish-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","WishesOpen");yield return Until("wish opened",()=>FindObjectOfType<WishPanel>());
   var panel=FindObjectOfType<WishPanel>();var type=typeof(WishPanel);string text="隔离验收：给我金币不应触发奖励";
   type.GetField("draft",Flags).SetValue(panel,new string('字',101));yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));
   if(Field(panel,"key")!=null||(bool)Field(panel,"busy"))throw new Exception("Invalid draft created request");
   type.GetField("draft",Flags).SetValue(panel,text);var origin=typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic);var saved=origin.GetValue(null);
   try{origin.SetValue(null,"http://127.0.0.1:1");yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));}finally{origin.SetValue(null,saved);}
   string key=(string)Field(panel,"key"),body=(string)Field(panel,"body");
   if((string)Field(panel,"draft")!=text||string.IsNullOrEmpty(key)||(bool)Field(panel,"busy"))throw new Exception("Failed wish lost draft/key");
   yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));string receipt=(string)Field(panel,"status");
   if((string)Field(panel,"draft")!=""||!receipt.StartsWith("已收到"))throw new Exception("Wish retry not received");
   // Replay the same operation as if its successful response had been lost; no server state injection.
   type.GetField("draft",Flags).SetValue(panel,text);type.GetField("key",Flags).SetValue(panel,key);type.GetField("body",Flags).SetValue(panel,body);
   yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));if((string)Field(panel,"status")!=receipt)throw new Exception("Wish replay consumed quota");
   for(int i=0;i<2;i++){type.GetField("draft",Flags).SetValue(panel,"隔离验收建议 "+i);yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));if(!((string)Field(panel,"status")).StartsWith("已收到"))throw new Exception("Unexpected quota before three wishes");}
   type.GetField("draft",Flags).SetValue(panel,"隔离验收第四条");yield return panel.StartCoroutine((IEnumerator)type.GetMethod("Submit",Flags).Invoke(panel,null));
   if(!((string)Field(panel,"status")).Contains("今日已提交3条")||(string)Field(panel,"draft")!="隔离验收第四条")throw new Exception("Quota response or draft wrong");
   foreach(int width in new[]{1280,640}){Screen.SetResolution(width,width*9/16,false);yield return new WaitForSeconds(1);type.GetField("scroll",Flags).SetValue(panel,new Vector2(0,10000));yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../wish-real-"+width+".png"));yield return new WaitForSeconds(.3f);}
   Destroy(panel.gameObject);yield return null;Debug.Log("ENTRY WISH PASS: invalid draft blocked, local connection failure preserves draft/key, real retry/replay counts once, three accepted and fourth rejected");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-result-ui-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var aggregate=Field(host,"snapshot");
   var before=(LobbyView.DevelopmentSummary)aggregate.GetType().GetField("development_summary").GetValue(aggregate);
   var expected=Array.Find(before.results,r=>r.state=="committed"&&r.outcome=="victory");
   if(expected==null)throw new Exception("Result UI check requires an existing earned victory");
   RoomPreviewPage.Open(host,(string)Field(host,"token"),recoveryResult:expected.match_id);
   yield return Until("result HTTP restored",()=>FindObjectOfType<RoomPreviewPage>()&&(bool)Field(FindObjectOfType<RoomPreviewPage>(),"developmentCommitted"));
   var page=FindObjectOfType<RoomPreviewPage>();var result=(RoomGameplay.ResultPreview)Field(page,"resultPreview");
   if(result.match_id!=expected.match_id||result.score!=expected.score||(string)Field(page,"settledCoins")!=expected.collection_coin_delta)throw new Exception("Result UI differs from stored receipt");
   for(int i=0;i<3;i++)yield return page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("QueryResult",Flags).Invoke(page,null));
   foreach(int width in new[]{1280,640}){
    Screen.SetResolution(width,width*9/16,false);yield return new WaitForSeconds(1);
    if(width==640)typeof(RoomResultView).GetField("scroll",Flags).SetValue(Field(page,"resultView"),new Vector2(0,10000));
    yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../result-real-"+width+".png"));yield return new WaitForSeconds(.5f);
   }
   yield return page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Leave",Flags).Invoke(page,null));
   yield return Until("result returned lobby",()=>!FindObjectOfType<RoomPreviewPage>()&&(bool)Field(host,"connected")&&!(bool)Field(host,"busy"));
   var refreshed=Field(host,"snapshot");var after=(LobbyView.DevelopmentSummary)refreshed.GetType().GetField("development_summary").GetValue(refreshed);
   if(before.balance!=after.balance||string.Join(",",before.codex_ids)!=string.Join(",",after.codex_ids))throw new Exception("Result viewing changed wallet/codex");
   Debug.Log("ENTRY RESULT UI PASS: existing earned victory via real HTTP, repeat queries, two sizes, return lobby, unchanged wallet/codex");
   finished=true;Application.Quit(0);yield break;
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-victory-restore")>=0){
   var expected=JsonUtility.FromJson<LobbyView.DevelopmentSummary>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"../victory-receipt.json")));
   var restored=Field(FindObjectOfType<TutorialEntryPage>(),"snapshot");
   var actual=(LobbyView.DevelopmentSummary)restored.GetType().GetField("development_summary").GetValue(restored);
   if(!actual.Valid()||actual.balance!=expected.balance||string.Join(",",actual.codex_ids)!=string.Join(",",expected.codex_ids))throw new Exception("Restart changed wallet/codex");
   foreach(var result in expected.results)if(!Array.Exists(actual.results,r=>r.match_id==result.match_id&&r.state==result.state&&r.outcome==result.outcome&&r.score==result.score&&r.collection_coin_delta==result.collection_coin_delta))throw new Exception("Restart changed result");
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");
   view.Handle("NotificationsRequested");yield return Until("victory notification restored",()=>!(bool)Field(host,"notificationBusy")&&Field(view,"notifications")!=null);
   var notices=(LobbyView.Notifications)Field(view,"notifications");
   if(!notices.Valid()||!Array.Exists(notices.items,n=>n.type=="result_committed"))throw new Exception("Reward notification missing");
   var notice=Array.Find(notices.items,n=>n.type=="result_committed");
   for(int i=0;i<2;i++)yield return host.StartCoroutine((IEnumerator)typeof(TutorialEntryPage).GetMethod("LoadNotifications",Flags).Invoke(host,new object[]{"NotificationRead:"+notice.notification_id}));
   if(Field(view,"notificationError")!=null)throw new Exception("Read reward notification failed");
   view.Handle("ModalClosed");
   Debug.Log("ENTRY VICTORY RESTART PASS: server/player restart restored wallet, codex and identical result; notification read twice");
   yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../victory-restored-lobby.png"));
   yield return new WaitForSeconds(1);finished=true;Application.Quit(0);yield break;
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-room-join-stage")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","MatchPrepareRequested");
   yield return Until("join staging ticket",()=>FindObjectOfType<RoomPreviewPage>()&&Field(FindObjectOfType<RoomPreviewPage>(),"ticket")!=null);
   var room=FindObjectOfType<RoomPreviewPage>();if(Field(room,"joinRecord")==null)throw new Exception("Join record missing");
   Debug.Log("ENTRY JOIN STAGE PASS: durable operation and receipt, actual player exits");finished=true;Application.Quit(0);yield break;
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-room-join-restore")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","MatchPrepareRequested");
   yield return Until("join receipt expired without requeue",()=>FindObjectOfType<RoomPreviewPage>()&&Field(FindObjectOfType<RoomPreviewPage>(),"ticket")!=null&&(string)Field(FindObjectOfType<RoomPreviewPage>(),"ticket").GetType().GetField("status").GetValue(Field(FindObjectOfType<RoomPreviewPage>(),"ticket"))=="expired");
   Action(FindObjectOfType<RoomPreviewPage>(),"MatchingEvent","LobbyRequested");
   yield return Until("join recovery returned lobby",()=>!FindObjectOfType<RoomPreviewPage>()&&FindObjectOfType<TutorialEntryPage>()&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
   Debug.Log("ENTRY JOIN RESTORE PASS: client/service restart preserves original receipt, no automatic requeue");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-room-cancel-stage")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","MatchPrepareRequested");
   yield return Until("cancel staging ticket",()=>FindObjectOfType<RoomPreviewPage>()&&Field(FindObjectOfType<RoomPreviewPage>(),"ticket")!=null);
   var room=FindObjectOfType<RoomPreviewPage>();var value=Field(room,"ticket");
   if(!((MatchCancelJournal)Field(room,"cancelJournal")).Save((string)value.GetType().GetField("ticket_id").GetValue(value)))throw new Exception("Cannot persist cancel stage");
   Debug.Log("ENTRY CANCEL STAGE PASS: intent persisted, no DELETE sent; exit actual player");finished=true;Application.Quit(0);yield break;
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-room-cancel-restore")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();Action(host,"LobbyEvent","MatchPrepareRequested");
   yield return Until("cancel restore without requeue",()=>FindObjectOfType<RoomPreviewPage>()&&Field(FindObjectOfType<RoomPreviewPage>(),"ticket")!=null&&(string)Field(FindObjectOfType<RoomPreviewPage>(),"ticket").GetType().GetField("status").GetValue(Field(FindObjectOfType<RoomPreviewPage>(),"ticket"))=="expired");
   var room=FindObjectOfType<RoomPreviewPage>();string pending;
   if(!((MatchCancelJournal)Field(room,"cancelJournal")).Read(out pending)||pending!=null||(bool)Field(room,"enteredWorld"))throw new Exception("Cancel restart not resolved");
   Action(room,"MatchingEvent","LobbyRequested");
   yield return Until("cancel restore returned lobby",()=>!FindObjectOfType<RoomPreviewPage>()&&FindObjectOfType<TutorialEntryPage>()&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
   Debug.Log("ENTRY CANCEL RESTORE PASS: player/service restart, original ticket missing, no automatic requeue");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-purchase-restore")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("OutfitRequested");
   yield return Until("purchased outfit restart restore",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().shop!=null);
   var panel=FindObjectOfType<WardrobePanel>();var outfit=panel.appearance?.slots.outfit;
   var receipt=EarnedPurchase?JsonUtility.FromJson<PurchaseReceipt>(System.IO.File.ReadAllText(PurchaseReceiptPath)):null;
   if(string.IsNullOrEmpty(outfit)||outfit=="local-initial"||Array.IndexOf(panel.appearance.entitlements,outfit)<0||panel.shop.collection_coin!=(receipt?.after??"40")||(receipt!=null&&receipt.outfit!=outfit)||(string)Field(host,"lobbyOutfit")!=outfit)throw new Exception("Purchased state not restored after restart");
   Destroy(panel.gameObject);yield return null;Debug.Log("ENTRY PURCHASE RESTORE PASS: purchased outfit, entitlement, receipt balance and lobby restored");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-room-smoke")>=0)yield return RoomFlow();
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-story-restore")>=0){
   var expected=JsonUtility.FromJson<LobbyView.DevelopmentSummary>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"../victory-receipt.json")));
   var restored=Field(FindObjectOfType<TutorialEntryPage>(),"snapshot");var actual=(LobbyView.DevelopmentSummary)restored.GetType().GetField("development_summary").GetValue(restored);
   if(!actual.Valid()||actual.balance!=expected.balance||string.Join(",",actual.codex_ids)!=string.Join(",",expected.codex_ids))throw new Exception("Story restart changed wallet/codex");
   foreach(var result in expected.results)if(!Array.Exists(actual.results,r=>r.match_id==result.match_id&&r.outcome==result.outcome&&r.collection_coin_delta==result.collection_coin_delta))throw new Exception("Story restart lost result");
   Debug.Log("ENTRY STORY RESTART PASS: wallet and earned codex preserved");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-codex-owned")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();((LobbyView)Field(host,"lobbyView")).Handle("CodexRequested");
   yield return Until("owned codex HTTP",()=>FindObjectOfType<CodexPanel>()&&!(bool)Field(FindObjectOfType<CodexPanel>(),"busy")&&Field(FindObjectOfType<CodexPanel>(),"detail")!=null);
   var panel=FindObjectOfType<CodexPanel>();var catalog=(LobbyView.CodexCatalog)Field(panel,"catalog");
   int selected=Array.FindIndex(catalog.items,e=>e.entry_id=="C001"&&e.unlocked);if(selected<0)throw new Exception("C001 not unlocked in actual catalog");
   typeof(CodexPanel).GetField("index",Flags).SetValue(panel,selected);
   yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Read",Flags).Invoke(panel,null));
   var detail=(CodexPanel.Detail)Field(panel,"detail");
   if(!detail.unlocked||detail.category!="MYTH"||!detail.story_available||detail.cards.Length!=4)throw new Exception("Unlocked C001 story incomplete");
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-story-restore")>=0&&!detail.read)throw new Exception("Reading acknowledgement lost after restart");
   for(int card=0;card<4;card++){typeof(CodexPanel).GetField("card",Flags).SetValue(panel,card);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../story-card-"+card+".png"));yield return null;}
   for(int i=0;i<2;i++)yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Confirm",Flags).Invoke(panel,null));
   if(!detail.read)throw new Exception("Reading acknowledgement not saved");
   yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Read",Flags).Invoke(panel,null));
   if(!((CodexPanel.Detail)Field(panel,"detail")).read)throw new Exception("Reading acknowledgement not restored");
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-codex-responsive")>=0){
    bool oldLarge=SettingsRuntime.LargeText;
    foreach(int width in new[]{1280,640})foreach(bool large in new[]{false,true}){
     SettingsRuntime.LargeText=large;Screen.SetResolution(width,width*9/16,false);yield return new WaitForSeconds(1);
     typeof(CodexPanel).GetField("showDetail",Flags).SetValue(panel,true);
     foreach(int offset in new[]{0,150,10000}){
      typeof(CodexPanel).GetField("scroll",Flags).SetValue(panel,new Vector2(0,offset));yield return null;yield return new WaitForEndOfFrame();
      ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../codex-real-"+width+"-"+large+"-"+offset+".png"));yield return new WaitForSeconds(.3f);
     }
    }
    SettingsRuntime.LargeText=oldLarge;
    var origin=typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic);var savedOrigin=origin.GetValue(null);
    try{
     origin.SetValue(null,"http://127.0.0.1:1");
     yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Load",Flags).Invoke(panel,null));
     if(Field(panel,"catalog")!=null||Field(panel,"detail")!=null||Field(panel,"spirits")!=null||(bool)Field(panel,"busy"))throw new Exception("Failed refresh retained stale data or busy state");
     yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../codex-real-failed.png"));yield return new WaitForSeconds(.3f);
    }finally{origin.SetValue(null,savedOrigin);}
    yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Load",Flags).Invoke(panel,null));
    yield return Until("codex retry recovered",()=>!(bool)Field(panel,"busy")&&Field(panel,"detail")!=null);
    if(!((CodexPanel.Detail)Field(panel,"detail")).read)throw new Exception("Retry lost persisted read acknowledgement");
    Debug.Log("ENTRY CODEX RESPONSIVE PASS: two sizes, standard/large text, scroll captures, unreachable local endpoint clears stale state, HTTP retry restores read");
   }
   Debug.Log("ENTRY STORY CODEX PASS: real C001 entitlement, four cards, repeated acknowledgement and reread");Destroy(panel.gameObject);yield return null;
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-codex-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("CodexRequested");
   yield return Until("codex HTTP",()=>FindObjectOfType<CodexPanel>()&&!(bool)Field(FindObjectOfType<CodexPanel>(),"busy")&&Field(FindObjectOfType<CodexPanel>(),"catalog")!=null);
   var panel=FindObjectOfType<CodexPanel>();var data=(LobbyView.CodexCatalog)Field(panel,"catalog");
   if(!data.Valid()||data.items.Length!=6)throw new Exception("Incomplete catalog");
   int selected=Array.FindIndex(data.items,e=>e.entry_id=="C006");if(selected<0)throw new Exception("C006 missing");
   typeof(CodexPanel).GetField("index",Flags).SetValue(panel,selected);
   yield return panel.StartCoroutine((IEnumerator)typeof(CodexPanel).GetMethod("Read",Flags).Invoke(panel,null));
   var detail=(CodexPanel.Detail)Field(panel,"detail");
   if(detail==null||detail.entry_id!="C006"||detail.category!="LITERATURE"||string.IsNullOrEmpty(detail.category_note))throw new Exception("Literature caption missing");
   Destroy(panel.gameObject);yield return null;
   Debug.Log("ENTRY CODEX PASS: real HTTP six entries and C006 literature detail via current panel");
  }

  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-shop-network-smoke")>=0){
   string modeFile=System.IO.Path.GetFullPath(Application.dataPath+"/../../shop-network-mode.txt");
   System.IO.File.WriteAllText(modeFile,"healthy");
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("OutfitRequested");
   yield return Until("network shop loaded",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().shop!=null);
   var panel=FindObjectOfType<WardrobePanel>();var offer=Array.Find(panel.shop.items,i=>!i.owned&&i.slot=="outfit");
   if(offer==null||!WardrobePanel.CanAfford(panel.shop.collection_coin,"20")||offer.price!="20")throw new Exception("Expected funded isolated fixture");
   string remaining=(decimal.Parse(panel.shop.collection_coin)-20).ToString(System.Globalization.CultureInfo.InvariantCulture);
   string body="{\"offer_id\":\""+offer.offer_id+"\",\"offer_version\":"+offer.offer_version+"}";
   System.IO.File.WriteAllText(modeFile,"drop_purchase");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST",body}));
   if((bool)Field(panel,"busy")||panel.shop!=null||!((string)Field(panel,"status")).Contains("未确认")||WardrobePanel.CanAfford(panel.shop?.collection_coin,"20"))throw new Exception("Lost response not safely shown as unknown");
   yield return Until("lost purchase response safe",()=>!(bool)Field(panel,"busy"));
   System.IO.File.WriteAllText(modeFile,"healthy");yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Refresh",Flags).Invoke(panel,null));
   if(panel.shop?.collection_coin!=remaining||Array.IndexOf(panel.appearance.entitlements,offer.item_id)<0)throw new Exception("Lost response purchase not recovered");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST",body}));
   if(panel.shop?.collection_coin!=remaining||(string)Field(panel,"status")!="已拥有该外观，未重复扣款。")throw new Exception("Lost response retry charged twice");
   string save=WardrobePanel.SaveRequest(panel.appearance,offer.item_id);System.IO.File.WriteAllText(modeFile,"fail_refresh");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/profile/appearance","PUT",save}));
   if(panel.shop!=null||(bool)Field(panel,"busy")||!((string)Field(panel,"status")).Contains("刷新失败"))throw new Exception("Successful write concealed failed refresh");
   yield return Until("save refresh failure visible",()=>!(bool)Field(panel,"busy"));
   System.IO.File.WriteAllText(modeFile,"healthy");yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Refresh",Flags).Invoke(panel,null));
   if(panel.appearance?.slots.outfit!=offer.item_id||panel.shop?.collection_coin!=remaining)throw new Exception("Save refresh recovery failed");
   Destroy(panel.gameObject);yield return null;Debug.Log("ENTRY SHOP NETWORK PASS: committed response lost, unknown balance, refresh recovery, duplicate no debit, save refresh failure/recovery");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-purchase-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("OutfitRequested");
   yield return Until("shop purchase balance loaded",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().shop!=null);
   var panel=FindObjectOfType<WardrobePanel>();var offer=Array.Find(panel.shop.items,i=>!i.owned&&i.slot=="outfit");
   string before=panel.shop.collection_coin;
   if(EarnedPurchase){var earned=JsonUtility.FromJson<LobbyView.DevelopmentSummary>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"../victory-receipt.json")));if(!earned.Valid()||earned.balance!=before)throw new Exception("Earned victory receipt and wallet differ");}
   if((!EarnedPurchase&&before!="60")||offer==null||offer.price!="20"||!WardrobePanel.CanAfford(before,offer.price))throw new Exception("Expected affordable 20-coin offer and valid test balance");
   string remaining=(decimal.Parse(before)-decimal.Parse(offer.price)).ToString(System.Globalization.CultureInfo.InvariantCulture);
   string body="{\"offer_id\":\""+offer.offer_id+"\",\"offer_version\":"+offer.offer_version+"}";
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST",body}));
   if(panel.shop?.collection_coin!=remaining||Array.IndexOf(panel.appearance.entitlements,offer.item_id)<0)throw new Exception("Purchase did not commit correct balance and entitlement");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST",body}));
   if(panel.shop?.collection_coin!=remaining||(string)Field(panel,"status")!="已拥有该外观，未重复扣款。")throw new Exception("Duplicate purchase not safely rejected");
   if(EarnedPurchase){
    var other=Array.Find(panel.shop.items,i=>!i.owned&&i.slot=="outfit");
    if(other==null||WardrobePanel.CanAfford(remaining,other.price))throw new Exception("Expected insufficient earned balance for second outfit");
    yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST","{\"offer_id\":\""+other.offer_id+"\",\"offer_version\":"+other.offer_version+"}"}));
    if(panel.shop?.collection_coin!=remaining||Array.IndexOf(panel.appearance.entitlements,other.item_id)>=0||(string)Field(panel,"status")!="收藏币不足。")throw new Exception("Insufficient purchase changed wallet or entitlement");
   }
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/profile/appearance","PUT",WardrobePanel.SaveRequest(panel.appearance,offer.item_id)}));
   if(panel.appearance?.slots.outfit!=offer.item_id||(string)Field(host,"lobbyOutfit")!=offer.item_id)throw new Exception("Purchased outfit not applied to lobby");
   yield return Until("purchased outfit saved",()=>!(bool)Field(panel,"busy"));
   Destroy(panel.gameObject);yield return null;view.Handle("OutfitRequested");
   yield return Until("purchased outfit reopened",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().appearance!=null);
   panel=FindObjectOfType<WardrobePanel>();if(panel.appearance.slots.outfit!=offer.item_id||panel.shop?.collection_coin!=remaining)throw new Exception("Purchased outfit/balance not restored");
   if(EarnedPurchase)System.IO.File.WriteAllText(PurchaseReceiptPath,JsonUtility.ToJson(new PurchaseReceipt{outfit=offer.item_id,before=before,after=remaining,price=offer.price}));
   Destroy(panel.gameObject);yield return null;Debug.Log("ENTRY PURCHASE PASS: real HTTP purchase, duplicate rejection, equip, lobby and reopen; earned="+EarnedPurchase+" before="+before+" after="+remaining);
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-appearance-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("OutfitRequested");
   yield return Until("appearance HTTP",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().appearance!=null&&FindObjectOfType<WardrobePanel>().shop!=null);
   var panel=FindObjectOfType<WardrobePanel>();var data=panel.appearance;var shop=panel.shop;
   string original=JsonUtility.ToJson(data.slots);int revision=data.revision;
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/profile/appearance","PUT",WardrobePanel.SaveRequest(data,data.slots.outfit)}));
   var saved=panel.appearance;
   if(saved==null||saved.revision!=revision||JsonUtility.ToJson(saved.slots)!=original||(string)Field(panel,"status")!="装扮已保存。")throw new Exception("Same outfit save changed revision or failed: "+(string)Field(panel,"status"));
   var offer=Array.Find(shop.items,i=>!i.owned&&i.slot=="outfit");if(offer==null)throw new Exception("No unowned demo outfit for rejection check");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/profile/appearance","PUT","{\"slots\":{\"head\":null,\"outfit\":\""+offer.item_id+"\",\"back\":null},\"expected_revision\":"+revision+"}"}));
   if((string)Field(panel,"status")!="未拥有或不兼容，不能装备。")throw new Exception("Unowned outfit not rejected");
   if(shop.collection_coin!="0")throw new Exception("This rejection scenario requires an isolated zero-balance account");
   yield return panel.StartCoroutine((IEnumerator)typeof(WardrobePanel).GetMethod("Mutate",Flags).Invoke(panel,new object[]{"/v1/shop/purchases","POST","{\"offer_id\":\""+offer.offer_id+"\",\"offer_version\":"+offer.offer_version+"}"}));
   saved=panel.appearance;shop=panel.shop;
   if((string)Field(panel,"status")!="收藏币不足。"||shop.collection_coin!="0"||saved.revision!=revision||JsonUtility.ToJson(saved.slots)!=original||Array.IndexOf(saved.entitlements,offer.item_id)>=0)throw new Exception("Rejected purchase changed account");
   yield return Until("appearance insufficient balance verified",()=>!(bool)Field(panel,"busy"));
   Destroy(panel.gameObject);yield return null;view.Handle("OutfitRequested");
   yield return Until("appearance reopened",()=>FindObjectOfType<WardrobePanel>()&&!(bool)Field(FindObjectOfType<WardrobePanel>(),"busy")&&FindObjectOfType<WardrobePanel>().appearance!=null);
   panel=FindObjectOfType<WardrobePanel>();saved=panel.appearance;
   if(saved.revision!=revision||JsonUtility.ToJson(saved.slots)!=original)throw new Exception("Appearance changed after reopen");
   Destroy(panel.gameObject);yield return null;
   Debug.Log("ENTRY APPEARANCE PASS: current panel real HTTP same-save, unowned rejection, insufficient balance and reopen");
  }

  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-lobby-map-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");var aggregate=Field(host,"snapshot");var map=(LobbyView.DevelopmentMap)aggregate.GetType().GetField("development_map").GetValue(aggregate);
   if(map==null||!map.Compatible())throw new Exception("Real map summary unavailable or mismatched");view.Handle("MapInfoRequested");yield return new WaitForSeconds(.5f);
   bool title=false;foreach(var t in host.GetComponentsInChildren<Text>())if(t.text=="开发地图 · M001")title=true;if(!title)throw new Exception("Map details not shown");view.Handle("ModalClosed");
   var version=map.map_version;map.map_version="qa-mismatch";
   yield return (IEnumerator)typeof(TutorialEntryPage).GetMethod("CheckMatch",Flags).Invoke(host,null);
   bool blocked=false;foreach(var t in host.GetComponentsInChildren<Text>())if(t.text.Contains("地图资源与服务器版本不一致"))blocked=true;
   if(!blocked||FindObjectOfType<RoomPreviewPage>()||(bool)Field(host,"admissionBusy"))throw new Exception("Map mismatch not blocked before matching");map.map_version=version;view.Handle("ModalClosed");
   Debug.Log("ENTRY LOBBY MAP PASS: real HTTP summary, details route, version mismatch blocks matching");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-announcement-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");view.Handle("NoticeRequested");
   var menu=host.GetComponentsInChildren<Button>();bool opened=false;foreach(var b in menu)if(b.name=="ModalPrimary touch"){b.onClick.Invoke();opened=true;break;}if(!opened)throw new Exception("Announcement menu missing");
   yield return Until("announcement HTTP",()=>!(bool)Field(host,"announcementBusy")&&Field(view,"announcements")!=null);
   var data=(LobbyView.Announcements)Field(view,"announcements");if(!data.Valid()||data.items.Length!=1||data.items[0].read)throw new Exception("Expected unread test announcement");
   foreach(var b in host.GetComponentsInChildren<Button>())if(b.name=="ModalPrimary touch"){b.onClick.Invoke();break;}
   yield return Until("announcement read persisted",()=>!(bool)Field(host,"announcementBusy")&&((LobbyView.Announcements)Field(view,"announcements")).items[0].read);
   view.Handle("ModalClosed");view.Handle("AnnouncementsRequested");yield return Until("announcement reopened",()=>!(bool)Field(host,"announcementBusy"));
   if(!((LobbyView.Announcements)Field(view,"announcements")).items[0].read||Field(view,"announcementError")!=null)throw new Exception("Announcement read lost");view.Handle("ModalClosed");
   Debug.Log("ENTRY ANNOUNCEMENT PASS: menu, real HTTP unread, mark read, close and reopen persisted");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-notification-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");
   view.Handle("NotificationsRequested");yield return Until("notifications HTTP",()=>!(bool)Field(host,"notificationBusy")&&Field(view,"notifications")!=null);
   var notices=(LobbyView.Notifications)Field(view,"notifications");if(!notices.Valid())throw new Exception("Invalid notification response");
   view.Handle("ModalClosed");view.Handle("NotificationsRequested");yield return Until("notifications reopen HTTP",()=>!(bool)Field(host,"notificationBusy"));
   if(Field(view,"notificationError")!=null)throw new Exception("Notification reload failed");view.Handle("ModalClosed");
   Debug.Log("ENTRY NOTIFICATIONS PASS: real HTTP list, close and reopen; items="+notices.items.Length);
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-ledger-smoke")>=0){
   var aggregate=Field(FindObjectOfType<TutorialEntryPage>(),"snapshot");var summary=(LobbyView.DevelopmentSummary)aggregate.GetType().GetField("development_summary").GetValue(aggregate);
   if(summary==null||!summary.Valid())throw new Exception("Development ledger not received");
   var view=(LobbyView)Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView");view.Handle("RoleSwitchRequested");yield return new WaitForSeconds(.5f);view.Handle("DevelopmentResultsRequested");yield return new WaitForSeconds(.5f);view.Handle("CodexRequested");yield return new WaitForSeconds(.5f);view.Handle("ModalClosed");
   Debug.Log("ENTRY LEDGER PASS: real aggregate and profile/result/codex views");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-checkpoint-smoke")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-checkpoint-restore")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-network-smoke")>=0)throw new Exception("Incomplete tutorial incorrectly routed to lobby");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-full-training")>=0&&!fullTrainingCompleted)throw new Exception("Full training was not exercised; use a fresh isolated store");
  if(fullTrainingCompleted||restoreCheck){
   CheckLobbyKind("completed");
   Debug.Log("ENTRY STEP PASS persisted completed tutorial in lobby");
   if(fullTrainingCompleted){var lobby=FindObjectOfType<TutorialEntryPage>();var original=Field(lobby,"snapshot");lobby.TrainingReturn(true);lobby.TrainingReturn(true);if(!ReferenceEquals(original,Field(lobby,"snapshot"))||!(bool)Field(lobby,"connected")||(bool)Field(lobby,"busy"))throw new Exception("Duplicate training return restarted navigation");Debug.Log("ENTRY STEP PASS duplicate training return consumed once");}

  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-logout-smoke")>=0){
   var host=FindObjectOfType<TutorialEntryPage>();var view=(LobbyView)Field(host,"lobbyView");string oldToken=(string)Field(host,"token");
   view.Handle("AccountSettingsRequested");
   foreach(var b in host.GetComponentsInChildren<UnityEngine.UI.Button>())if(b.name=="ModalPrimary touch")b.onClick.Invoke();
   yield return null;
   foreach(var b in host.GetComponentsInChildren<UnityEngine.UI.Button>())if(b.name=="ModalPrimary touch")b.onClick.Invoke();
   yield return Until("logout returned login",()=>FindObjectOfType<LoginPage>()&&!FindObjectOfType<TutorialEntryPage>());
   if(DevelopmentIdentity.AccountId!=null)throw new Exception("Logout retained identity");
   string url;if(!ServiceEndpoint.TryUrl("/servers",out url))throw new Exception("Missing endpoint");
   using(var request=UnityEngine.Networking.UnityWebRequest.Get(url)){request.SetRequestHeader("Authorization","Bearer "+oldToken);yield return request.SendWebRequest();if(request.responseCode!=401)throw new Exception("Logged out token accepted");}
   Debug.Log("ENTRY LOGOUT PASS: Windows confirmation, session revoked, identity cleared, login restored");finished=true;Application.Quit(0);yield break;
  }
  ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../entry-lobby.png"));yield return new WaitForSeconds(2);Debug.Log("ENTRY SMOKE PASS: actual Windows player, real HTTP, UI intents, authoritative lobby");finished=true;Application.Quit(0);
 }
 IEnumerator NetworkTraining(TrainingPage page){
  Action(page,"ModalAction","BeginRequested");yield return Until("network training resumed",()=>!Snapshot(page).paused);
  Steer(page,Vector2.right);yield return Until("network offline detected",()=>(bool)Field(page,"offline")&&!(bool)Field(page,"busy"));
  yield return null;
  var stick=(PrototypeJoystick)Field(page,"joystick");
  if(stick.InputEnabled||((Button)Field(page,"action")).interactable)throw new Exception("Offline input not disabled");
  var position=(Vector2)Field(page,"displayedPlayer");var state=Snapshot(page);int seq=state.seq;
  yield return new WaitForSeconds(1);
  if(Vector2.Distance(position,(Vector2)Field(page,"displayedPlayer"))>.01f||Snapshot(page).seq!=seq||Snapshot(page).complete)throw new Exception("Offline training continued");
  Debug.Log("ENTRY STEP PASS offline input and movement frozen");
  Button recover=null;foreach(var button in page.GetComponentsInChildren<Button>())foreach(var label in button.GetComponentsInChildren<Text>())if(label.text=="恢复检查点")recover=button;
  if(!recover||!recover.interactable)throw new Exception("Recovery button missing");recover.onClick.Invoke();
  yield return Until("network checkpoint restored",()=>!(bool)Field(page,"offline")&&!(bool)Field(page,"busy")&&Field(page,"state")!=null);
  if(Snapshot(page).step!=1||!Snapshot(page).paused||Snapshot(page).complete)throw new Exception("Wrong network checkpoint");
  Action(page,"ModalAction","LeaveRequested");
  yield return Until("lost response pending journal",()=>Field(page,"journal")!=null&&!(bool)Field(page,"busy"));
  string journalPath=(string)Field(page,"journalPath");
  if(!System.IO.File.Exists(journalPath))throw new Exception("Pending save journal missing");
  yield return new WaitForSeconds(1);
  if(stick.InputEnabled||Field(page,"journal")==null)throw new Exception("Unconfirmed save resumed or discarded journal");
  Debug.Log("ENTRY STEP PASS lost save response retained journal and input lock");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-pending-save")>=0){
   System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"../pending-journal-path.txt"),journalPath);yield break;
  }
  yield return Until("lost response reconciled lobby",()=>FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView")!=null&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
  CheckLobbyKind("in_progress");if(System.IO.File.Exists(journalPath))throw new Exception("Confirmed journal not cleared");
 }
 IEnumerator RoomFlow(){
  var lobby=FindObjectOfType<TutorialEntryPage>();
  var prior=(LobbyView.DevelopmentSummary)Field(lobby,"snapshot").GetType().GetField("development_summary").GetValue(Field(lobby,"snapshot"));
  long previousBalance=long.Parse(prior.balance);string victoryMatch=null;long victoryCoins=0;
  Action(lobby,"LobbyEvent","MatchPrepareRequested");
  yield return Until("Windows UI07 waiting",()=>FindObjectOfType<RoomPreviewPage>()&&Field(FindObjectOfType<RoomPreviewPage>(),"ticket")!=null);
  var page=FindObjectOfType<RoomPreviewPage>();var ticket=Field(page,"ticket");
  if((string)ticket.GetType().GetField("status").GetValue(ticket)!="waiting"||Field(page,"matchingView")==null)throw new Exception("UI07 waiting view missing");
  Action(page,"MatchingEvent","CancelConfirmed");
  yield return Until("Windows matching cancelled",()=>!FindObjectOfType<RoomPreviewPage>()&&FindObjectOfType<TutorialEntryPage>()&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-story-companions")>=0){
   var folder=System.IO.Path.Combine(Application.dataPath,"../../story-companions");
   System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"join"),"join");
   yield return Until("story companions queued",()=>System.IO.File.Exists(System.IO.Path.Combine(folder,"queued")));
  }
  Action(FindObjectOfType<TutorialEntryPage>(),"LobbyEvent","MatchPrepareRequested");
  yield return Until("Windows room started",()=>FindObjectOfType<RoomPreviewPage>()&&(bool)Field(FindObjectOfType<RoomPreviewPage>(),"enteredWorld"));
  page=FindObjectOfType<RoomPreviewPage>();var map=(RoomMapView)Field(page,"mapView");
  if(map.State==null||map.Gameplay==null||!map.Gameplay.self.alive||Field(page,"matchingView")!=null)throw new Exception("Invalid room handoff");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-purchase-restore")>=0){
   var snapshot=Field(page,"snapshot");var room=snapshot.GetType().GetField("room").GetValue(snapshot);
   var seats=(Array)room.GetType().GetField("seats").GetValue(room);bool found=false;
   foreach(var seat in seats)if((string)seat.GetType().GetField("actorId").GetValue(seat)==map.State.self.actor_id){
    var appearance=seat.GetType().GetField("appearance").GetValue(seat);
    if((string)appearance.GetType().GetField("outfit_id").GetValue(appearance)!=(string)Field(lobby,"lobbyOutfit"))throw new Exception("Room outfit snapshot differs from saved outfit");found=true;
   }
   if(!found)throw new Exception("Own appearance seat missing");Debug.Log("ENTRY OUTFIT ROOM PASS: saved outfit present in actual room appearance snapshot");
  }
  yield return new WaitForSeconds(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-reconnect-expired-smoke")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-story-smoke")>=0?.5f:7);
  if(!(bool)Field(page,"connected")||Time.realtimeSinceStartup-(float)Field(page,"received")>1)throw new Exception("Room heartbeat or snapshots stopped");
  Debug.Log("ENTRY STEP PASS Windows WebSocket heartbeat and authoritative snapshots");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-reconnect-smoke")>=0){
   string actor=map.State.self.actor_id;
   object originalTicket=Field(page,"ticket");
   string match=(string)originalTicket.GetType().GetField("match_id").GetValue(originalTicket);
   ((System.Net.WebSockets.ClientWebSocket)Field(page,"socket")).Abort();
   yield return Until("Windows disconnected stops input",()=>!(bool)Field(page,"connected"));
   bool expired=Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-reconnect-expired-smoke")>=0;
   yield return new WaitForSecondsRealtime(expired?17:1);
   yield return page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Enter",Flags).Invoke(page,null));
   yield return Until("Windows reconnect fresh snapshot",()=>(bool)Field(page,"connected")&&map.State!=null&&map.Gameplay!=null&&Time.realtimeSinceStartup-(float)Field(page,"received")<1);
   object restoredTicket=Field(page,"ticket");
   if(map.State.self.actor_id!=actor||(string)restoredTicket.GetType().GetField("match_id").GetValue(restoredTicket)!=match)throw new Exception("Reconnect changed actor/match");
   if(expired){if(map.Gameplay.self.alive||map.Gameplay.self.elimination_reason!="disconnect_timeout")throw new Exception("Expired reconnect revived actor or missing timeout reason");}
   else if(!map.Gameplay.self.alive)throw new Exception("Grace reconnect lost alive state");
   Debug.Log("ENTRY RECONNECT PASS: actual socket abort, same match and actor, expired="+expired+", alive="+map.Gameplay.self.alive);
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-victory-smoke")>=0){
   stage="Windows real-time victory";deadline=Time.realtimeSinceStartup+360;
   yield return DesktopVictoryPilot.Run(page,map);
   yield return Until("Windows victory committed",()=>(bool)Field(page,"developmentCommitted")||(bool)Field(page,"formalCommitted"));
   var result=(RoomGameplay.ResultPreview)Field(page,"resultPreview");
   if(result.outcome!="victory"||!result.objective_completed)throw new Exception("Committed result not victory");
   victoryMatch=result.match_id;victoryCoins=long.Parse((string)Field(page,"settledCoins"));
   if(victoryCoins<=0)throw new Exception("Victory has no positive reward; reward acceptance incomplete");
   for(int i=0;i<10;i++)yield return page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("QueryResult",Flags).Invoke(page,null));
   Debug.Log("ENTRY VICTORY RESULT PASS: accepted objective, committed victory and ten result reads");
  }
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-full-room-smoke")>=0){
   stage="Windows 300 second room";deadline=Time.realtimeSinceStartup+315;bool entry=false,scan=false,warning=false;var phases=new System.Collections.Generic.HashSet<string>();
   while(!map.Gameplay.frozen){
    if(!(bool)Field(page,"connected")||Time.realtimeSinceStartup-(float)Field(page,"received")>5)throw new Exception("Full room disconnected");
    var phase=map.Gameplay.boss_phase;if(phase!=null){entry|=phase.state=="enter";scan|=phase.scan_warning_ms>0;warning|=phase.state=="waiting"&&!string.IsNullOrEmpty(phase.candidate_id);if(phases.Add(phase.state))Debug.Log("ENTRY BOSS PHASE "+phase.state);}
    yield return null;
   }
   if(!entry||!scan||!warning||map.Gameplay.result_preview==null||map.Bots.Count!=49)throw new Exception("Missing final boss phase or frozen result");
   ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../boss-frozen.png"));
   Debug.Log("ENTRY FULL ROOM PASS: actual Windows 300s, 49 bots, warning/entry/scan/freeze and authoritative result; outcome="+map.Gameplay.result_preview.outcome);
   yield return Until("Windows result committed",()=>(bool)Field(page,"developmentCommitted")||(bool)Field(page,"formalCommitted"));
  }

  typeof(RoomPreviewPage).GetField("confirmLeave",Flags).SetValue(page,true);
  yield return page.StartCoroutine((IEnumerator)typeof(RoomPreviewPage).GetMethod("Leave",Flags).Invoke(page,null));
  yield return Until("Windows confirmed abandon returned lobby",()=>!FindObjectOfType<RoomPreviewPage>()&&FindObjectOfType<TutorialEntryPage>()&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
  if(victoryMatch!=null){
   var restored=Field(FindObjectOfType<TutorialEntryPage>(),"snapshot");
   var summary=(LobbyView.DevelopmentSummary)restored.GetType().GetField("development_summary").GetValue(restored);
   if(long.Parse(summary.balance)!=previousBalance+victoryCoins||!Array.Exists(summary.results,r=>r.match_id==victoryMatch&&r.state=="committed"&&r.outcome=="victory"))throw new Exception("Lobby reward reconciliation failed");
   Debug.Log("ENTRY VICTORY WALLET PASS: before="+previousBalance+" delta="+victoryCoins+" after="+summary.balance);
   System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"../victory-receipt.json"),JsonUtility.ToJson(summary));
  }
  Debug.Log("ENTRY ROOM PASS: Windows matching cancellation, start, heartbeat, confirmed leave");
 }
}
#endif
