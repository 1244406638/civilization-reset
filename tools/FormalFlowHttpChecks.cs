using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;

[InitializeOnLoad] public static class FormalFlowHttpChecks {
 static FormalFlowHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("FormalFlowQA",false)){SessionState.SetBool("FormalFlowQA",false);new GameObject("Formal flow QA").AddComponent<FormalFlowHttpRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated QA required");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool("FormalFlowQA",true);EditorApplication.isPlaying=true;}
}
public sealed class FormalFlowHttpRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 string body;long status;
 [Serializable] sealed class Login{public DevelopmentSession.Data data;}
 static object Field(object o,string k)=>o.GetType().GetField(k,F).GetValue(o);
 static object Invoke(object o,string k,params object[] args)=>o.GetType().GetMethod(k,F).Invoke(o,args);
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Debug.Log("FORMAL FLOW CHECK "+label);}
 IEnumerator Call(string path,string token,string payload){using(var r=new UnityWebRequest("http://127.0.0.1:18797"+path,payload==null?"GET":"POST")){if(payload!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.SetRequestHeader("Content-Type","application/json");}r.downloadHandler=new DownloadHandlerBuffer();if(token!=null)r.SetRequestHeader("Authorization","Bearer "+token);r.timeout=8;r.redirectLimit=0;yield return r.SendWebRequest();status=r.responseCode;body=r.downloadHandler.text;}}
 IEnumerator Start(){Application.runInBackground=true;var stack=new Stack<IEnumerator>();stack.Push(Verify());while(stack.Count>0){object current=null;try{if(!stack.Peek().MoveNext()){stack.Pop();continue;}current=stack.Peek().Current;}catch(Exception e){Debug.LogError("FORMAL FLOW FAIL "+e);EditorApplication.Exit(1);yield break;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}Debug.Log("FORMAL FLOW PASS");EditorApplication.Exit(0);}
 IEnumerator Verify(){
  typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
  typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18797");
  yield return Call("/v1/auth/mini-session",null,"{\"platform_code\":\"fixture-"+Guid.NewGuid().ToString("N")+"\",\"client_build\":1,\"agreement_versions\":{\"terms\":\"fixture\",\"privacy\":\"fixture\"}}");Check(status==200,"fixture platform exchange via formal auth endpoint");
  var session=JsonUtility.FromJson<Login>(body).data;DevelopmentSession.AcceptWechat(session);string token=session.access_token??session.token;
  yield return Call("/v1/servers/enter",token,"{\"server_id\":\"formal-1\",\"client_build\":1}");Check(status==200,"formal server admission");
  var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var previous=new GameObject("Previous",typeof(RectTransform),typeof(BootPage));previous.transform.SetParent(canvas.transform,false);
  CharacterPage.Open(previous.GetComponent<BootPage>(),token,"formal-1","world-formal");
  var character=FindObjectOfType<CharacterPage>();float until=Time.realtimeSinceStartup+15;
  while(Field(character,"context")==null&&Time.realtimeSinceStartup<until)yield return null;
  Check(Field(character,"context")!=null,"UI04 loads empty formal world");
  ((UnityEngine.UI.InputField)Field(character,"input")).text="正式验收";character.Handle("PrimaryAction");
  until=Time.realtimeSinceStartup+15;while((bool)Field(character,"busy")&&Time.realtimeSinceStartup<until)yield return null;
  Check(Field(character,"selected")!=null,"UI04 creates formal role");
  var selected=Field(character,"selected");string roleId=(string)selected.GetType().GetField("role_id").GetValue(selected);
  yield return Call("/v1/sessions/enter",token,"{\"server_id\":\"formal-1\",\"role_id\":\""+roleId+"\",\"client_build\":1,\"manifest_version\":\"local-bundled-v1\",\"protocol_version\":\"local-test-v0\"}");Check(status==200,"formal entry response "+body);
  character.Handle("PrimaryAction");
  TrainingPage training=null;until=Time.realtimeSinceStartup+20;
  while(Time.realtimeSinceStartup<until){training=FindObjectOfType<TrainingPage>();if(training&&!(bool)Field(training,"busy")&&Field(training,"state")!=null)break;yield return null;}
  if(!training||Field(training,"state")==null)Debug.Log("FORMAL ROUTE DIAGNOSTIC character="+(character?Field(character,"message"):"gone")+" tutorial="+(FindObjectOfType<TutorialEntryPage>()!=null)+" training="+(training?Field(training,"notice"):"absent"));
  Check(training&&Field(training,"state")!=null,"role routes to actual training page");
  Invoke(training,"ModalAction","SkipConfirmed");
  TutorialEntryPage lobby=null;until=Time.realtimeSinceStartup+20;
  while(Time.realtimeSinceStartup<until){lobby=FindObjectOfType<TutorialEntryPage>();if(lobby&&(bool)Field(lobby,"connected"))break;yield return null;}
  Check(lobby&&(bool)Field(lobby,"connected"),"training skip persists and opens formal lobby");
  yield return Call("/v1/tutorial",token,null);Check(status==200&&body.Contains("skipped"),"central tutorial status persisted");
  yield return (IEnumerator)Invoke(lobby,"CheckMatch");RoomPreviewPage page=null;until=Time.realtimeSinceStartup+30;
  while(Time.realtimeSinceStartup<until){page=FindObjectOfType<RoomPreviewPage>();if(page&&(bool)Field(page,"connected")&&((RoomMapView)Field(page,"mapView")).Gameplay!=null)break;yield return null;}
  Check(page&&(bool)Field(page,"connected"),"formal lobby enters authoritative room");var map=(RoomMapView)Field(page,"mapView");Check(map.Gameplay!=null,"room loaded and started");
  string actor=map.State.self.actor_id;Invoke(page,"CloseSocket");yield return (IEnumerator)Invoke(page,"Enter");until=Time.realtimeSinceStartup+10;
  while(!(bool)Field(page,"connected")&&Time.realtimeSinceStartup<until)yield return null;
  Check((bool)Field(page,"connected")&&map.State.self.actor_id==actor,"reconnect retains original actor");
  yield return DesktopVictoryPilot.Run(page,map);
  until=Time.realtimeSinceStartup+20;while(!(bool)Field(page,"formalCommitted")&&Time.realtimeSinceStartup<until)yield return null;
  Check((bool)Field(page,"formalCommitted"),"formal settlement confirmed by client");
  string match=map.Gameplay.result_preview.match_id;
  yield return Call("/v1/matches/"+match+"/result",token,null);Check(status==200,"result endpoint committed");
  string first=JsonUtility.ToJson(JsonUtility.FromJson<ResultEnvelope>(body).data);
  for(int i=0;i<10;i++){yield return Call("/v1/matches/"+match+"/result",token,null);Check(status==200&&JsonUtility.ToJson(JsonUtility.FromJson<ResultEnvelope>(body).data)==first,"repeat result unchanged "+i);}
  yield return Call("/v1/lobby",token,null);Check(status==200&&body.Contains("\"scope\": \"formal\"")&&body.Contains(match),"lobby restores committed result");
 }
 [Serializable] sealed class ResultEnvelope{public ResultData data;}
 [Serializable] sealed class ResultData{public string state,scope;public Result result;}
 [Serializable] sealed class Result{public string match_id,outcome,collection_coin_delta,digest;public int score;}
}
