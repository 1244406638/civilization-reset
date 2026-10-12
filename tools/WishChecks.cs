using System;using System.Collections;using System.Reflection;using CivilizationReset;using UnityEditor;using UnityEngine;
[InitializeOnLoad] public static class WishChecks {
 static WishChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WishChecks",false)){SessionState.SetBool("WishChecks",false);new GameObject("Wish QA").AddComponent<WishRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");if(WishPanel.Length("😀愿望")!=3||WishPanel.Length("")!=0)throw new Exception("Unicode count");if(!WishPanel.ValidDraft("😀愿望",0)||!WishPanel.ValidDraft(new string('字',100),4)||WishPanel.ValidDraft(new string('字',101),0)||WishPanel.ValidDraft("   ",0)||WishPanel.ValidDraft("换\n行",0)||WishPanel.ValidDraft("\ud800",0)||WishPanel.ValidDraft("\udc00",0)||WishPanel.ValidDraft("愿望",5)||WishPanel.ValidDraft("愿望",-1)||WishPanel.ValidDraft(null,0))throw new Exception("Draft validation boundary");Debug.Log("FD23 UNICODE/VALIDATION PASS 12");WishDraftChecks.Run();SessionState.SetBool("WishChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class WishRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 IEnumerator Start(){
  foreach(int width in new[]{1280,640})foreach(bool large in new[]{false,true}){
   SettingsRuntime.LargeText=large;var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{width,width*9/16});Destroy(helper);yield return new WaitForSecondsRealtime(.5f);
   foreach(string state in new[]{"draft","long","failed","limit"}){
    var p=new GameObject("Wishes fixture").AddComponent<WishPanel>();typeof(WishPanel).GetField("owner",F).SetValue(p,this);typeof(WishPanel).GetField("draft",F).SetValue(p,state=="long"?new string('愿',101):"希望下次可以听小满讲更多展品背后的故事。");
    if(state=="failed")typeof(WishPanel).GetField("status",F).SetValue(p,"提交未确认，草稿已保留；重试不会重复计数。");
    if(state=="limit")typeof(WishPanel).GetField("status",F).SetValue(p,"今日已提交3条，明天再来。");
    foreach(int offset in new[]{0,10000}){typeof(WishPanel).GetField("scroll",F).SetValue(p,new Vector2(0,offset));yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../wish-responsive-"+width+"-"+large+"-"+state+"-"+offset+".png");yield return new WaitForSecondsRealtime(.2f);}
    Destroy(p.gameObject);yield return null;
   }
  }
  Debug.Log("FD23 WISH CAPTURE PASS 32");EditorApplication.Exit(0);
 }
}
