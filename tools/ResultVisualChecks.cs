using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class ResultVisualChecks {
 static ResultVisualChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ResultVisualChecks",false)){SessionState.SetBool("ResultVisualChecks",false);new GameObject("Result QA").AddComponent<ResultVisualRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");ResultContractChecks.Run();SessionState.SetBool("ResultVisualChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class ResultVisualRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 RoomPreviewPage page;
 IEnumerator Start(){
  foreach(int width in new[]{1280,640}){
   var sizeHelper=new GameObject("Size helper").AddComponent<RoomVisualRunner>();sizeHelper.enabled=false;
   typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(sizeHelper,new object[]{width,width*9/16});Destroy(sizeHelper.gameObject);yield return new WaitForSecondsRealtime(.5f);
   foreach(string outcome in new[]{"victory","aborted"}){
    page=new GameObject("Result fixture").AddComponent<RoomPreviewPage>();page.enabled=false;var type=typeof(RoomPreviewPage);
    type.GetField("font",F).SetValue(page,Resources.Load<Font>("GameUI/PrototypeChinese"));
    type.GetField("mapView",F).SetValue(page,new RoomMapView());
    type.GetField("ticket",F).SetValue(page,JsonUtility.FromJson("{\"match_id\":\"m\",\"status\":\"started\"}",type.GetNestedType("Ticket",BindingFlags.NonPublic)));
    type.GetMethod("ApplyResult",F).Invoke(page,new[]{JsonUtility.FromJson(ResultContractChecks.Result(outcome),type.GetNestedType("ResultStatus",BindingFlags.NonPublic))});
    yield return null;ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd18-result-"+width+"-"+outcome+".png");yield return new WaitForEndOfFrame();yield return null;Destroy(page.gameObject);page=null;
   }
  }
  Debug.Log("FD18 RESULT VISUAL PASS: 4 synthetic captures");EditorApplication.Exit(0);
 }
 void OnGUI(){if(page)typeof(RoomPreviewPage).GetMethod("OnGUI",F).Invoke(page,null);}
}
