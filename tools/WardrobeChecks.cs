using System;
using System.Collections;
using System.Reflection;
using CivilizationReset;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class WardrobeChecks {
 static WardrobeChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WardrobeChecks",false)){SessionState.SetBool("WardrobeChecks",false);new GameObject("Wardrobe QA").AddComponent<WardrobeRunner>();}};}
 public static void RunCompact(){SessionState.SetBool("WardrobeCompact",true);Run();}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/ui05-visual-check/"))throw new Exception("Isolated project required");
  if(!WardrobePanel.CanAfford("20","20")||WardrobePanel.CanAfford(null,"20")||WardrobePanel.CanAfford("19","20")||WardrobePanel.CanAfford("20","-1"))throw new Exception("Wallet guard failed");
  string url;if(!ServiceEndpoint.TryCombine("https://api.example.com","/v1/shop/offers?cursor=0&limit=20",out url)||ServiceEndpoint.TryCombine("https://api.example.com","/v1/shop/offers?price=0",out url))throw new Exception("Shop URL invalid");
  var save=WardrobePanel.SaveRequest(new WardrobePanel.Appearance{revision=1,slots=new WardrobePanel.Slots{outfit="local-initial"}},"local-initial");
  if(!save.Contains("\"head\":null")||!save.Contains("\"back\":null")||!save.Contains("\"outfit\":\"local-initial\""))throw new Exception("Empty cosmetic slots must serialize as null");
  Debug.Log("FD21 CLIENT CONTRACT PASS: 9 checks");SessionState.SetBool("WardrobeChecks",true);EditorApplication.isPlaying=true;
 }
}
public sealed class WardrobeRunner:MonoBehaviour {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 IEnumerator Start(){
  bool compact=SessionState.GetBool("WardrobeCompact",false);SessionState.SetBool("WardrobeCompact",false);
  var helper=new GameObject("Size").AddComponent<RoomVisualRunner>();helper.enabled=false;typeof(RoomVisualRunner).GetMethod("Size",F).Invoke(helper,new object[]{compact?640:1280,compact?360:720});Destroy(helper);yield return new WaitForSecondsRealtime(.5f);
  int count=0;foreach(var sex in compact?new[]{"female"}:new[]{"female","male"})foreach(var outfit in compact?new[]{"star-atlas"}:new[]{"star-atlas","bronze-watch","frost-rover"})foreach(var mode in compact?new[]{"待机","石化"}:new[]{"待机","移动","石化"}){
   var p=new GameObject("Wardrobe fixture").AddComponent<WardrobePanel>();var t=typeof(WardrobePanel);t.GetField("owner",F).SetValue(p,this);t.GetField("selection",F).SetValue(p,outfit);t.GetField("mode",F).SetValue(p,mode);t.GetField("frozenFrame",F).SetValue(p,2);t.GetField("status",F).SetValue(p,"仅改变外观；保存用于大厅和下一局，本局外观保持不变。");
   p.appearance=new WardrobePanel.Appearance{player_id="player-demo-0123456789",base_avatar_id="appearance_"+sex+"_01",display_name="星禾",revision=2,slots=new WardrobePanel.Slots{outfit=outfit},entitlements=new[]{"local-initial",outfit}};
   p.shop=new WardrobePanel.Shop{player_id=p.appearance.player_id,scope="development",display_name="星禾",collection_coin="40",items=new[]{new WardrobePanel.Item{item_id="star-atlas",name="星图旅装",slot="outfit",offer_id="demo-star-atlas",offer_version=1,price="20"},new WardrobePanel.Item{item_id="bronze-watch",name="青铜守望",slot="outfit",offer_id="demo-bronze-watch",offer_version=1,price="20"},new WardrobePanel.Item{item_id="frost-rover",name="霜蓝巡游",slot="outfit",offer_id="demo-frost-rover",offer_version=1,price="20"}}};
   yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd21-"+sex+"-"+outfit+"-"+mode+(compact?"-small":"")+".png");yield return new WaitForEndOfFrame();yield return null;Destroy(p.gameObject);yield return null;count++;
  }
  if(compact){Debug.Log("FD21 SMALL CAPTURES: "+count);EditorApplication.Exit(0);yield break;}
  foreach(bool male in new[]{false,true}){var sheet=new GameObject("Shared animation sheet").AddComponent<WardrobeMotionSheet>();sheet.male=male;yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd21-motion-"+(male?"male":"female")+".png");yield return new WaitForEndOfFrame();yield return null;Destroy(sheet.gameObject);yield return null;count++;}
  foreach(var sex in new[]{"female","male"}){
   var root=new GameObject("Lobby QA",typeof(RectTransform),typeof(Canvas));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=200;
   var content=new GameObject("Content",typeof(RectTransform)).GetComponent<RectTransform>();content.SetParent(root.transform,false);content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.sizeDelta=new Vector2(1920,1080);content.localScale=Vector3.one*(Screen.width/1920f);
   var view=new LobbyView(content,Resources.Load<Font>("GameUI/PrototypeChinese"),e=>{});view.Render("装扮验证",1,"本地联调服","appearance_"+sex+"_01","skipped",false);view.SetCostume("star-atlas");yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Application.dataPath+"/../../fd21-lobby-"+sex+".png");yield return new WaitForEndOfFrame();yield return null;view.Dispose();Destroy(root);yield return null;count++;
  }
  Debug.Log("FD21 VISUAL CAPTURES: "+count);EditorApplication.Exit(0);
 }
}
public sealed class WardrobeMotionSheet:MonoBehaviour {
 public bool male;readonly BossAnimation body=new BossAnimation(()=>0);readonly CosmeticArt outfit=new CosmeticArt();
 void OnGUI(){GUI.depth=-1000;GUI.color=new Color(.82f,.89f,.94f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;float width=Screen.width/8f,height=Screen.height/3f;
  for(int row=0;row<3;row++)for(int frame=0;frame<8;frame++){var feet=new Vector2((frame+.5f)*width,(row+1)*height-30);body.DrawFrame(male?"M001":"F001",frame,false,feet,height*.8f);outfit.Draw(new[]{"star-atlas","bronze-watch","frost-rover"}[row],male,frame,false,feet,height*.8f);GUI.Label(new Rect(feet.x-55,feet.y+3,110,24),new[]{"idle","run 1","run 2","attack","hit","interact","hide","eliminated"}[frame]);}
 }
}
