using System;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
public static class ResultContractChecks {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static readonly Type T=typeof(RoomPreviewPage);
 static int count;
 public static string Result(string outcome="victory",string scope="formal") {
  bool win=outcome=="victory";
  return "{\"state\":\"committed\",\"scope\":\""+scope+"\",\"result\":{\"match_id\":\"m\",\"digest\":\"server-digest\",\"outcome\":\""+outcome+"\",\"objective_completed\":"+(win?"true":"false")+",\"score\":"+(win?"62":"0")+",\"score_breakdown\":{\"victory\":"+(win?"40":"0")+",\"objective\":"+(win?"20":"0")+",\"public_task\":0,\"memory\":"+(win?"2":"0")+",\"trick\":0},\"collection_coin_delta\":\""+(win?"2":"0")+"\",\"codex_unlocked\":[],\"world_contribution\":0}}";
 }
 static bool Apply(RoomPreviewPage p,string json){return (bool)T.GetMethod("ApplyResult",F).Invoke(p,new[]{JsonUtility.FromJson(json,T.GetNestedType("ResultStatus",BindingFlags.NonPublic))});}
 static void Check(bool b,string why){if(!b)throw new Exception(why);count++;}
 static RoomPreviewPage Page(){var p=new GameObject("Result fixture").AddComponent<RoomPreviewPage>();p.enabled=false;T.GetField("ticket",F).SetValue(p,JsonUtility.FromJson("{\"match_id\":\"m\",\"status\":\"started\"}",T.GetNestedType("Ticket",BindingFlags.NonPublic)));return p;}
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
  foreach(var outcome in new[]{"victory","survived_unqualified","eliminated","aborted"}){
   var p=Page();try{Check(Apply(p,Result(outcome)),outcome);Check((bool)T.GetField("formalCommitted",F).GetValue(p),"formal committed");Check(Apply(p,"{\"state\":\"pending\"}"),"ignore late pending");Check(((RoomGameplay.ResultPreview)T.GetField("resultPreview",F).GetValue(p)).outcome==outcome,"no downgrade");}finally{UnityEngine.Object.DestroyImmediate(p.gameObject);}
  }
  foreach(var bad in new[]{Result().Replace("\"m\"","\"other\""),Result().Replace("62","63"),Result("aborted").Replace("\"0\"","\"2\""),Result().Replace("true","false"),Result(scope:"unknown")}){var p=Page();try{Check(!Apply(p,bad),"invalid result rejected");}finally{UnityEngine.Object.DestroyImmediate(p.gameObject);}}
  var dev=Page();try{Check(Apply(dev,Result(scope:"development")),"development compatible");Check((bool)T.GetField("developmentCommitted",F).GetValue(dev),"development scope");}finally{UnityEngine.Object.DestroyImmediate(dev.gameObject);}
  var pending=Page();try{Check(Apply(pending,"{\"state\":\"pending\",\"next_poll_after_ms\":5000}"),"pending accepted");Check(!(bool)T.GetField("formalCommitted",F).GetValue(pending),"pending never pays");}finally{UnityEngine.Object.DestroyImmediate(pending.gameObject);}
  var live=Page();try{
   T.GetField("message",F).SetValue(live,"连接已断开，请重连");
   Check(Apply(live,"{\"state\":\"pending\",\"phase\":\"round_active\",\"next_poll_after_ms\":1000}"),"live round response accepted");
   Check((string)T.GetField("message",F).GetValue(live)=="连接已断开，请重连","active round must preserve reconnect prompt");
   Check(T.GetField("resultPreview",F).GetValue(live)==null,"active round must not show settlement");
   Check(Apply(live,"{\"state\":\"pending\",\"phase\":\"awaiting_transaction\"}"),"frozen pending accepted");
   Check(((string)T.GetField("message",F).GetValue(live)).Contains("结算处理中"),"frozen result must show pending notice");
  }finally{UnityEngine.Object.DestroyImmediate(live.gameObject);}
  var model=new RoomResultView.Model{Result=new RoomGameplay.ResultPreview{outcome="victory",proposed_collection_coin_delta="999",proposed_codex_unlocks=new[]{"C001"}},Coins="999"};
  Check(model.Title=="结算处理中"&&model.CoinText=="待确认"&&model.CodexText=="待确认","preview never presents victory or uncommitted rewards as final");
  model.Failed=true;Check(model.Title=="结算查询失败"&&model.CoinText=="待确认","failed query cannot pay");
  model.Committed=true;model.Coins="4";Check(model.Title=="胜利条件已达成"&&model.CoinText=="4","committed authoritative amount only");
  foreach(string outcome in new[]{"survived_unqualified","eliminated","aborted"}){model.Result.outcome=outcome;Check(model.Title!="胜利条件已达成",outcome+" never victory");}
  foreach(int width in new[]{640,1280}){var panel=RoomResultView.PanelRect(width,width*9/16);var footer=RoomResultView.FooterRect(panel);Check(panel.Contains(footer.min)&&panel.Contains(footer.max),"footer contained at "+width);}
  Debug.Log("FD18 RESULT CONTRACT PASS: "+count+" checks");
 }
}
