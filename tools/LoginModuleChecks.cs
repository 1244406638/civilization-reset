using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class LoginModuleChecks {
    static void Check(bool v,string m){if(!v)throw new Exception(m);}
    public static void Run(){LoginReaderChecks.Run();
        foreach(int width in new[]{1920,640,390}){
            int height=width==1920?1080:width==640?360:844;
            var co=new GameObject("Camera",typeof(Camera));var camera=co.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=height/2f;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;
            for(int state=0;state<10;state++){
                var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=10;
                var go=new GameObject("Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));go.transform.SetParent(root.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
                var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI02";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.GetComponent<LoginPage>();page.Prepare();page.SetConsentDisplay(state==1||state==3||state==7);page.TestHint("开发测试，非正式协议");
                if(state==2){page.RequireConsent();Check(go.transform.Find("ConsentCheckbox").GetComponentInChildren<Image>().sprite.texture.name=="checkbox_attention","Consent attention missing");}
                if(state==0){page.Handle("Toolbar_settings");page.Handle("PolicyRetry");Check(page.ReduceMotion,"Login motion setting missing");page.Handle("PolicyBack");page.Handle("Toolbar_notice");page.Handle("PolicyClose");Check(!page.PolicyVisible,"Notice failed to return");var button=go.transform.Find("LoginButton").GetComponentInChildren<Button>();var feedback=button.GetComponent<BootPressFeedback>();var label=go.transform.Find("LoginLabel").GetComponentInChildren<Text>().rectTransform;var pos=label.anchoredPosition;var pointer=new UnityEngine.EventSystems.PointerEventData(null);feedback.OnPointerDown(pointer);Check(label.anchoredPosition==pos+new Vector2(0,-2),"Login label press missing");feedback.OnPointerUp(pointer);Check(label.anchoredPosition==pos,"Login label release missing");}
                if(state==3||state==7){page.SetWaiting(true,success:state==7);foreach(var b in go.transform.Find("LoginButton").GetComponentsInChildren<Button>())Check(!b.interactable,"Busy login enabled");page.Handle("TermsLink");Check(!page.PolicyVisible,"Busy opened document");}
                if(state==4){page.ShowFailure("NETWORK");Check(go.transform.Find("Policy reader/Panel/Retry").GetComponentInChildren<Text>().color==Color.white,"Blue retry button needs white label");}
                if(state==5||state==6)page.TestPolicy(state==5?"测试用户协议":"测试隐私说明",string.Concat(System.Linq.Enumerable.Repeat("测试正文，不是正式协议。\n",60)),"test-v1");
                if(state==8||state==9)page.ShowPolicyStatus("测试用户协议",state==8);
                page.LayoutForSize(width<1000,width,height,Vector2.zero,1);boot.RefreshLayout();if(width==1920){var label=go.transform.Find("LoginLabel").GetComponentInChildren<Text>();Check(label.fontStyle==FontStyle.Normal&&label.GetComponent<BootTextSpacing>().AlignBaseline,"Login baseline/font missing");var hint=go.transform.Find("StatusHint").GetComponentInChildren<Text>();Check(hint.rectTransform.anchoredPosition.x==1155,"Hint off source center");}if(width<1000){var compact=go.transform.Find("Compact login");Check(compact.Find("Login panel").GetComponent<Image>().sprite.texture.name=="panel_celestial","Compact lost original panel");Check(go.transform.Find("Background").localScale!=Vector3.zero,"Compact hides original background");var art=compact.Find("LoginButton/Artwork").GetComponent<Image>();Check(art.preserveAspect&&art.rectTransform.pivot==new Vector2(.5f,.5f),"Compact button aspect/center");Check(compact.GetComponent<RectTransform>().rect.height<=400,"Compact panel stretched");}Canvas.ForceUpdateCanvases();camera.Render();if(state==4&&width==1920){var panel=go.transform.Find("Policy reader/Panel");Check(panel.Find("Network badge").gameObject.activeSelf,"Missing failure icon");Check(!panel.Find("Scrollbar").gameObject.activeSelf,"Short failure shows scrollbar");}var old=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();Directory.CreateDirectory("../ui02-module");File.WriteAllBytes("../ui02-module/"+state+"-"+width+".png",png.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(png);
                if(state==8||state==9){page.Handle("PolicyBack");Check(!page.PolicyVisible,"Policy close failed");}
                if(state==4){page.TestPolicy("测试用户协议","test body","v1");page.Handle("PolicyRetry");Check(go.transform.Find("Policy reader/Panel/Retry").GetComponentInChildren<Text>().text=="重试","Error label leaked into policy retry");page.Handle("PolicyBack");page.ShowFailure("NETWORK");page.ShowFailure("CANCELLED");Check(!page.PolicyVisible,"Cancel left stale error modal");page.ShowFailure("NETWORK");page.Handle("PolicyBack");Check(!page.PolicyVisible,"Error dismiss failed");page.ShowFailure("CANCELLED");Check(!page.PolicyVisible&&!page.IsWaiting,"Cancel blocked");page.ShowFailure("ACCOUNT_RESTRICTED");page.Handle("PolicyRetry");Check(page.PolicyVisible,"Restricted help missing");}
                UnityEngine.Object.DestroyImmediate(root);
            }camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(co);
        }Debug.Log("UI02 MODULE PASS: ten states x three sizes; busy guards, error return/help, cancel, policy close, reader/lifecycle regression");
    }
}
