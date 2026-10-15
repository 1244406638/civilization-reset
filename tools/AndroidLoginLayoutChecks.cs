using System;
using System.Reflection;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class AndroidLoginLayoutChecks {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static void Capture(Camera camera,RenderTexture target,string name){Canvas.ForceUpdateCanvases();camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();Directory.CreateDirectory("../android-login-qa");File.WriteAllBytes("../android-login-qa/"+name+".png",image.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);}
 public static void Run(){
  try {
   foreach(float dpi in new[]{0f,160f,480f,640f,1000f}){float density=MobileLayout.DensityFor(1272,dpi,true);Check(1272/density>=359.9f,"Phone logical height clipped");Check(density>=1,"Invalid density");}
   Check(MobileLayout.DensityFor(1272,640,false)==1,"Desktop density changed");
   Check(Mathf.Abs(MobileLayout.DensityFor(1272,0,true)-1272f/390)<.001f,"Unknown DPI lacks fallback");
   foreach(var size in new[]{new Vector2(844,390),new Vector2(640,360),new Vector2(960,432)}){
    var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=size.y/2;camera.backgroundColor=new Color(.03f,.1f,.2f);camera.clearFlags=CameraClearFlags.SolidColor;
    var target=new RenderTexture((int)size.x,(int)size.y,24);camera.targetTexture=target;
    var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;Canvas.ForceUpdateCanvases();
    var go=new GameObject("Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));go.transform.SetParent(root.transform,false);((RectTransform)go.transform).sizeDelta=size;
    var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
    var page=go.GetComponent<LoginPage>();page.Prepare();var account=go.AddComponent<DesktopLoginPage>();typeof(DesktopLoginPage).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(account,null);
    Action layout=()=>page.LayoutForSize(true,size.x,size.y,Vector2.zero,1);
    layout();Capture(camera,target,"login-"+(int)size.x);var button=go.transform.Find("Compact login/LoginButton").GetComponent<Button>();button.onClick.Invoke();Check(!account.IsOpen,"Consent bypass");
    go.transform.Find("Compact login/ConsentCheckbox").GetComponent<Button>().onClick.Invoke();button.onClick.Invoke();layout();
    Capture(camera,target,"account-"+(int)size.x);var overlay=go.transform.Find("Account overlay");Check(account.IsOpen&&overlay.localScale==Vector3.one,"Account hidden after compact layout");
    Check(overlay.GetSiblingIndex()==go.transform.childCount-1,"Account behind login");Check(!button.interactable,"Background enabled");
    var panel=overlay.Find("Desktop account");Check(panel.localScale.x>0,"Panel invisible");Check(panel.Find("Username").GetComponent<InputField>().interactable,"Input disabled");
    panel.Find("Switch").GetComponent<Button>().onClick.Invoke();Check(panel.Find("Invite")==null,"Unexpected invitation input");Check(panel.Find("Title").GetComponent<Text>().text=="注册账号","Registration missing");
    page.LayoutForSize(false,1920,1080,Vector2.zero,1);layout();Check(account.IsOpen&&overlay.localScale==Vector3.one,"Resize hid modal");
    panel.Find("Close").GetComponent<Button>().onClick.Invoke();layout();Check(!account.IsOpen,"Close failed");
    go.transform.Find("Compact login/LoginButton").GetComponent<Button>().onClick.Invoke();layout();Check(account.IsOpen,"Reopen failed");
    UnityEngine.Object.DestroyImmediate(root);camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(cameraObject);
   }
   Debug.Log("ANDROID LOGIN LAYOUT PASS: consent, button dispatch, modal visibility, layering, input, registration, close/reopen, resize; 3 landscape sizes");
   UnityEditor.EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);UnityEditor.EditorApplication.Exit(1);}
 }
}
