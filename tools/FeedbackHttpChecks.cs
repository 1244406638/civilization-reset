using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
[InitializeOnLoad] public static class FeedbackHttpChecks {
 static FeedbackHttpChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("FeedbackQA",false)){SessionState.SetBool("FeedbackQA",false);new GameObject("Feedback QA").AddComponent<FeedbackHttpRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("isolated only");SessionState.SetBool("FeedbackQA",true);EditorApplication.isPlaying=true;}
}
public sealed class FeedbackHttpRunner:MonoBehaviour {
 int checks;Transform Panel=>FindObjectOfType<ProfileSettingsPanel>().transform.Find("Settings panel");
 void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 void Click(string name){Panel.Find(name).GetComponent<Button>().onClick.Invoke();}
 IEnumerator Wait(){yield return null;float end=Time.realtimeSinceStartup+12;while(Panel.Find("提交反馈")&&!Panel.Find("提交反馈").GetComponent<Button>().interactable&&Time.realtimeSinceStartup<end)yield return null;yield return null;Check(Panel.Find("已接收")||Panel.Find("提交反馈").GetComponent<Button>().interactable,"request ends");}
 IEnumerator Start(){var suite=Suite();while(true){bool next;try{next=suite.MoveNext();}catch(Exception e){Debug.LogError("FEEDBACK HTTP FAIL "+e);EditorApplication.Exit(1);yield break;}if(!next)break;yield return suite.Current;}Debug.Log("FEEDBACK HTTP PASS assertions="+checks);EditorApplication.Exit(0);}
 IEnumerator Suite(){
  Check(ProfileSettingsPanel.ValidFeedback("😀\n问题\t描述",5),"unicode multiline allowed");Check(!ProfileSettingsPanel.ValidFeedback("\ud800",0),"isolated surrogate rejected");Check(!ProfileSettingsPanel.ValidFeedback("x\u0001",0),"control rejected");Check(!ProfileSettingsPanel.ValidFeedback("内容",6),"category rejected");
  typeof(ServiceEndpoint).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);typeof(ServiceEndpoint).GetField("origin",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,"http://127.0.0.1:18797");
  var r=new UnityWebRequest("http://127.0.0.1:18797/dev/login","POST");r.downloadHandler=new DownloadHandlerBuffer();r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"acknowledge_test_mode\":true,\"policy_version\":\"local-test-v1\"}"));r.SetRequestHeader("Content-Type","application/json");yield return r.SendWebRequest();Check(r.responseCode==200,"login");var session=JsonUtility.FromJson<DevelopmentSession.Data>(r.downloadHandler.text);r.Dispose();DevelopmentSession.Accept(session);var client=ProfileSettingsClient.Bind(session.token);
  ProfileSettingsPanel.Open(this,client,_=>{});yield return null;Click("Viewport/Rows/问题反馈");yield return null;Click("提交反馈");yield return null;Check(Panel.Find("Feedback status").GetComponent<Text>().text.Contains("1至500"),"empty rejected");
  var input=Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>();input.text=new string('文',501);Click("提交反馈");yield return null;Check(Panel.Find("Feedback status").GetComponent<Text>().text.Contains("1至500"),"limit rejected");Check(ProfileSettingsPanel.FeedbackLength("😀字")==2,"unicode count");
  input=Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>();input.text="Bearer not-a-real-token";Click("提交反馈");yield return null;Check(Panel.Find("Feedback status").GetComponent<Text>().text.Contains("凭证"),"credential blocked");
  input=Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>();input.text="QA测试反馈：设置页面滚动测试。";Click("返回设置");yield return null;Click("Viewport/Rows/问题反馈");yield return null;input=Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>();Check(input.text.StartsWith("QA测试"),"draft preserved within panel");Capture("feedback-form");
  Click("提交反馈");yield return Wait();Check(Panel.Find("Feedback status").GetComponent<Text>().text.Contains("未确认"),"lost receipt failure");input=Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>();Check(input.text.StartsWith("QA测试"),"failed draft retained");Check(!input.interactable,"unconfirmed draft locked");Click("返回设置");yield return null;Click("Viewport/Rows/问题反馈");yield return null;Check(!Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>().interactable,"reopen pending remains locked");
  var flags=BindingFlags.NonPublic|BindingFlags.Instance;var panel=FindObjectOfType<ProfileSettingsPanel>();string key=(string)typeof(ProfileSettingsPanel).GetField("feedbackKey",flags).GetValue(panel);Click("提交反馈");yield return Wait();Check(Panel.Find("已接收")!=null,"real saved receipt");Check(key==(string)typeof(ProfileSettingsPanel).GetField("feedbackKey",flags).GetValue(panel),"same retry key");Check(Panel.Find("Feedback viewport/Feedback rows/Feedback input").GetComponent<InputField>().text=="","success clears private draft");Check(!Panel.Find("已接收").GetComponent<Button>().interactable,"success no duplicate submit");Capture("feedback-received");
 }
 void Capture(string name){var canvas=FindObjectOfType<ProfileSettingsPanel>().GetComponent<Canvas>();var camera=new GameObject("Feedback camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;var rt=new RenderTexture(Screen.width,Screen.height,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../"+name+".png"),png.EncodeToPNG());RenderTexture.active=prior;canvas.renderMode=RenderMode.ScreenSpaceOverlay;camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(png);Destroy(camera.gameObject);}
}
