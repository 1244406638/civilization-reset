using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.UI;
public static class CharacterCompactChecks
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Set(object o,string key,object value)=>o.GetType().GetField(key,F).SetValue(o,value);
    static object Get(object o,string key)=>o.GetType().GetField(key,F).GetValue(o);
    static void Call(object o,string key,params object[] args)=>o.GetType().GetMethod(key,F).Invoke(o,args);
    public static void Run(){CharacterRecoveryChecks.Run();Render(1920,1080,0);Render(640,360,0);Render(844,390,40);Render(390,844,12);Debug.Log("UI04 compact PASS: 11 desktop states + 11 states x 3 compact sizes, shared input, draft/finish, lock/modal, keyboard viewport, desktop restoration; recovery regression PASS");}
    static void Render(int w,int h,int inset){
        var folder=Path.GetFullPath("../ui04-compact");Directory.CreateDirectory(folder);var camObj=new GameObject("Camera",typeof(Camera));var cam=camObj.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=h/2f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.095f,.18f);var rt=new RenderTexture(w,h,24);cam.targetTexture=rt;
        for(int state=0;state<11;state++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=10;
            var go=new GameObject("UI04",typeof(RectTransform),typeof(BootPage),typeof(CharacterPage));go.transform.SetParent(root.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI04";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.GetComponent<CharacterPage>();Set(page,"account","qa-compact");Set(page,"serverId","local-1");page.Prepare();
            var contextType=typeof(CharacterPage).GetField("context",F).FieldType;Set(page,"context",JsonUtility.FromJson("{\"recovery_version\":1,\"can_create\":true,\"roles\":[]}",contextType));var input=(InputField)Get(page,"input");input.text="角色草稿";
            if(state==1)Set(page,"appearance","appearance_male_01");
            if(state==2)Set(page,"context",JsonUtility.FromJson("{\"recovery_version\":1,\"can_create\":false,\"roles\":[{\"role_id\":\"qa-role\",\"display_name\":\"已有角色\",\"appearance_id\":\"appearance_female_01\",\"level\":1}]}",contextType));
            if(state==3){Set(page,"pending",new CharacterRecovery.Operation{kind="create",name="角色草稿",id="qa"});Set(page,"message","结果待确认，请查询原操作。");}
            if(state==4){Set(page,"authExpired",true);Set(page,"message","登录失效，请返回选服。");}
            if(state==5){Set(page,"busy",true);Set(page,"message","正在提交，请稍候。");}
            if(state==8){input.text="错误!";Call(page,"CompleteInput");Check((bool)Get(page,"nameError"),"Invalid nickname lacks error state");}
            if(state==10){var sprites=(System.Collections.Generic.Dictionary<string,Sprite>)Get(page,"sprites");sprites["portrait_female"]=null;}
            Call(page,"Render");if(state==9)page.Handle("Help");if(state==6)page.Handle("BackToServers");
            float keyboard=state==7?Mathf.Min(180,h/2):0;page.LayoutForSize(w<1000,w-inset*2,h,new Vector2(inset,0),1,keyboard);Canvas.ForceUpdateCanvases();
            if(w==1920){
                Check(go.transform.Find("Compact character")==null,"Desktop fixture rendered compact page");
                if(state==2){Check(go.transform.Find("OutfitRow/Detail value").GetComponent<Text>().text=="初始装扮","Desktop outfit missing");Check(go.transform.Find("OnboardingRow/Detail value").GetComponent<Text>().text=="待完成","Desktop tutorial status missing");}
                if(state==6)Check(go.transform.Find("leave_confirm_right").GetComponentInChildren<Text>(true).color==Color.white,"Dark confirm label");
                var title=go.transform.Find("Title").GetComponentInChildren<Text>(true);Check(title.GetComponent<BootTextSpacing>().AlignBaseline,"Desktop baseline missing");
                cam.Render();var previousTarget=RenderTexture.active;RenderTexture.active=rt;var desktop=new Texture2D(w,h,TextureFormat.RGB24,false);desktop.ReadPixels(new Rect(0,0,w,h),0,0);desktop.Apply();File.WriteAllBytes(Path.Combine(folder,state+"-1920.png"),desktop.EncodeToPNG());RenderTexture.active=previousTarget;UnityEngine.Object.DestroyImmediate(desktop);UnityEngine.Object.DestroyImmediate(root);continue;
            }
            var compact=go.transform.Find("Compact character");Check(compact!=null,"Compact missing");Check(go.GetComponentsInChildren<InputField>(true).Length==1,"Input duplicated");Check(input.GetComponent<Image>().sprite!=null,"Compact nickname artwork missing");Check(input.text==(state==8?"错误!":"角色草稿"),"Layout lost draft");
            foreach(var b in compact.GetComponentsInChildren<Button>()){var bounds=b.GetComponent<RectTransform>().rect;Check(bounds.width>=44&&bounds.height>=44,"Small target "+b.name);if(state==5)Check(!b.interactable,"Busy permitted action");}
            foreach(var t in compact.GetComponentsInChildren<Text>())Check(t.fontSize>=13,"Small font "+t.name);
            if(w>=560&&keyboard==0){var primary=compact.Find("Viewport/Content/PrimaryAction").GetComponent<RectTransform>();var viewport=compact.Find("Viewport").GetComponent<RectTransform>();Check(-primary.anchoredPosition.y+primary.rect.height<=viewport.rect.height,"Create button clipped before scrolling");}
            if(state==3||state==4||state==5||state==6||state==9)Check(!input.interactable,"Locked state edits nickname");
            if(state==6){Check(compact.Find("Leave confirmation/Panel").GetComponent<Image>().sprite!=null,"Compact modal artwork missing");Check(compact.Find("Leave confirmation").gameObject.activeSelf,"Leave modal absent");Check(!compact.Find("Viewport/Content/PrimaryAction").GetComponent<Button>().interactable,"Modal leaks action");}
            if(state==7){var scroll=compact.Find("Viewport").GetComponent<ScrollRect>();Check(Mathf.Abs(scroll.viewport.rect.height-(h-76-keyboard))<1,"Keyboard occlusion not applied");Check(scroll.content.anchoredPosition.y>=119,"Keyboard failed to reveal input");page.Handle("FinishInput");Check(Get(page,"pending")==null,"Finish created operation");}
            if(state==9){Check((bool)Get(page,"informationOpen"),"Help did not open");page.Handle("Appearance_male");Check((string)Get(page,"appearance")=="appearance_female_01","Modal changed appearance");}
            if(state==10){Check(!(bool)Get(page,"portraitReady"),"Missing portrait silently replaced");page.Handle("PrimaryAction");Check(Get(page,"pending")==null&&input.text=="角色草稿","Portrait retry submitted creation");}
            if(state==0){
                foreach(var utility in new[]{"Settings","Notice","Help"}){string savedMessage=(string)Get(page,"message");go.transform.Find("Compact character/"+utility).GetComponent<Button>().onClick.Invoke();Check((bool)Get(page,"informationOpen"),"Small utility unavailable");Check(go.transform.Find("Policy reader/Panel/Return").GetComponent<Button>().interactable,"Utility return disabled");page.Handle("RandomName");Check(input.text=="角色草稿","Utility changed draft");page.Handle("SystemBack");Check((string)Get(page,"message")==savedMessage,"Utility overwrote business message");page.LayoutForSize(true,w-inset*2,h,new Vector2(inset,0),1);}
                input.text="\ud800";Call(page,"CompleteInput");Check((bool)Get(page,"nameError"),"Invalid UTF16 was accepted");input.text="角色草稿";Check(!(bool)Get(page,"nameError"),"Editing retained stale error");
                string original=(string)Get(page,"appearance");Set(page,"foreground",false);page.Handle("Appearance_male");page.Handle("RandomName");Check((string)Get(page,"appearance")==original&&input.text=="角色草稿","Background page accepted form changes");
                Check(!((System.Collections.IEnumerator)typeof(CharacterPage).GetMethod("CreateRole",F).Invoke(page,null)).MoveNext(),"Background page created operation");Set(page,"foreground",true);
                page.enabled=false;page.Handle("Appearance_male");Check((string)Get(page,"appearance")==original,"Disabled page changed appearance");page.enabled=true;
                page.Handle("FinishInput");Check(Get(page,"pending")==null&&CharacterRecovery.GetDraft("qa-compact","local-1").Name=="角色草稿","Finish changed business operation/draft");}
            page.LayoutForSize(true,w-inset*2,h,new Vector2(inset,0),1,keyboard);Canvas.ForceUpdateCanvases();cam.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(Path.Combine(folder,state+"-"+w+".png"),png.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(png);
            page.LayoutForSize(false,1920,1080,Vector2.zero,1);Check(input.transform.parent==go.transform.Find("NameInput")&&input.text==(state==8?"错误!":"角色草稿"),"Desktop input not restored");Check(input.textComponent.fontSize>18,"Desktop input font not restored");Check(go.transform.Find("Compact character")==null,"Compact remained on desktop");UnityEngine.Object.DestroyImmediate(root);
        }
        cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camObj);
    }
}
