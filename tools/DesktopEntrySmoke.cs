#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using CivilizationReset;
public sealed class DesktopEntrySmoke : MonoBehaviour {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 float deadline;string stage;bool finished;
 static object Field(object o,string key)=>o.GetType().GetField(key,Flags).GetValue(o);
 static void Action(object o,string key,params object[] args)=>o.GetType().GetMethod(key,Flags).Invoke(o,args);
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--cr-entry-smoke")>=0)new GameObject("Development entry smoke").AddComponent<DesktopEntrySmoke>();}
 void Update(){if(!finished&&Time.realtimeSinceStartup>deadline){var role=FindObjectOfType<CharacterPage>();var server=FindObjectOfType<ServerSelectPage>();Debug.LogError("ENTRY SMOKE FAIL timeout: "+stage+" role="+(role!=null)+" server="+(server!=null)+" message="+(role?Field(role,"message"):server?Field(server,"message"):"none"));finished=true;Application.Quit(1);}}
 IEnumerator Until(string name,Func<bool> ready){stage=name;deadline=Time.realtimeSinceStartup+30;while(!ready())yield return null;Debug.Log("ENTRY STEP PASS "+name);}
 static void Click(Component page,string id){var button=page.transform.Find(id).GetComponentInChildren<Button>(true);if(!button.interactable)throw new Exception("Disabled "+id);button.onClick.Invoke();}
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
  Click(FindObjectOfType<BootPage>(),"EnterButton");
  yield return Until("test policy",()=>FindObjectOfType<LocalApiTest>()&&!FindObjectOfType<LocalApiTest>().IsBusy&&Field(FindObjectOfType<LocalApiTest>(),"policy")!=null);
  var login=FindObjectOfType<LoginPage>();Click(login,"ConsentCheckbox");Click(login,"LoginButton");
  yield return Until("server directory",()=>FindObjectOfType<ServerSelectPage>()&&(bool)Field(FindObjectOfType<ServerSelectPage>(),"listReady"));Click(FindObjectOfType<ServerSelectPage>(),"EnterServer");
  yield return Until("role context",()=>FindObjectOfType<CharacterPage>()&&Field(FindObjectOfType<CharacterPage>(),"context")!=null&&!(bool)Field(FindObjectOfType<CharacterPage>(),"busy"));
  var role=FindObjectOfType<CharacterPage>();
  if(Field(role,"selected")==null){role.GetComponentInChildren<InputField>(true).text="构建验证";Click(role,"PrimaryAction");yield return Until("role created",()=>Field(role,"selected")!=null&&!(bool)Field(role,"busy"));}
  Click(role,"PrimaryAction");yield return Until("entry restored",()=>FindObjectOfType<TrainingPage>()||(FindObjectOfType<TutorialEntryPage>()&&Field(FindObjectOfType<TutorialEntryPage>(),"snapshot")!=null&&!(bool)Field(FindObjectOfType<TutorialEntryPage>(),"busy")));
  var entry=FindObjectOfType<TutorialEntryPage>();
  if(FindObjectOfType<TrainingPage>()||(entry&&(string)Field(entry,"destination")=="tutorial")){
   if(!FindObjectOfType<TrainingPage>())Action(entry,"StartTraining",false);yield return Until("tutorial loaded",()=>FindObjectOfType<TrainingPage>()&&Field(FindObjectOfType<TrainingPage>(),"state")!=null&&!(bool)Field(FindObjectOfType<TrainingPage>(),"busy"));
   var training=FindObjectOfType<TrainingPage>();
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
   Action(training,"ModalAction","SkipRequested");Action(training,"ModalAction","SkipConfirmed");
  }
  yield return Until("lobby",()=>FindObjectOfType<TutorialEntryPage>()&&(string)Field(FindObjectOfType<TutorialEntryPage>(),"destination")=="lobby"&&Field(FindObjectOfType<TutorialEntryPage>(),"lobbyView")!=null&&(bool)Field(FindObjectOfType<TutorialEntryPage>(),"connected"));
  ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath,"../entry-lobby.png"));yield return new WaitForSeconds(2);Debug.Log("ENTRY SMOKE PASS: actual Windows player, real HTTP, UI intents, authoritative lobby");finished=true;Application.Quit(0);
 }
}
#endif
