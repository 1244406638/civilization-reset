using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
[InitializeOnLoad] public static class ProfileSettingsHttpChecks {
 static ProfileSettingsHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("SettingsHttp",false)){SessionState.SetBool("SettingsHttp",false);new GameObject("Settings QA").AddComponent<ProfileSettingsHttpRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("isolated only");PlayerSettings.companyName="CivilizationResetQA";PlayerSettings.productName="SettingsHttpQA";SessionState.SetBool("SettingsHttp",true);EditorApplication.isPlaying=true;}
}
public sealed class ProfileSettingsHttpRunner:MonoBehaviour {
 int checks;long code;string body;ProfileSettingsClient client;
 void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 IEnumerator Call(string path,string payload=null,string token=null,string method=null){using(var r=new UnityWebRequest("http://127.0.0.1:18795"+path,method??(payload==null?"GET":"POST"))){r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;if(token!=null)r.SetRequestHeader("Authorization","Bearer "+token);if(payload!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.SetRequestHeader("Content-Type","application/json");}yield return r.SendWebRequest();code=r.responseCode;body=r.downloadHandler.text;}}
 IEnumerator WaitSync(){float until=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<until&&client.Sync.Status!="已同步")yield return null;Check(client.Sync.Status=="已同步","sync timeout: "+client.Sync.Status);}
 IEnumerator Start(){var run=Suite();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Debug.LogError("SETTINGS HTTP FAIL "+e);EditorApplication.Exit(1);yield break;}if(!more)break;yield return run.Current;}Debug.Log("SETTINGS HTTP PASS: "+checks+" assertions");EditorApplication.Exit(0);}
 IEnumerator Suite(){
  ProfileSettingsSyncChecks.Run();Dictionary<string,object> values;int revision;
  Check(ProfileSettingsWire.Parse("{\"data\":{\"settings\":{},\"revision\":0}}",out values,out revision)&&values.Count==0,"empty parser");
  foreach(var bad in new[]{"{}","{\"data\":{\"settings\":{\"music_volume\":true},\"revision\":0}}","{\"data\":{\"settings\":{\"vibration\":null},\"revision\":0}}","{\"data\":{\"settings\":{},\"revision\":1.2}}","{\"data\":{\"settings\":{},\"revision\":0,\"revision\":2}}"})Check(!ProfileSettingsWire.Parse(bad,out values,out revision),"invalid wire rejected");
  var stored=ProfileSettingsWire.Store(new Dictionary<string,object>{{"vibration",false},{"music_volume",.25},{"quality","high"}});Check(ProfileSettingsWire.Parse(stored,out values,out revision)&&!(bool)values["vibration"]&&values.Count==3,"cache roundtrip");
  typeof(ServiceEndpoint).GetField("loaded",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,"http://127.0.0.1:18795");
  string login="{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\",\"resume_key\":\""+Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N")+"\"}";
  yield return Call("/dev/login",login);Check(code==200,"login");var session=JsonUtility.FromJson<DevelopmentSession.Data>(body);DevelopmentSession.Accept(session);client=ProfileSettingsClient.Bind(session.token);yield return WaitSync();Check(client.Sync.Local.Count==0,"no default cloud writes");
  var sound=new GameObject("Effects",typeof(AudioSource));sound.GetComponent<AudioSource>().volume=.8f;sound.AddComponent<SettingsAudioChannel>();client.Change("effects_volume",.25f);Check(Mathf.Abs(sound.GetComponent<AudioSource>().volume-.2f)<.001f,"immediate independent gain");client.Change("music_volume",.6f);Check(Mathf.Abs(sound.GetComponent<AudioSource>().volume-.2f)<.001f,"music does not change effects");yield return WaitSync();
  yield return Call("/v1/profile/settings",null,session.token);Check(code==200&&ProfileSettingsWire.Parse(body,out values,out revision)&&Math.Abs((double)values["effects_volume"]-.25)<.001,"real PATCH persisted");
  yield return Call("/v1/profile/settings","{\"expected_revision\":"+revision+",\"changed_fields\":{\"quality\":\"low\"}}",session.token,"PATCH");Check(code==200,"other device update");client.Change("music_volume",.4f);yield return WaitSync();Check((string)client.Sync.Local["quality"]=="low"&&QualitySettings.GetQualityLevel()==0,"conflict merge and quality apply");
  client.Change("text_size","large");Check(SettingsRuntime.LargeText,"text immediate");yield return WaitSync();
  ProfileSettingsPanel.Open(this,client,_=>{});yield return null;Check(FindObjectsOfType<ProfileSettingsPanel>().Length==1,"panel open");ProfileSettingsPanel.Open(this,client,_=>{});Check(FindObjectsOfType<ProfileSettingsPanel>().Length==1,"panel no duplicate");
  Canvas.ForceUpdateCanvases();foreach(var button in FindObjectOfType<ProfileSettingsPanel>().GetComponentsInChildren<Button>())Check(button.GetComponent<RectTransform>().rect.height>=44,"button touch height");foreach(var slider in FindObjectOfType<ProfileSettingsPanel>().GetComponentsInChildren<Slider>())Check(slider.GetComponent<RectTransform>().rect.height>=44,"slider touch height");foreach(var text in FindObjectOfType<ProfileSettingsPanel>().GetComponentsInChildren<Text>())if(text.name=="Title"||text.name.EndsWith(" label"))Check(text.cachedTextGenerator.vertexCount>0,"label generated: "+text.name);Capture("settings-large");var scroll=FindObjectOfType<ProfileSettingsPanel>().GetComponentInChildren<ScrollRect>();scroll.verticalNormalizedPosition=0;yield return null;Capture("settings-large-bottom");Check(scroll.content.anchoredPosition.y>0,"small screen scroll reaches lower rows");var panel=FindObjectOfType<ProfileSettingsPanel>();Destroy(panel.gameObject);yield return null;client.Change("music_volume",.35f);yield return WaitSync();Check(!FindObjectOfType<ProfileSettingsPanel>(),"closing panel preserves saving");
  client.Change("music_volume",.15f);Destroy(client.gameObject);yield return null;client=ProfileSettingsClient.Bind(session.token);Check(Math.Abs(Convert.ToDouble(client.Sync.Local["music_volume"])-.15)<.001&&client.Sync.HasPending,"dirty cache restores");yield return WaitSync();
  yield return Call("/dev/login","{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\"}");Check(code==200,"second account");var second=JsonUtility.FromJson<DevelopmentSession.Data>(body);DevelopmentSession.Accept(second);client=ProfileSettingsClient.Bind(second.token);yield return WaitSync();Check(client.Sync.Local.Count==0&&!SettingsRuntime.LargeText&&SettingsRuntime.Music==1,"account isolated runtime reset");Destroy(sound);
 }
 void Capture(string name){var p=FindObjectOfType<ProfileSettingsPanel>();var canvas=p.GetComponent<Canvas>();var camera=new GameObject("Render camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=Screen.height/2;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;var rt=new RenderTexture(Screen.width,Screen.height,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../"+name+".png"),png.EncodeToPNG());RenderTexture.active=prior;canvas.renderMode=RenderMode.ScreenSpaceOverlay;camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(png);Destroy(camera.gameObject);}
}
