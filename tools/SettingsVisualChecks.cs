using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Synthetic UI fixtures only. Never contacts a service or changes a real account.
[InitializeOnLoad] public static class SettingsVisualChecks {
 static SettingsVisualChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("SettingsVisualChecks",false)){SessionState.SetBool("SettingsVisualChecks",false);new GameObject("Settings visual QA").AddComponent<SettingsVisualRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");SessionState.SetBool("SettingsVisualChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class SettingsVisualRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 IEnumerator Start(){var suite=Suite();while(true){bool more;try{more=suite.MoveNext();}catch(Exception e){Debug.LogError("SETTINGS VISUAL FAIL "+e);EditorApplication.Exit(1);yield break;}if(!more)break;yield return suite.Current;}Debug.Log("SETTINGS VISUAL PASS: 28 synthetic captures, literal text and scroll/touch checks");EditorApplication.Exit(0);}
 IEnumerator Suite(){
  foreach(int width in new[]{1280,640})foreach(bool large in new[]{false,true}){
   var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{width,width*9/16});Destroy(helper.gameObject);yield return new WaitForSecondsRealtime(.3f);
   SettingsRuntime.LargeText=large;
   foreach(string state in new[]{"top","bottom","policy","policy-failed","feedback","feedback-pending","feedback-received"}){
    var client=new GameObject("Synthetic settings owner").AddComponent<ProfileSettingsClient>();client.enabled=false;typeof(ProfileSettingsClient).GetProperty("Sync").SetValue(client,new ProfileSettingsSync(new Dictionary<string,object>()));
    ProfileSettingsPanel.Open(this,client,_=>{},()=>true);var panel=FindObjectOfType<ProfileSettingsPanel>();
    if(state=="bottom")panel.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition=0;
    if(state.StartsWith("policy")){Set(panel,"policyOpen",true);Set(panel,"policyVersion","fixture-test");Set(panel,"policyText",state=="policy-failed"?"加载失败，请检查网络后重新加载。":string.Join("\n",new string[20]).Replace("\n","协议测试正文 <b>仅按文字显示</b>，不属于正式政策。\n"));Call(panel,"DrawPolicy");}
    if(state.StartsWith("feedback")){Set(panel,"feedbackOpen",true);Set(panel,"feedbackDraft","操作后页面没有更新，希望核查。仅测试数据。");Set(panel,"feedbackPending",state=="feedback-pending");Set(panel,"feedbackSent",state=="feedback-received");Set(panel,"feedbackStatus",state=="feedback-received"?"已收到问题反馈。\n查询编号：fixture-12345":state=="feedback-pending"?"提交结果尚未确认，请重试同一次提交。":"请描述问题，不要填写密码或令牌。");Call(panel,"DrawFeedback");}
    yield return null;Canvas.ForceUpdateCanvases();
    foreach(var text in panel.GetComponentsInChildren<Text>())if(text.supportRichText)throw new Exception("Rich text unexpectedly enabled: "+text.name);
    foreach(var button in panel.GetComponentsInChildren<Button>())if(button.GetComponent<RectTransform>().rect.height<44)throw new Exception("Small touch target");
    yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../ui-settings-"+width+"-"+large+"-"+state+".png");yield return new WaitForSecondsRealtime(.15f);
    Destroy(panel.gameObject);Destroy(client.gameObject);yield return null;
   }
  }SettingsRuntime.LargeText=false;
 }
 static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,F).SetValue(obj,value);
 static void Call(object obj,string method)=>obj.GetType().GetMethod(method,F).Invoke(obj,null);
}
