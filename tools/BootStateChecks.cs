using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class BootStateChecks
{
    static void Check(bool v,string m){if(!v)throw new Exception(m);}
    public static void Run(){Check(BootStatusPage.FormatBytes(1048576)=="1.0 MB","Byte format");var preview=ScriptableObject.CreateInstance<CivilizationReset.Editor.BootViewPreview>();UnityEngine.Object.DestroyImmediate(preview);Render(1920,1080,0);Render(640,360,0);Render(390,844,12);Render(2340,1080,48);Render(2400,1080,48);Debug.Log("UI01 PASS: 10 states x 5 sizes, unknown/clamped progress, copy isolation, entry/action locks, retry delay, modal help and compact targets");}
    static void Render(int w,int h,int inset){
        var folder=Path.GetFullPath("../ui01-states");Directory.CreateDirectory(folder);var co=new GameObject("Camera",typeof(Camera));var camera=co.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=h/2f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.08f,.15f);var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        for(int stage=0;stage<10;stage++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("Boot",typeof(RectTransform),typeof(BootPage));go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
            go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.AddComponent<BootStatusPage>();page.Prepare();int calls=0;string action=null;page.Requested=e=>{calls++;action=e;};
            var snapshot=new BootStatusPage.Snapshot{State=(BootStatusPage.Stage)stage,CanEnter=true,Downloaded=73,Total=100,MaintenanceMessage="服务器正在维护。\n"+new string('测',2000)};page.Apply(snapshot);snapshot.State=BootStatusPage.Stage.Ready;Check(page.Current==(BootStatusPage.Stage)stage,"Mutable snapshot leaked");
            if(stage==0){page.Handle("EnterButton");page.Handle("EnterButton");Check(calls==1&&action=="EnterRequested","Entry issued twice");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Ready,CanEnter=false});page.Handle("EnterButton");Check(calls==1,"Entry ignored permission");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Ready,CanEnter=true});}
            else {page.Handle("EnterButton");Check(calls==0,"Blocked stage entered login");}
            if(stage==2){page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=15});Check(!page.Progress.HasValue,"Unknown total fakes percentage");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=15,Total=0});Check(!page.Progress.HasValue,"Zero total fakes percentage");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=150,Total=100});Check(page.Progress==1,"Progress not clamped");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=73,Total=100});}
            if(stage==5){page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Offline,RetryAfterMs=10000});page.Handle("Primary");Check(calls==0,"Retry ignored cooldown");typeof(BootStatusPage).GetField("retryAt",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(page,Time.realtimeSinceStartup-1);page.Handle("Primary");page.Handle("Primary");Check(calls==1&&action=="RetryRequested","Retry lock/event invalid");page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Offline});}
            if(stage>=6&&stage<=7){page.Handle("Primary");page.Handle("Primary");Check(calls==1&&action==(stage==6?"AnnouncementsRequested":"PlatformUpdateRequested"),"Wrong blocked action");page.Apply(new BootStatusPage.Snapshot{State=(BootStatusPage.Stage)stage,MaintenanceMessage="服务器正在维护。\n"+new string('测',2000)});}
            var preservedStage=(BootStatusPage.Stage)stage;int pendingBefore=calls;
            page.Apply(new BootStatusPage.Snapshot{State=preservedStage,CanEnter=true,RequestPending=true});page.Handle("Primary");Check(calls==pendingBefore,"Pending request allowed duplicate action");
            page.Apply(new BootStatusPage.Snapshot{State=preservedStage,CanEnter=true,Downloaded=73,Total=100,MaintenanceMessage="服务器正在维护。\n"+new string('测',2000)});
            var fillImage=go.transform.Find("Boot state view/Panel/Progress track/Progress fill").GetComponent<Image>();Check(fillImage.sprite&&fillImage.type==Image.Type.Filled,"Progress art is not clipped Filled");
            page.Apply(new BootStatusPage.Snapshot{State=preservedStage,CanEnter=true,Version="dev-test",Downloaded=73,Total=100,MaintenanceMessage="维护说明"+new string('测',2000)});Check(go.transform.Find("Boot state view/Client version").GetComponent<Text>().text=="版本 dev-test","Version not bound");
            if(stage==2){
                page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=10,Total=100});page.TickMotion(1);
                page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=90,Total=100});page.TickMotion(.075f);
                Check(fillImage.fillAmount>.1f&&fillImage.fillAmount<.9f,"Progress did not interpolate");
                page.Apply(new BootStatusPage.Snapshot{State=BootStatusPage.Stage.Downloading,Downloaded=20,Total=100});page.TickMotion(0);Check(fillImage.fillAmount<=.2f,"Progress exceeded regressed truth");
                page.ReduceMotion=true;page.TickMotion(0);Check(Mathf.Approximately(fillImage.fillAmount,.2f),"Reduced motion progress");page.ReduceMotion=false;
            }
            var press=go.transform.Find("Boot state view/Panel/Help").GetComponent<BootPressFeedback>();var label=press.GetComponentInChildren<Text>().rectTransform;var original=label.anchoredPosition;
            var ev=new UnityEngine.EventSystems.PointerEventData(null);press.OnPointerDown(ev);Check(label.anchoredPosition==original+new Vector2(0,-2),"Pressed offset");press.OnPointerUp(ev);Check(label.anchoredPosition==original,"Release offset");press.OnPointerDown(ev);press.gameObject.SetActive(false);typeof(BootPressFeedback).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(press,null);Check(label.anchoredPosition==original,"Disable offset");press.gameObject.SetActive(true);
            int before=calls;page.Handle("Help");page.Handle("Primary");Check(calls==before,"Help allowed background action");go.transform.Find("Boot state view/Panel/Close help").GetComponent<Button>().onClick.Invoke();
            page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);Canvas.ForceUpdateCanvases();
            if(stage==1){typeof(BootPage).GetMethod("Open",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(go.GetComponent<BootPage>(),new object[]{"Footer_agreement"});page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);Check(go.transform.GetChild(go.transform.childCount-1).name=="Modal"&&go.transform.Find("Modal").localScale==Vector3.one,"Policy modal hidden by bootstrap overlay");UnityEngine.Object.DestroyImmediate(go.transform.Find("Modal").gameObject);}
            var panel=go.transform.Find("Boot state view/Panel").GetComponent<RectTransform>();Check(panel.anchoredPosition.x>=inset&&panel.anchoredPosition.x+panel.rect.width<=w-inset&&-panel.anchoredPosition.y>=0&&-panel.anchoredPosition.y+panel.rect.height<=h,"Panel outside safe bounds");
            if(w<1000){Check(panel.rect.height<=360,"Compact panel stretched with screen");Check(Mathf.Abs(-panel.anchoredPosition.y-(h-panel.rect.height)/2)<.1f,"Compact panel not centered");foreach(var b in go.transform.Find("Boot state view").GetComponentsInChildren<Button>()){var bounds=b.GetComponent<RectTransform>().rect;Check(bounds.width>=44&&bounds.height>=44,"Compact touch too small");}foreach(var t in go.transform.Find("Boot state view").GetComponentsInChildren<Text>())Check(t.fontSize>=16&&!t.supportRichText,"Unsafe/small text");}
            if(stage==1||stage==2){
                page.Apply(new BootStatusPage.Snapshot{State=(BootStatusPage.Stage)stage,Downloaded=15});
                page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);
                var animate=typeof(BootStatusPage).GetMethod("AnimateProgress",BindingFlags.Instance|BindingFlags.NonPublic);
                var band=go.transform.Find("Boot state view/Panel/Progress track/Indeterminate light").GetComponent<RectTransform>();
                animate.Invoke(page,new object[]{.2f});var first=band.anchoredPosition;animate.Invoke(page,new object[]{.8f});
                Check(band.gameObject.activeSelf&&band.anchoredPosition!=first&&!page.Progress.HasValue,"indeterminate motion invented progress or did not move");
                page.ReduceMotion=true;animate.Invoke(page,new object[]{.2f});first=band.anchoredPosition;animate.Invoke(page,new object[]{.8f});Check(first==band.anchoredPosition,"Reduced motion still animates");page.ReduceMotion=false;
                page.Handle("EnterButton");Check(calls==before,"indeterminate enabled entry");
                page.Handle("Help");animate.Invoke(page,new object[]{1f});Check(!band.gameObject.activeSelf,"help leaked animated progress");
                go.transform.Find("Boot state view/Panel/Close help").GetComponent<Button>().onClick.Invoke();
                page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);animate.Invoke(page,new object[]{.8f});Canvas.ForceUpdateCanvases();
            }
            if(stage==6){var scroll=go.transform.Find("Boot state view/Panel/Viewport").GetComponent<ScrollRect>();Check(scroll.content.rect.height>scroll.viewport.rect.height,"Long maintenance cannot scroll");scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();var pos=scroll.content.anchoredPosition;page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);Check(scroll.content.anchoredPosition==pos,"Layout resets user scroll");scroll.verticalNormalizedPosition=1;}
            go.GetComponent<BootPage>().RefreshLayout();page.TickMotion(1);Check(go.GetComponent<CanvasGroup>().alpha==1,"Fade not finished");camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,stage+"-"+w+".png"),png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);UnityEngine.Object.DestroyImmediate(root);
        }
        camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(co);
    }
}
