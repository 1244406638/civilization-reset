using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class BootReferenceChecks
{
 static void Check(bool v,string message){if(!v)throw new Exception(message);}
 public static void Run(){
  var co=new GameObject("Reference camera",typeof(Camera));var camera=co.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540;
  var target=new RenderTexture(1920,1080,24);camera.targetTexture=target;
  for(int stage=0;stage<8;stage++){
   var root=new GameObject("Reference canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
   var go=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("UI01/BootPage"),root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
   Canvas.ForceUpdateCanvases();var boot=go.GetComponent<BootPage>();boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
   var page=go.AddComponent<BootStatusPage>();page.ReduceMotion=true;page.Apply(new BootStatusPage.Snapshot{State=(BootStatusPage.Stage)stage,CanEnter=true,Downloaded=61236838,Total=83886080,MaintenanceMessage="当前服务器正在维护，请稍后再来。"});
   page.LayoutForSize(false,1920,1080,Vector2.zero,1);boot.RefreshLayout();page.TickMotion(1);Canvas.ForceUpdateCanvases();
   var overlay=go.transform.Find("Boot state view");var panel=overlay.Find("Panel").GetComponent<RectTransform>();
   if(stage>=1&&stage<=4){
    Check(panel.anchoredPosition==new Vector2(885,-731),"Update panel anchor");
    Check(overlay.GetComponent<Image>().color.a==0&&!overlay.GetComponent<Image>().raycastTarget,"Update blocks toolbar");
    Check(go.transform.Find("BrandTagline").localScale!=Vector3.zero,"Update lost brand copy");
    Check(!panel.Find("Primary").gameObject.activeSelf&&!panel.Find("Help").gameObject.activeSelf,"Extra update buttons");
    Check(panel.Find("Progress marker").gameObject.activeSelf==(stage!=1),"Unknown progress marker");
   }
   if(stage>=5){
    Check(panel.anchoredPosition==new Vector2(555,-333),"Modal source anchor");
    Check(overlay.GetComponent<Image>().raycastTarget,"Modal click-through");
    Check(panel.Find("Help").GetComponent<RectTransform>().anchoredPosition.x<panel.Find("Primary").GetComponent<RectTransform>().anchoredPosition.x,"Buttons reversed");
    Check(panel.Find("Divider").gameObject.activeSelf&&panel.Find("State icon").gameObject.activeSelf,"Missing modal decoration");
   }
   camera.Render();if(stage>=5){var disc=panel.Find("Icon disc").GetComponent<CanvasRenderer>();Check(disc&&disc.GetMesh().vertexCount>3,"Disc not rendered");}
   var prior=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(1920,1080,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1920,1080),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../ui01-reference-"+stage+".png"),png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);
   if(stage==6){Check(panel.Find("Primary").GetComponentInChildren<Text>().text=="查看公告","Maintenance label");page.ShowMaintenanceNotice();Check(page.Current==BootStatusPage.Stage.Maintenance,"Notice changed permission state");Check(panel.Find("Title").GetComponent<Text>().text=="维护公告","Missing cached notice");panel.Find("Close help").GetComponent<Button>().onClick.Invoke();Check(page.Current==BootStatusPage.Stage.Maintenance,"Notice close unlocked entry");}
   UnityEngine.Object.DestroyImmediate(root);
  }
  camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(co);
  Debug.Log("UI01 REFERENCE PASS: 8 prefab states, source layout, progress truth, modal blocking and cached maintenance notice");
 }
}
