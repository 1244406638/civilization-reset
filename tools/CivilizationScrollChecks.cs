using System;
using System.IO;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class CivilizationScrollChecks {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 public static void Run(){
  if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
  var runtime=new GameObject("Bundled QA").AddComponent<CivilizationReset.Content.ContentRuntime>();typeof(CivilizationReset.Content.ContentRuntime).GetField("instance",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).SetValue(null,runtime);
  try{WorldProgressChecks.Run();foreach(bool large in new[]{false,true}){SettingsRuntime.LargeText=large;Render(1920,1080);Render(640,360);}SettingsRuntime.LargeText=false;Debug.Log("CIVILIZATION SCROLL PASS: overview, detail, records, rules, stale/retry, paging, compact controls; standard/large text 38 captures");EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
 static void Render(int width,int height){
  float scale=width/1920f;var rt=new RenderTexture(width,height,24);var camera=new GameObject("Scroll camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.targetTexture=rt;
  var root=new GameObject("Scroll canvas",typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
  var content=new GameObject("Content",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(root.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);content.localScale=Vector3.one*scale;
  string dispatched=null;var view=new LobbyView(content,Resources.Load<Font>("GameUI/PrototypeChinese"),e=>dispatched=e);
  try{
   view.Render("测试",1,"测试世界","appearance_female_01","skipped",false);var data=WorldProgressChecks.Fixture();data.eras[1].threshold=5000;data.eras[1].story_preview="经配置的故事预告";var campaign=data.Campaign("test-world");Check(campaign.stages[1].threshold_known&&campaign.recent_contributions.Length==1,"Detail fields lost");view.SetCampaign(campaign,null);view.Handle("GrowthRequested");
   Action<string> capture=state=>{view.ApplyCompact(scale);Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();File.WriteAllBytes(Application.dataPath+"/../../scroll-"+width+"-"+state+(SettingsRuntime.LargeText?"-large":"")+".png",png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);};
   capture("overview");
   if(width==640){var panel=content.Find("Compact lobby/Compact growth");foreach(var key in new[]{"Title","Stamp","Summary"}){var label=panel.Find(key).GetComponent<Text>();Check(label.preferredHeight<=label.rectTransform.rect.height,key+" text clipped");}var row=panel.Find("Growth viewport/Growth body/Era E000");var name=row.Find("Name").GetComponent<Text>();var state=row.Find("State").GetComponent<Text>();Check(name.rectTransform.anchoredPosition.x+name.rectTransform.rect.width<row.Find("State icon").GetComponent<RectTransform>().anchoredPosition.x,"Era name overlaps state icon");Check(state.preferredHeight<=state.rectTransform.rect.height,"Era state clipped");if(SettingsRuntime.LargeText)Check(state.fontSize>=22,"Large era state ignored");Check(panel.Find("Growth close").GetComponent<RectTransform>().rect.height>=44,"Close touch target");}
   if(width==640){var button=content.Find("Compact lobby/Compact growth/Growth viewport/Growth body/Era E001").GetComponent<Button>();Check(button.GetComponent<RectTransform>().rect.height>=44,"Small era hit target");button.onClick.Invoke();}else content.Find("Lobby modal/Era detail 1").GetComponent<Button>().onClick.Invoke();
   Check(content.Find("Lobby modal/Growth information/Information").GetComponent<Text>().text.Contains("5000"),"Threshold detail missing");capture("detail");if(width==640){var label=content.Find("Compact lobby/Compact growth/Growth viewport/Growth body/Info").GetComponent<Text>();Check(label.alignment==TextAnchor.UpperLeft&&label.rectTransform.rect.height>=label.preferredHeight,"Compact detail text invisible/clipped");if(SettingsRuntime.LargeText)Check(label.fontSize>=22,"Large detail text ignored");var sc=label.GetComponentInParent<ScrollRect>();Canvas.ForceUpdateCanvases();sc.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();Check(Mathf.Abs(sc.verticalNormalizedPosition)<.01f,"Detail cannot scroll to bottom");capture("detail-bottom");}
   view.Handle("GrowthRequested");content.Find("Lobby modal/Growth records").GetComponent<Button>().onClick.Invoke();Check(content.Find("Lobby modal/Growth information/Information").GetComponent<Text>().text.Contains("3 点"),"Contribution record missing");capture("records");
   view.Handle("GrowthRequested");content.Find("Lobby modal/Growth rules").GetComponent<Button>().onClick.Invoke();capture("rules");
   view.Handle("GrowthRequested");view.CampaignFailed("模拟离线");capture("stale");content.Find("Lobby modal/Progress retry").GetComponent<Button>().onClick.Invoke();Check(dispatched=="CampaignRetryRequested","Retry not dispatched");Check(content.Find("Lobby modal/GrowthSubtitle").GetComponent<Text>().text.Contains("旧数据"),"Stale marker lost");
   view.SetCampaign(campaign,null);content.Find("Lobby modal/Era page").GetComponent<Button>().onClick.Invoke();capture("page2");content.Find("Lobby modal/Era previous").GetComponent<Button>().onClick.Invoke();Check(content.Find("Lobby modal/EraTitle0").GetComponent<Text>().text=="开天","Previous page wrong");
   campaign.data_scope="development";campaign.current=0;campaign.recent_contribution=0;campaign.recent_contributions=new WorldProgress.Contribution[0];campaign.target=0;campaign.release_state="configuration_required";view.SetCampaign(campaign,null);capture("development");Check(!content.Find("Lobby modal/World progress"),"Unknown threshold has fake progress");
   campaign.release_state="complete";view.SetCampaign(campaign,null);capture("complete");Check(content.Find("Lobby modal/GrowthSubtitle").GetComponent<Text>().text.Contains("全部已开放"),"Complete world says missing threshold");
   view.SetCampaign(null,"模拟服务不可用");capture("unavailable");Check(!content.Find("Lobby modal/EraPlaque0").gameObject.activeSelf,"Failure shows invented era rows");
  }finally{view.Dispose();UnityEngine.Object.DestroyImmediate(root);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
 }
}
