using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class WeeklyRankingChecks {
 [Serializable] sealed class Wire {public WeeklyRanking data;}
 public static WeeklyRanking HttpFixture=>JsonUtility.FromJson<Wire>(System.IO.File.ReadAllText(Application.dataPath+"/../../ranking-real-http.json")).data;
 static WeeklyRankingChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WeeklyRankingChecks",false)){SessionState.SetBool("WeeklyRankingChecks",false);new GameObject("Ranking QA").AddComponent<WeeklyRankingRunner>();}};}
 public static WeeklyRanking Fixture(int count=20){var entries=new WeeklyRanking.Entry[count];for(int i=0;i<count;i++)entries[i]=new WeeklyRanking.Entry{rank=i+1,player_id="p"+i,display_name="文明探索者"+(i+1),total_score=1000-i*10,victory_count=10,public_task_score=200,avatar_summary=new WeeklyRanking.Avatar{base_avatar_id=i%2==0?"appearance_female_01":"appearance_male_01"}};return new WeeklyRanking{week_key="2026-10-05",current_week_key="2026-10-12",score_rule_version="fd1-score-1",week_start_at=1791129600000L,week_end_at=1791734400000L,generated_at=1791800000000L,updated_at=1791700000000L,entries=entries,next_cursor=count==20?20:0,self=new WeeklyRanking.Entry{rank=105,player_id="self",display_name="我",total_score=300,victory_count=2,public_task_score=20}};}
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
  if(!HttpFixture.Valid(null,0)||HttpFixture.self==null||HttpFixture.self.display_name!="恢复角色")throw new Exception("Real HTTP settlement ranking rejected");
  Debug.Log("FD20 REAL HTTP JSON PASS");
  var data=Fixture();if(!data.Valid("2026-10-05",0))throw new Exception("Valid data rejected");if(data.Valid("2026-10-12",0))throw new Exception("Wrong week accepted");data.entries[0].total_score=1001;if(data.Valid(null,0))throw new Exception("Score cap missing");data.entries[0].total_score=1000;data.entries[1].rank=1;if(data.Valid(null,0))throw new Exception("Duplicate rank accepted");
  data=Fixture(0);data.self=null;var json=JsonUtility.ToJson(data).Replace("\"next_cursor\":0","\"next_cursor\":null");if(!JsonUtility.FromJson<WeeklyRanking>(json).Valid(null,0))throw new Exception("Empty/null cursor rejected");
  string url;if(!ServiceEndpoint.TryCombine("https://api.example.com","/v1/leaderboards/overall?week_key=2026-10-05&cursor=20&limit=20",out url))throw new Exception("Leaderboard query blocked");foreach(var q in new[]{"/v1/leaderboards/overall?unexpected=x","/v1/leaderboards/overall?cursor=0&cursor=20","/v1/notifications?week_key=2026-10-05"})if(ServiceEndpoint.TryCombine("https://api.example.com",q,out url))throw new Exception("Invalid query accepted");
  Debug.Log("FD20 RANK CONTRACT PASS: 9 checks");SessionState.SetBool("WeeklyRankingChecks",true);EditorApplication.isPlaying=true;
 }
}
public sealed class WeeklyRankingRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 IEnumerator Start(){
  foreach(int width in new[]{1280,640}){
   var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{width,width*9/16});Destroy(helper.gameObject);yield return new WaitForSecondsRealtime(.5f);if(Screen.width!=width||Screen.height!=width*9/16)throw new Exception("Ranking capture dimensions mismatch");
   foreach(var state in new[]{"scores","rules","empty","failed","development","development-rules","http"}){
    var go=new GameObject("Ranking fixture",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));var panel=go.AddComponent<WeeklyRankingPanel>();panel.enabled=false;var t=typeof(WeeklyRankingPanel);
    var data=WeeklyRankingChecks.Fixture(state=="empty"?0:20);if(state=="empty")data.self=null;if(state.StartsWith("development"))data.scope="development";
    if(state=="http"){data=WeeklyRankingChecks.HttpFixture;if(data==null||!data.Valid(null,0)||data.entries.Length!=1)throw new Exception("HTTP fixture missing after domain reload");}
    t.GetField("data",F).SetValue(panel,state=="failed"?null:data);t.GetField("rules",F).SetValue(panel,state.EndsWith("rules"));if(state=="failed")t.GetField("error",F).SetValue(panel,"排行暂不可用，请点击刷新重试。");
    t.GetMethod("Initialize",F).Invoke(panel,null);yield return null;
    var title=go.transform.Find("Panel/Title").GetComponent<UnityEngine.UI.Text>();if(title.preferredHeight>title.rectTransform.rect.height)throw new Exception("Ranking title clipped");
    foreach(var text in go.GetComponentsInChildren<UnityEngine.UI.Text>()){
     if(text.fontStyle!=FontStyle.Normal)throw new Exception("Synthetic font weight remains");
     if(text.name=="Score"&&text.preferredWidth>text.rectTransform.rect.width)throw new Exception("Score exceeds single-line area");
     if(text.name=="Name"){var score=text.transform.parent.Find("Score").GetComponent<RectTransform>();if(text.rectTransform.anchoredPosition.x+text.rectTransform.rect.width>score.anchoredPosition.x-8)throw new Exception("Nickname overlaps score");}
    }
    if(state=="http"){
     go.transform.Find("Panel/查询选项").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
     go.transform.Find("Panel/Viewport/Rows/计分规则").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
     if(!go.transform.Find("Panel/Viewport/Rows/Rules"))throw new Exception("Rules button did not navigate");
     go.transform.Find("Panel/返回榜单").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
     if(!go.transform.Find("Panel/Viewport/Rows/Rank 1"))throw new Exception("Return lost loaded ranking");
    }
    foreach(var button in go.GetComponentsInChildren<UnityEngine.UI.Button>()){var art=button.GetComponent<UnityEngine.UI.Image>();if(!art.preserveAspect||art.rectTransform.rect.width>240.1f)throw new Exception("Button artwork stretched");}
    if(state.EndsWith("rules")){var rule=go.transform.Find("Panel/Viewport/Rows/Rules").GetComponent<UnityEngine.UI.Text>();var viewport=go.transform.Find("Panel/Viewport").GetComponent<RectTransform>();if(-rule.rectTransform.anchoredPosition.y>=viewport.rect.height)throw new Exception("Rules begin below visible viewport");if(rule.rectTransform.rect.height<rule.preferredHeight)throw new Exception("Rules clipped");}
    ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd20-"+width+"-"+state+".png");yield return new WaitForEndOfFrame();yield return null;Destroy(go);yield return null;
   }
  }
  Debug.Log("FD20 RANK VISUAL PASS: 12 synthetic and 2 real HTTP payload captures");EditorApplication.Exit(0);
 }
}
