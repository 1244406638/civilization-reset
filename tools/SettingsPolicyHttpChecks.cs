using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad] public static class SettingsPolicyHttpChecks {
 static SettingsPolicyHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("PolicyHttp",false)){SessionState.SetBool("PolicyHttp",false);new GameObject("Policy QA").AddComponent<SettingsPolicyHttpRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("isolated only");SessionState.SetBool("PolicyHttp",true);EditorApplication.isPlaying=true;}
}
public sealed class SettingsPolicyHttpRunner:MonoBehaviour {
 HttpListener host;volatile string mode="ok";int checks;ProfileSettingsClient client;
 Transform Panel=>FindObjectOfType<ProfileSettingsPanel>().transform.Find("Settings panel");
 void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 void Click(string name){Panel.Find(name).GetComponent<Button>().onClick.Invoke();}
 IEnumerator Wait(){float end=Time.realtimeSinceStartup+10;while(!Panel.Find("重新加载").GetComponent<Button>().interactable&&Time.realtimeSinceStartup<end)yield return null;Check(Panel.Find("重新加载").GetComponent<Button>().interactable,"request completes");yield return null;}
 void Serve(){while(host!=null){HttpListenerContext c;try{c=host.GetContext();}catch{return;}string m=mode;ThreadPool.QueueUserWorkItem(_=>{try{if(m=="slow")Thread.Sleep(800);string text=string.Concat(System.Linq.Enumerable.Repeat("测试正文，仅供开发联调。<b>纯文本</b>\\n",80));string json=m=="bad"?"{}":"{\"is_production_document\":false,\"allow_publish\":false,\"version\":\"local-test-v1\",\"terms\":\""+text+"\",\"privacy\":\"隐私测试正文\"}";byte[] bytes=Encoding.UTF8.GetBytes(json);c.Response.ContentLength64=bytes.Length;c.Response.OutputStream.Write(bytes,0,bytes.Length);c.Response.Close();}catch{}});}}
 IEnumerator Start(){var run=Suite();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Debug.LogError("POLICY HTTP FAIL "+e);host?.Close();EditorApplication.Exit(1);yield break;}if(!more)break;yield return run.Current;}host.Close();Debug.Log("POLICY HTTP PASS assertions="+checks);EditorApplication.Exit(0);}
 IEnumerator Suite(){
  host=new HttpListener();host.Prefixes.Add("http://127.0.0.1:18796/");host.Start();new Thread(Serve){IsBackground=true}.Start();typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18796");
  client=new GameObject("Settings owner").AddComponent<ProfileSettingsClient>();client.enabled=false;typeof(ProfileSettingsClient).GetProperty("Sync").SetValue(client,new ProfileSettingsSync(new Dictionary<string,object>()));
  ProfileSettingsPanel.Open(this,client,_=>{});yield return null;Click("Viewport/Rows/用户协议");yield return Wait();
  Check(Panel.Find("Policy version").GetComponent<Text>().text.Contains("local-test-v1"),"version shown");var text=Panel.Find("Policy viewport/Policy body").GetComponent<Text>();Check(text.text.Contains("<b>")&&!text.supportRichText,"literal body");Check(text.rectTransform.rect.height>Panel.Find("Policy viewport").GetComponent<RectTransform>().rect.height,"long text scrolls");Check(Panel.Find("Policy version").GetComponent<Text>().text.Contains("非正式"),"development label");Capture();SettingsRuntime.LargeText=true;yield return null;yield return null;Check(Panel.Find("Policy viewport/Policy body").GetComponent<Text>().fontSize==22,"large text survives rebuild");Check(Panel.Find("Policy version").GetComponent<Text>().text.Contains("local-test-v1"),"resize preserves document");Capture();
  Click("返回设置");yield return null;Check(Panel.Find("Viewport/Rows/用户协议")!=null,"return settings");Click("Viewport/Rows/隐私说明");yield return Wait();Check(Panel.Find("Policy viewport/Policy body").GetComponent<Text>().text=="隐私测试正文","privacy selected");
  mode="bad";Click("重新加载");yield return Wait();Check(Panel.Find("Policy viewport/Policy body").GetComponent<Text>().text.Contains("加载失败"),"malformed failure");Check(!Panel.Find("Policy version").GetComponent<Text>().text.Contains("local-test-v1"),"no stale version");mode="ok";Click("重新加载");yield return Wait();Check(Panel.Find("Policy viewport/Policy body").GetComponent<Text>().text=="隐私测试正文","retry success");
  mode="slow";Click("重新加载");Click("返回设置");yield return new WaitForSecondsRealtime(1);Check(!Panel.Find("Policy title"),"late response cannot reopen");Check(client.Sync.Local.Count==0&&!client.Sync.HasPending,"preferences unchanged");
  Click("Viewport/Rows/用户协议");Destroy(FindObjectOfType<ProfileSettingsPanel>().gameObject);yield return new WaitForSecondsRealtime(1);Check(!FindObjectOfType<ProfileSettingsPanel>(),"close aborts request");
 }
 void Capture(){var canvas=FindObjectOfType<ProfileSettingsPanel>().GetComponent<Canvas>();var camera=new GameObject("Policy camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;var rt=new RenderTexture(Screen.width,Screen.height,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../settings-policy.png"),png.EncodeToPNG());RenderTexture.active=prior;canvas.renderMode=RenderMode.ScreenSpaceOverlay;camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(png);Destroy(camera.gameObject);}
}
