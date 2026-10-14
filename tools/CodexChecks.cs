using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class CodexChecks {
 static CodexChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("CodexChecks",false)){SessionState.SetBool("CodexChecks",false);new GameObject("Codex QA").AddComponent<CodexRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");SessionState.SetBool("CodexChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class CodexRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 IEnumerator Start(){
  CheckStoryReceipts();
  foreach(int width in new[]{1280,640,390})foreach(bool large in new[]{false,true}){
   SettingsRuntime.LargeText=large;
   var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{width,width==390?844:width*9/16});Destroy(helper);yield return new WaitForSecondsRealtime(.5f);
   var p=new GameObject("Codex fixture").AddComponent<CodexPanel>();var t=typeof(CodexPanel);t.GetField("owner",F).SetValue(p,this);t.GetField("status",F).SetValue(p,"故事卡可随时回看；未配置视频，不影响阅读和奖励。");
   var d=JsonUtility.FromJson<CodexPanel.Detail>(Resources.Load<TextAsset>("CodexFixture").text);d.unlocked=true;d.story_available=true;d.trigger_id="codex-"+d.entry_id;d.trigger_version="fd22-draft-1";d.trigger_read=large;t.GetField("detail",F).SetValue(p,d);t.GetField("showDetail",F).SetValue(p,true);
   t.GetField("catalog",F).SetValue(p,new LobbyView.CodexCatalog{scope="development",catalog_version="fixture",items=new[]{new LobbyView.CodexEntry{entry_id="C006",title=d.title,category="LITERATURE",era_id="E005",unlocked=true}}});
   for(int i=0;i<4;i++){t.GetField("card",F).SetValue(p,i);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd22-responsive-"+width+"-"+large+"-"+i+".png");yield return new WaitForSecondsRealtime(.25f);}
   var resize=new GameObject("Resize").AddComponent<RoomVisualRunner>();resize.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(resize,new object[]{width==1280?640:1280,width==1280?360:720});yield return new WaitForSecondsRealtime(.3f);if((int)t.GetField("card",F).GetValue(p)!=3||t.GetField("detail",F).GetValue(p)!=d)throw new Exception("Resize lost story state");typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(resize,new object[]{width,width==390?844:width*9/16});Destroy(resize.gameObject);yield return new WaitForSecondsRealtime(.3f);t.GetField("scroll",F).SetValue(p,new Vector2(0,10000));yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd22-responsive-"+width+"-"+large+"-bottom.png");yield return new WaitForSecondsRealtime(.25f);
   t.GetField("showDetail",F).SetValue(p,false);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd22-responsive-"+width+"-"+large+"-catalog.png");yield return new WaitForSecondsRealtime(.25f);
   t.GetField("catalog",F).SetValue(p,null);t.GetField("detail",F).SetValue(p,null);t.GetField("status",F).SetValue(p,"读取失败，请重试。");yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd22-responsive-"+width+"-"+large+"-failed.png");yield return new WaitForSecondsRealtime(.25f);
   Destroy(p.gameObject);yield return null;
  }
  Debug.Log("FD22 CODEX CAPTURE PASS 42 plus 6 same-instance resize checks");EditorApplication.Exit(0);
 }
 static void CheckStoryReceipts(){
  var t=typeof(CodexPanel);var valid=t.GetMethod("ValidStoryReceipt",BindingFlags.NonPublic|BindingFlags.Static);var can=t.GetMethod("CanRecordStory",BindingFlags.NonPublic|BindingFlags.Static);
  var d=new CodexPanel.Detail{entry_id="C006",trigger_id="codex-C006",trigger_version="v1",unlocked=true,story_available=true};
  string ok="{\"data\":{\"trigger_id\":\"codex-C006\",\"trigger_version\":\"v1\",\"acknowledged\":true}}";
  if(!(bool)valid.Invoke(null,new object[]{200L,ok,d}))throw new Exception("Valid story receipt rejected");
  foreach(var body in new[]{"{}","invalid",ok.Replace("C006","C001"),ok.Replace("v1","v2"),ok.Replace("true","false")})if((bool)valid.Invoke(null,new object[]{200L,body,d}))throw new Exception("Invalid story receipt accepted");
  if((bool)valid.Invoke(null,new object[]{0L,ok,d}))throw new Exception("Network failure accepted");
  if(!(bool)can.Invoke(null,new object[]{d}))throw new Exception("Owned story disabled");
  d.trigger_read=true;if((bool)can.Invoke(null,new object[]{d}))throw new Exception("Read story repeated");
  d.trigger_read=false;d.unlocked=false;if((bool)can.Invoke(null,new object[]{d}))throw new Exception("Unowned story enabled");
  d.unlocked=true;d.story_available=false;if((bool)can.Invoke(null,new object[]{d}))throw new Exception("Unpublished story enabled");
  Debug.Log("FD22 STORY RECEIPTS PASS 11 checks");
 }
}
