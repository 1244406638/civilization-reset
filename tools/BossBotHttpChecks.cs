using System;
using System.Collections;
using System.Reflection;
using System.Text;
using System.IO;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
[InitializeOnLoad] public static class BossBotHttpChecks {
 static BossBotHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BossBotQA",false)){SessionState.SetBool("BossBotQA",false);new GameObject("Boss bot QA").AddComponent<BossBotHttpRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated QA required");EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Show();SessionState.SetBool("BossBotQA",true);EditorApplication.isPlaying=true;}
}
public class BossBotHttpRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;string body;long status;int checks;
 [Serializable] class Login{public string token;} [Serializable] class Context{public string session_handle;}[Serializable] class Role{public string role_id;}[Serializable] class Created{public Role role;}
 object Field(object o,string name)=>o.GetType().GetField(name,F).GetValue(o);
 void Check(bool ok,string why){if(!ok){Debug.LogError("BOSS BOT FAIL "+why);EditorApplication.Exit(1);throw new Exception(why);}checks++;}
 IEnumerator Call(string path,string token,string payload){using(var r=new UnityWebRequest("http://127.0.0.1:18794"+path,"POST")){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");if(token!=null)r.SetRequestHeader("Authorization","Bearer "+token);r.timeout=8;yield return r.SendWebRequest();status=r.responseCode;body=r.downloadHandler.text;}}
 IEnumerator Until(Func<bool> condition,string label,float seconds=12){float end=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;Check(condition(),label);}
 void Offset(string value)=>File.WriteAllText(Application.dataPath+"/../../boss-bot-offset.txt",value);
 IEnumerator Start(){
  Application.runInBackground=true;typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18794");
  yield return Call("/dev/login",null,"{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\"}");Check(status==200,"login");var token=JsonUtility.FromJson<Login>(body).token;
  yield return Call("/character/context",token,"{\"server_id\":\"local-1\"}");var context=JsonUtility.FromJson<Context>(body);
  yield return Call("/characters",token,"{\"server_id\":\"local-1\",\"session_handle\":\""+context.session_handle+"\",\"mutation_id\":\""+Guid.NewGuid().ToString("N")+"\",\"appearance_id\":\"appearance_male_01\",\"normalized_name\":\"终局"+(DateTime.UtcNow.Ticks%1000000)+"\"}");Check(status==200,"role");string role=JsonUtility.FromJson<Created>(body).role.role_id;
  yield return Call("/v1/tutorial/skip",token,"{\"tutorial_version\":\"fd07-v1\"}");Check(status==200,"skip");
  var owner=new GameObject("QA lobby",typeof(RectTransform)).AddComponent<TutorialEntryPage>();foreach(var pair in new[]{new[]{"token",token},new[]{"server","local-1"},new[]{"roleId",role}})typeof(TutorialEntryPage).GetField(pair[0],F).SetValue(owner,pair[1]);typeof(TutorialEntryPage).GetField("font",F).SetValue(owner,Resources.Load<Font>("GameUI/PrototypeChinese"));
  RoomPreviewPage.Open(owner,token,"终局验收","appearance_male_01");var page=FindObjectOfType<RoomPreviewPage>();var map=(RoomMapView)Field(page,"mapView");
  yield return Until(()=>map.Gameplay!=null&&Field(page,"matchingView")==null,"real room ready");Check(map.Bots.Count==49,"49 bot identifiers");
  var positions=new System.Collections.Generic.Dictionary<string,Vector2>();foreach(var a in map.State.visible)positions[a.actor_id]=new Vector2(a.x,a.y);
  yield return Until(()=>Array.Exists(map.State.visible,a=>positions.ContainsKey(a.actor_id)&&Vector2.Distance(positions[a.actor_id],new Vector2(a.x,a.y))>100),"visible autonomous bots move",5);
  foreach(var a in map.State.visible)Check(map.ActorArt(a.actor_id)!=null,"bot appearance");
  ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../boss-bot-live.png");yield return new WaitForEndOfFrame();
  Offset("225000");yield return Until(()=>map.Gameplay.boss_phase!=null&&!string.IsNullOrEmpty(map.Gameplay.boss_phase.candidate_id),"boss warning candidate");Check(map.Gameplay.boss_phase.state=="waiting","not spawned before final phase");
  Offset("240000");yield return Until(()=>map.Gameplay.boss_phase.state=="enter","boss entry grace");Check(Array.TrueForAll(map.Gameplay.npcs,n=>n.kind!="patrol"),"patrols retired");yield return Until(()=>map.Gameplay.boss_phase.state!="enter","boss begins after grace",5);
  Offset("248000");yield return Until(()=>map.Gameplay.boss_phase.scan_warning_ms>0,"scan warning received");ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../boss-scan-live.png");yield return new WaitForEndOfFrame();
  Offset("250000");yield return Until(()=>map.Gameplay.boss_phase.scan_warning_ms==0,"scan boundary");
  Offset("300000");yield return Until(()=>map.Gameplay.frozen,"server freeze");Check(map.Gameplay.boss_phase.state=="frozen","boss frozen");
  Destroy(page.gameObject);Destroy(owner.gameObject);Debug.Log("BOSS BOT HTTP PASS: "+checks+" assertions, real socket with isolated accelerated clock");EditorApplication.Exit(0);
 }
}
