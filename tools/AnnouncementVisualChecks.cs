using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class AnnouncementVisualChecks
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static void Run(){
        string folder=Path.GetFullPath("../announcement-visual");Directory.CreateDirectory(folder);int count=0;
        foreach(string page in new[]{"UI03","UI04"})foreach(int width in new[]{1920,640,390}){
            int height=width==390?844:width*9/16;var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=height/2f;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject(page,typeof(RectTransform),typeof(BootPage));go.transform.SetParent(root.transform,false);var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();var boot=go.GetComponent<BootPage>();boot.ResourceFolder=page;boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var reader=new PolicyReader(go.transform,()=>{},()=>{});var controller=new EntryAnnouncements(boot,reader,()=>true,"返回");
            for(int state=0;state<5;state++){
                if(state<2){var item=new LobbyView.Announcement{announcement_id="long",title=new string('题',80),body=new string('文',7995)+"\n最后一行",version=1};var data=new LobbyView.Announcements{configured=true,unread_count=1,items=new[]{item}};typeof(EntryAnnouncements).GetField("page",Flags).SetValue(controller,data);typeof(EntryAnnouncements).GetMethod("Show",Flags).Invoke(controller,null);Check(reader.Body.text.Contains(item.title)&&reader.Body.text.EndsWith("最后一行"),"Long document truncated");}
                else {reader.Open("公告",state==2?"正在加载公告…":state==3?"公告加载或保存失败，请重试。":"暂无有效公告。","fixture",false);reader.ConfigureStatus("不影响当前角色资料",state!=2,"返回",state==3?"重新加载":"刷新公告",true);}
                reader.Layout(width<1000,width,height,Vector2.zero,1,new Vector2(width,height));Canvas.ForceUpdateCanvases();var heading=reader.Root.Find("Panel/Heading").GetComponent<Text>();Check(heading.preferredHeight<=heading.rectTransform.rect.height+1,"Announcement title overlaps content");Check(!reader.Body.supportRichText,"Rich text enabled");if(page=="UI04")Check(((Image)reader.Root.Find("Panel/Retry").GetComponent<Button>().targetGraphic).sprite.texture.name=="btn_compact_normal","Character announcement action lacks blue reference button");
                foreach(var button in reader.Root.GetComponentsInChildren<Button>()){var area=button.GetComponent<RectTransform>().rect;Check(area.width>=44&&area.height>=44,"Small announcement touch target");}
                if(state<2){Check(reader.Scroll.content.rect.height>reader.Scroll.viewport.rect.height,"Long announcement not scrollable");reader.Scroll.verticalNormalizedPosition=state==0?1:0;Canvas.ForceUpdateCanvases();}
                camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,page+"-"+width+"-"+state+".png"),image.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(image);count++;
            }
            UnityEngine.Object.DestroyImmediate(root);camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraObject);
        }
        Debug.Log("ANNOUNCEMENT VISUAL PASS "+count+" screenshots: long title/body, scroll end, loading, retry, empty, 44px controls");
    }
}
