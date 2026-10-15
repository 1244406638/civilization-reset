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
   foreach(bool large in new[]{false,true})
   foreach(string outcome in new[]{"victory","survived_unqualified","eliminated","aborted","development","pending","failed","preview"}){
    SettingsRuntime.LargeText=large;
    page=new GameObject("Result fixture").AddComponent<RoomPreviewPage>();page.enabled=false;var type=typeof(RoomPreviewPage);
    type.GetField("font",F).SetValue(page,Resources.Load<Font>("GameUI/PrototypeChinese"));
    type.GetField("mapView",F).SetValue(page,new RoomMapView());
    type.GetField("ticket",F).SetValue(page,JsonUtility.FromJson("{\"match_id\":\"m\",\"status\":\"started\"}",type.GetNestedType("Ticket",BindingFlags.NonPublic)));
    bool pending=outcome=="pending"||outcome=="failed"||outcome=="preview";
    string json=pending?"{\"state\":\"pending\",\"phase\":\"awaiting_transaction\"}":ResultContractChecks.Result(outcome=="development"?"victory":outcome,outcome=="development"?"development":"formal");
    type.GetMethod("ApplyResult",F).Invoke(page,new[]{JsonUtility.FromJson(json,type.GetNestedType("ResultStatus",BindingFlags.NonPublic))});
    if(outcome=="failed"){type.GetField("resultFailed",F).SetValue(page,true);type.GetField("message",F).SetValue(page,"网络暂不可用。可重试查询，或返回大厅等待到账通知。");}
    if(outcome=="pending")type.GetField("queryingResult",F).SetValue(page,true);
    if(outcome=="preview")type.GetField("resultPreview",F).SetValue(page,new RoomGameplay.ResultPreview{outcome="victory",score=62,proposed_collection_coin_delta="999",proposed_codex_unlocks=new[]{"C001"},score_breakdown=new RoomGameplay.ScoreBreakdown{victory=40,objective=20,memory=2}});
    yield return null;ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd18-result-"+width+"-"+outcome+(large?"-large":"")+".png");yield return new WaitForEndOfFrame();yield return null;Destroy(page.gameObject);page=null;
   }
  }
  SettingsRuntime.LargeText=false;
  Debug.Log("FD18 RESULT VISUAL PASS: 32 synthetic captures (standard/large text)");EditorApplication.Exit(0);
 }
 void OnGUI(){if(page)typeof(RoomPreviewPage).GetMethod("OnGUI",F).Invoke(page,null);}
}
