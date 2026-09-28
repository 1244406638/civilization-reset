using System;
using System.IO;
using System.Reflection;
using System.Text;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class LoginReaderChecks
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    public static void Run(){LoginLifecycleChecks.Run();Render(1920,1080,0);Render(640,360,0);Render(844,390,40);Render(390,844,12);Debug.Log("UI02 reader PASS: plain long/short text, per-document position/version, modal and consent, safe compact targets, 4 states x 4 sizes, lifecycle regression");}
    static void Render(int w,int h,int inset){
        var folder=Path.GetFullPath("../ui02-reader");Directory.CreateDirectory(folder);
        var camObj=new GameObject("Camera",typeof(Camera));var cam=camObj.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=h/2f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.095f,.18f);var rt=new RenderTexture(w,h,24);cam.targetTexture=rt;
        for(int state=0;state<4;state++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=10;
            var go=new GameObject("Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.GetComponent<LoginPage>();page.Prepare();page.TestHint("请先阅读并同意协议");
            var reader=(PolicyReader)typeof(LoginPage).GetField("reader",F).GetValue(page);
            Action layout=()=>page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1);
            layout();
            var text=new StringBuilder("<b>普通文本，不执行标记</b>\n");for(int i=0;i<80;i++)text.Append("测试排版 ").Append(i+1).Append("：这是用于验证换行和滚动的测试内容，不是正式协议。\n");
            if(state==1){page.TestPolicy("测试用户协议",text.ToString(),"v1");layout();Canvas.ForceUpdateCanvases();Check(reader.Scroll.content.rect.height>reader.Scroll.viewport.rect.height,"Long body cannot scroll");Check(!reader.Body.supportRichText&&reader.Body.text.StartsWith("<b>"),"Document interpreted as markup");reader.Scroll.verticalNormalizedPosition=.3f;page.Handle("PolicyBack");page.TestPolicy("测试隐私说明",text.ToString(),"v1");layout();Check(Mathf.Abs(reader.Scroll.verticalNormalizedPosition-1)<.02f,"Privacy inherited terms position");page.Handle("PolicyBack");page.TestPolicy("测试用户协议",text.ToString(),"v1");layout();Check(Mathf.Abs(reader.Scroll.verticalNormalizedPosition-.3f)<.02f,"Reading position lost");page.Handle("PolicyBack");page.TestPolicy("测试用户协议",text.ToString(),"v2");layout();Check(Mathf.Abs(reader.Scroll.verticalNormalizedPosition-1)<.02f,"Version retained stale position");reader.Scroll.verticalNormalizedPosition=.4f;page.Handle("PolicyBack");page.TestPolicy("测试用户协议",text.ToString()+"正文变化", "v2");layout();Check(Mathf.Abs(reader.Scroll.verticalNormalizedPosition-1)<.02f,"Changed content retained position");page.Handle("LoginButton");Check(reader.Root.gameObject.activeSelf,"Modal background escaped");}
            if(state==2){page.TestPolicy("测试隐私说明","这是一段短测试说明，不是正式协议。","v1");layout();Check(reader.Scroll.content.rect.height<=reader.Scroll.viewport.rect.height+1,"Short body has excessive scrolling");}
            if(state==3){page.Handle("TermsLink");layout();Check(reader.Root.gameObject.activeSelf&&reader.Body.text.Contains("尚未配置"),"Missing official document invented body");Check(reader.Root.Find("Panel/Retry").gameObject.activeSelf,"Missing document retry absent");page.Handle("PolicyRetry");layout();Check(reader.Root.gameObject.activeSelf,"Retry lost failure modal");}
            if(w<1000){var compact=go.transform.Find("Compact login");Check(compact!=null,"Compact missing");foreach(var b in compact.GetComponentsInChildren<Button>()){var bounds=b.GetComponent<RectTransform>().rect;Check(bounds.width>=44&&bounds.height>=44,"Touch target too small");Check(b.interactable==(state==0),"Modal background controls enabled");}foreach(var t in compact.GetComponentsInChildren<Text>())Check(t.fontSize>=12,"Compact font too small");Check(reader.Body.fontSize>=14,"Body too small");}
            Canvas.ForceUpdateCanvases();cam.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,state+"-"+w+".png"),png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);
            page.Handle("PolicyBack");Check(!reader.Root.gameObject.activeSelf,"Close reader failed");page.LayoutForSize(false,1920,1080,Vector2.zero,1);Check(go.transform.Find("Compact login")==null,"Desktop restoration failed");UnityEngine.Object.DestroyImmediate(root);
        }
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camObj);
    }
}
