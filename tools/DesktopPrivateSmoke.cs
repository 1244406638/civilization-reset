#if UNITY_STANDALONE_WIN && CR_DESKTOP_INVITE_QA
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using CivilizationReset;
public sealed class DesktopPrivateSmoke : MonoBehaviour {
 [Serializable] class Credentials {public string username,password,invite_code;public bool register;}
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Field(object o,string key)=>o.GetType().GetField(key,Flags).GetValue(o);
 static void Call(object o,string key,params object[] args)=>o.GetType().GetMethod(key,Flags).Invoke(o,args);
 float deadline;string stage;bool done;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch(){if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CR_DESKTOP_QA_CREDENTIALS")))new GameObject("Desktop private QA").AddComponent<DesktopPrivateSmoke>();}
 void Update(){if(!done&&Time.realtimeSinceStartup>deadline){Debug.LogError("DESKTOP PRIVATE FAIL "+stage+" room="+(FindObjectOfType<RoomPreviewPage>()?Field(FindObjectOfType<RoomPreviewPage>(),"message"):"absent")+" foreground="+(FindObjectOfType<TutorialEntryPage>()?Field(FindObjectOfType<TutorialEntryPage>(),"foreground"):null)+" content="+CivilizationReset.Content.ContentRuntime.Instance.Error);done=true;Application.Quit(1);}}
 IEnumerator Until(string name,Func<bool> ready){stage=name;deadline=Time.realtimeSinceStartup+45;while(!ready())yield return null;Debug.Log("DESKTOP PRIVATE STEP "+name);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../private-"+name+".png"));}
 static void Click(Component page,string name){page.transform.Find(name).GetComponentInChildren<Button>(true).onClick.Invoke();}
 IEnumerator Start(){
  deadline=Time.realtimeSinceStartup+45;
  var credential=JsonUtility.FromJson<Credentials>(System.IO.File.ReadAllText(Environment.GetEnvironmentVariable("CR_DESKTOP_QA_CREDENTIALS")));
  yield return Until("bootstrap",()=>FindObjectOfType<BootStatusPage>()&&FindObjectOfType<BootStatusPage>().Current==BootStatusPage.Stage.Ready);
  Click(FindObjectOfType<BootPage>(),"EnterButton");
  yield return Until("login",()=>FindObjectOfType<DesktopLoginPage>());yield return null;
  var login=FindObjectOfType<DesktopLoginPage>();login.Handle("ConsentCheckbox");login.Handle("LoginButton");
  ((InputField)Field(login,"username")).text=credential.username;((InputField)Field(login,"password")).text=credential.password;((InputField)Field(login,"invite")).text=credential.invite_code;
  typeof(DesktopLoginPage).GetField("registering",Flags).SetValue(login,credential.register);
  login.StartCoroutine((IEnumerator)typeof(DesktopLoginPage).GetMethod("Submit",Flags).Invoke(login,null));
  yield return Until("servers",()=>FindObjectOfType<ServerSelectPage>()&&(bool)Field(FindObjectOfType<ServerSelectPage>(),"listReady"));
  Click(FindObjectOfType<ServerSelectPage>(),"EnterServer");
  yield return Until("role",()=>FindObjectOfType<CharacterPage>()&&Field(FindObjectOfType<CharacterPage>(),"context")!=null&&!(bool)Field(FindObjectOfType<CharacterPage>(),"busy"));
  var role=FindObjectOfType<CharacterPage>();if(Field(role,"selected")==null){role.GetComponentInChildren<InputField>(true).text="桌面验收";Click(role,"PrimaryAction");yield return Until("created",()=>Field(role,"selected")!=null&&!(bool)Field(role,"busy"));}
  Click(role,"PrimaryAction");
  yield return Until("entry",()=>FindObjectOfType<TrainingPage>()||(FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"snapshot")!=null&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")));
  var entry=FindObjectOfType<TutorialEntryPage>();if(entry&&(string)Field(entry,"destination")=="tutorial"){Call(entry,"StartTraining",false);yield return Until("training-open",()=>FindObjectOfType<TrainingPage>()!=null);}var training=FindObjectOfType<TrainingPage>();
  if(training){yield return Until("training",()=>Field(training,"state")!=null&&!(bool)Field(training,"busy"));Call(training,"ModalAction","SkipRequested");yield return null;Call(training,"ModalAction","SkipConfirmed");}
  yield return Until("lobby",()=>FindObjectOfType<TutorialEntryPage>()&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected")&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy"));
  var lobby=FindObjectOfType<TutorialEntryPage>();Call(lobby,"LobbyEvent","MatchPrepareRequested");
  yield return Until("room-created",()=>FindObjectOfType<RoomPreviewPage>()!=null);
  yield return new WaitForSecondsRealtime(3);var previous=FindObjectOfType<RoomPreviewPage>();var previousTicket=Field(previous,"ticket");if(previousTicket!=null&&(string)previousTicket.GetType().GetField("status").GetValue(previousTicket)=="expired"){Call(previous,"MatchingEvent","LobbyRequested");yield return Until("recovered-lobby",()=>FindObjectOfType<TutorialEntryPage>()&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected")&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy"));Call(FindObjectOfType<TutorialEntryPage>(),"LobbyEvent","MatchPrepareRequested");}
  yield return Until("room",()=>FindObjectOfType<RoomPreviewPage>()&&(bool)Field(FindObjectOfType<RoomPreviewPage>(),"connected")&&(bool)Field(FindObjectOfType<RoomPreviewPage>(),"readySent"));
  yield return Until("started",()=>{var snapshot=Field(FindObjectOfType<RoomPreviewPage>(),"snapshot");if(snapshot==null)return false;var room=snapshot.GetType().GetField("room").GetValue(snapshot);return (string)room.GetType().GetField("status").GetValue(room)=="started";});
  yield return new WaitForSecondsRealtime(3);if(!(bool)Field(FindObjectOfType<RoomPreviewPage>(),"connected"))throw new Exception("Room lost after start");
  yield return (IEnumerator)typeof(RoomPreviewPage).GetMethod("Leave",Flags).Invoke(FindObjectOfType<RoomPreviewPage>(),null);
  Debug.Log("DESKTOP PRIVATE PASS IP TLS login role lobby WSS started leave");done=true;Application.Quit(0);
 }
}
#endif
