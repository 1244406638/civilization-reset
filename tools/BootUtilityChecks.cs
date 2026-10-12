using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class BootUtilityChecks
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run(){foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,360),new Vector2Int(390,844)})Render(size.x,size.y);Debug.Log("UI01 UTILITY PASS: 4 utilities x 3 sizes, help navigation, modal isolation, motion toggle, scroll and return");}
    static void Render(int w,int h){
        var co=new GameObject("Utility camera",typeof(Camera));var camera=co.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=h/2f;
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
        var go=new GameObject("Boot",typeof(RectTransform),typeof(BootPage));go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
        var boot=go.GetComponent<BootPage>();boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var status=go.AddComponent<BootStatusPage>();status.Prepare();status.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Ready,CanEnter=true});int entries=0;status.Requested=_=>entries++;
        var open=typeof(BootPage).GetMethod("Open",BindingFlags.NonPublic|BindingFlags.Instance);
        foreach(var id in new[]{"Toolbar_settings","Toolbar_notice","Footer_agreement","Footer_privacy"}){
            status.Handle("Help");status.LayoutForSize(w<1000,w,h,Vector2.zero,1);
            go.transform.Find("Boot state view/Panel/Utility "+id).GetComponent<Button>().onClick.Invoke();boot.RefreshLayout();Canvas.ForceUpdateCanvases();
            var modal=go.transform.Find("Modal");Check(modal&&modal.GetComponent<Image>().raycastTarget,"Utility not blocking");
            open.Invoke(boot,new object[]{"EnterButton"});open.Invoke(boot,new object[]{"Footer_privacy"});Check(entries==0&&go.transform.Find("Modal")==modal,"Modal allowed navigation");
            var panel=modal.Find("Dialog").GetComponent<RectTransform>();Check(panel.rect.width*panel.localScale.x<=w&&panel.rect.height*panel.localScale.y<=h,"Utility exceeds screen "+w+"x"+h+" rect="+panel.rect+" scale="+panel.localScale+" screen="+Screen.width+"x"+Screen.height+" safe="+Screen.safeArea);
            var close=panel.Find("Close").GetComponent<Button>();Check(close.GetComponent<RectTransform>().rect.height>=44,"Close target");Check(close.GetComponentInChildren<Image>().rectTransform.rect.height>=44,"Close artwork collapsed");Check(panel.Find("Close/Art").GetComponent<RectTransform>().rect.height>=44,"Button art height");Check(panel.Find("Close/Art").GetComponent<RectTransform>().pivot==new Vector2(.5f,.5f),"Button art not centered");
            var body=panel.Find("Viewport/Body").GetComponent<Text>();Check(!body.supportRichText&&body.fontStyle==FontStyle.Normal,"Unsafe utility text");
            if(id=="Toolbar_settings"){var toggle=panel.Find("Reduce motion").GetComponent<Button>();toggle.onClick.Invoke();Check(status.ReduceMotion,"Motion setting no effect");toggle.onClick.Invoke();Check(!status.ReduceMotion,"Motion setting cannot restore");}
            if(id=="Footer_privacy"){body.text=new string('测',2000);boot.RefreshLayout();Canvas.ForceUpdateCanvases();var scroll=panel.Find("Viewport").GetComponent<ScrollRect>();Check(scroll.content.rect.height>scroll.viewport.rect.height,"Long policy cannot scroll: content="+scroll.content.rect+" viewport="+scroll.viewport.rect+" preferred="+body.preferredHeight);scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();var pos=scroll.content.anchoredPosition;boot.RefreshLayout();Check(scroll.content.anchoredPosition==pos,"Utility layout resets scroll");}
            status.TickMotion(1);camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.GetFullPath("../ui01-utility-"+id+"-"+w+".png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(png);
            close.onClick.Invoke();Check(!go.transform.Find("Modal"),"Utility did not close");go.transform.Find("Boot state view/Panel/Close help").GetComponent<Button>().onClick.Invoke();Check(status.Current==BootStatusPage.Stage.Ready,"Utility changed bootstrap state");
        }
        UnityEngine.Object.DestroyImmediate(root);camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(co);
    }
}
