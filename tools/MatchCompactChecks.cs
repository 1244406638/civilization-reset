using System;
using System.IO;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class MatchCompactChecks
{
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    public static void Run(){MatchRenderChecks.Run();Render(640,360,0);Render(844,390,40);Render(390,844,12);Debug.Log("UI07 compact PASS: 9 states x 3 sizes, authority/cancel/modal, safe targets, resize restoration; desktop regression PASS");}
    static MatchSeats Seats(long rev,string phase="queued",bool cancel=true)=>new MatchSeats("qa","candidate",rev,phase,50,9,phase=="allocated"?41:phase=="filling"?11:0,cancel);
    static void Render(int w,int h,int inset){
        var folder=Path.GetFullPath("../ui07-compact");Directory.CreateDirectory(folder);var co=new GameObject("Camera",typeof(Camera));var camera=co.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=h/2f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.095f,.18f);var rt=new RenderTexture(w,h,24);camera.targetTexture=rt;
        for(int state=0;state<9;state++){
            var go=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;Canvas.ForceUpdateCanvases();int intents=0;
            var view=new MatchView(go.transform,"长昵称测试不会覆盖状态和操作按钮","appearance_female_01",evt=>intents++);view.SetViewport(true,w-2*inset,h,new Vector2(inset,0));
            if(state>=1&&state<=6)view.Apply(Seats(1));
            if(state==2)view.Apply(Seats(2,"filling"));if(state==3)view.Apply(Seats(2,"allocated",false));
            if(state==4){view.Handle("HelpRequested");view.Apply(Seats(2,"filling"));Check(view.HasModal&&view.Current.Bots==11,"Help blocked update");}
            if(state==5)view.Handle("CancelRequested");
            if(state==6){view.Handle("CancelRequested");view.Handle("CancelConfirmed");view.Handle("CancelConfirmed");Check(intents==1&&!view.CanCancel,"Cancel duplicated");}
            if(state==7)view.ShowRejected("匹配服务尚未开放。\n"+new string('测',2000));
            if(state==8)view.Apply(Seats(1,"queued",false));
            var root=go.transform.Find("Match view");foreach(var b in root.GetComponentsInChildren<Button>()){var rect=b.GetComponent<RectTransform>().rect;Check(rect.width>=44&&rect.height>=44,"Small touch target");var art=b.transform.Find("Artwork").GetComponent<Image>();Check(b.interactable?art.color==Color.white:art.color.r<.6f,"Disabled button artwork stayed bright");Check(b.GetComponentInChildren<Text>().color.r==(b.interactable?1f:.65f),"Button caption state mismatch");}foreach(var text in root.GetComponentsInChildren<Text>())Check(text.fontSize>=16&&!text.supportRichText,"Small/unsafe text");
            Check(root.Find("Character preview").GetComponent<Image>().sprite!=null,"Missing compact character art");
            if(w>=560)Check(root.Find("Wait")!=null,"Wait timer hidden inside scrolling status");
            if(state==0)Check(root.Find("Compact scroll/Content/Population").GetComponent<Text>().text=="— / 50","Unknown count invented");
            if(state==3||state==6||state==8)Check(!root.Find("Cancel").GetComponent<Button>().interactable&&!root.Find("Back").GetComponent<Button>().interactable,"Cannot cancel state still interactive");
            if(view.HasModal){Check(root.Find("Compact modal").GetComponent<Image>().raycastTarget,"Modal raycast missing");Check(!root.Find("Cancel").GetComponent<Button>().interactable&&!root.Find("Help").GetComponent<Button>().interactable,"Modal background enabled");}
            if(state==7){var scroll=root.Find("Compact modal/Modal scroll").GetComponent<ScrollRect>();Check(scroll.content.rect.height>scroll.viewport.rect.height,"Long rejection cannot scroll");}
            Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,state+"-"+w+".png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(png);
            if(state==5){view.Apply(Seats(3,"allocated",false));Check(!view.HasModal&&!view.CanCancel,"Lock retained confirmation");view.Handle("CancelConfirmed");Check(intents==0,"Locked cancellation dispatched");}
            var current=view.Current;view.SetViewport(false,1920,1080,Vector2.zero);Check(root.Find("Compact background")==null&&root.Find("PopulationValue")!=null&&view.Current==current,"Desktop restore lost state");view.SetViewport(true,w-inset*2,h,new Vector2(inset,0));Check(view.Current==current,"Resize mutated authority");view.Dispose();UnityEngine.Object.DestroyImmediate(go);
        }
        camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(co);
    }
}

