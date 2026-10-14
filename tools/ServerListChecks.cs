using System;
using System.IO;
using System.Reflection;
using CivilizationReset;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ServerListChecks
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    private static void Set(object value,string key,object data){value.GetType().GetField(key,Flags).SetValue(value,data);}
    private static object Get(object value,string key)=>value.GetType().GetField(key,Flags).GetValue(value);
    private static object Call(object value,string key,params object[] args)=>value.GetType().GetMethod(key,Flags).Invoke(value,args);
    private static ServerSelectPage.Entry Entry(string id,string status="normal")=>new ServerSelectPage.Entry{id=id,name="测试服务器",status=status};
    public static void Run()
    {
        CheckSelection();CheckFd04();Render(1920,1080,0);Render(640,360,0);Render(844,390,40);Render(390,844,0);
        Debug.Log("UI03 list checks PASS: catalog, virtual scroll, modal/help, error retention, lifecycle, 8 states x 4 sizes");
    }
    private static void CheckSelection()
    {
        var model=new ServerListCatalog();Require(!model.Apply(null),"Null list accepted");Require(!model.Apply(new[]{Entry("duplicate"),Entry("duplicate")}),"Duplicate IDs accepted");Require(!model.Apply(new[]{Entry("")}),"Empty ID accepted");
        var input=new[]{Entry("local-1"),Entry("maintenance","maintenance")};Require(model.Apply(input)&&model.Selected=="local-1","Initial usable selection missing");input[0].status="maintenance";Require(ServerListCatalog.CanEnter(model.Current),"Input mutation leaked into catalog");
        model.Apply(new[]{Entry("local-1","maintenance"),Entry("other")});Require(model.Selected=="local-1"&&!ServerListCatalog.CanEnter(model.Current)&&model.Notice!="","Refresh silently changed unavailable selection");
        model.Apply(new[]{Entry("other")});Require(model.Selected==null&&model.Notice!="","Removed server not explained");
        model.Apply(new[]{Entry("local-1"),Entry("other")});Require(model.Selected==null,"Refresh auto-switched server");
        model.ChangeTab("all");Require(model.Selected=="local-1","Tab fallback missing");Require(!model.Select("absent"),"Nonexistent selection accepted");
        model.ChangeTab("recent");Require(model.Selected==null,"Unavailable recent history retained selection");
        foreach(var status in new[]{"api-only","open","full","coming_soon","maintenance","not_open","queue",null,"future"})Require(!ServerListCatalog.CanEnter(Entry("local-1",status)),"Status granted unimplemented admission");
    }
    private static void CheckFd04(){
        var model=new ServerListCatalog();var recent=Entry("recent","busy");recent.recent=true;recent.world_id="world";var recommended=Entry("recommended","normal");recommended.recommended=true;recommended.world_id="world";
        Require(model.Apply(new[]{recommended,recent})&&model.Selected=="recent","Recent priority missing");
        model.ChangeTab("recommended");Require(model.Selected=="recommended"&&model.Visible("recommended").Length==1,"Recommended filtering missing");
        model.ChangeTab("recent");Require(model.Selected=="recent"&&model.Visible("recent").Length==1,"Recent filtering missing");
        recent.compatible=false;Require(!ServerListCatalog.CanEnter(recent),"Old build entered");
        model=new ServerListCatalog();Require(model.Apply(new[]{recent,recommended})&&model.Selected=="recommended","Unavailable recent didn't choose recommendation");
    }
    private static void Render(int width,int height,int inset)
    {
        string folder=Path.GetFullPath("../ui03-list");Directory.CreateDirectory(folder);
        var cameraObject=new GameObject("Camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=height/2f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.095f,.18f,1);var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;
        var eventsObject=new GameObject("Event system",typeof(EventSystem));var eventSystem=eventsObject.GetComponent<EventSystem>();typeof(EventSystem).GetMethod("OnEnable",Flags).Invoke(eventSystem,null);EventSystem.current=eventSystem;
        for(int state=0;state<8;state++){
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("UI03",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));go.transform.SetParent(root.transform,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();
            var boot=go.GetComponent<BootPage>();boot.ResourceFolder="UI03";boot.Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);var page=go.GetComponent<ServerSelectPage>();page.Prepare();
            DevelopmentIdentity.AccountId="qa-server-account";Set(page,"account","qa-server-account");Set(page,"token","qa-not-a-token");Set(page,"listReady",true);Set(page,"listLoadedAt",Time.realtimeSinceStartup);Set(page,"message","");
            var catalog=(ServerListCatalog)Get(page,"catalog");var data=new ServerSelectPage.Entry[1000];for(int i=0;i<data.Length;i++)data[i]=Entry(i==0?"local-1":"fixture-"+i,i%3==0?"maintenance":"unknown");data[0].status="normal";data[1].name="长名称测试不应覆盖状态或无限缩小文字";data[1].world_id="长世界名称用于验证不覆盖右侧说明";catalog.Apply(data);
            if(state==0){data[0].world_id="development-main";data[0].recommended=true;data[0].recent=true;data[0].status="normal";catalog.Apply(data);}
            if(state==0){string chosen=catalog.Selected;page.Handle("Settings");var info=(PolicyReader)Get(page,"information");
                page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);page.TickMotion(1);
                Require(info.Root.Find("Panel").GetComponent<Image>().sprite!=null,"Settings panel artwork missing");
                var actionArt=info.Root.Find("Panel/Retry/Artwork").GetComponent<Image>();Require(actionArt.sprite!=null,"Settings action has no artwork");Require(actionArt.color.a>0,"Settings artwork invisible");
                Require(!info.Root.Find("Panel/Scrollbar").gameObject.activeSelf,"Short settings text has stale scrollbar");
                info.Open("Long fixture",new string('文',5000),"fixture",true);info.ConfigureStatus("fixture",true,dialog:true);page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);Require(info.Root.Find("Panel/Scrollbar").gameObject.activeSelf,"Long document cannot scroll");
                info.Open("选服设置","减少动态可关闭卡片选择过渡和加载旋转，不会停止网络请求。","",false);info.ConfigureStatus("仅本次选服页生效",true,"返回选服","减少动态：关闭",true);page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);Require(!info.Root.Find("Panel/Scrollbar").gameObject.activeSelf,"Long-to-short dialog retained scrollbar");
                camera.Render();var settingsPrior=RenderTexture.active;RenderTexture.active=rt;var settingsImage=new Texture2D(width,height,TextureFormat.RGB24,false);settingsImage.ReadPixels(new Rect(0,0,width,height),0,0);settingsImage.Apply();File.WriteAllBytes(Path.Combine(folder,"settings-"+width+".png"),settingsImage.EncodeToPNG());RenderTexture.active=settingsPrior;UnityEngine.Object.DestroyImmediate(settingsImage);
                info.Root.Find("Panel/Retry").GetComponent<Button>().onClick.Invoke();Require(page.ReduceMotion,"Settings did not reduce motion");page.Handle("Tab_recent");Require(catalog.Selected==chosen&&(string)Get(page,"tab")=="all","Settings allowed background action");page.Handle("SystemBack");Require(!(bool)Get(page,"modalOpen")&&catalog.Selected==chosen,"Settings return changed selection");page.ReduceMotion=false;}
            if(state==1){catalog.Select("fixture-3");Set(page,"message",catalog.Notice);}
            if(state==2){Set(page,"tab","recent");catalog.ChangeTab("recent");}
            if(state==3){Set(page,"listReady",false);Set(page,"retry",true);Set(page,"message","列表加载失败，请重试");}
            if(state==4){catalog.Apply(new[]{Entry("other")});Set(page,"message",catalog.Notice);}
            if(state==5){Set(page,"busy",true);Set(page,"listReady",false);Set(page,"message","正在获取服务器列表…");}
            if(state==6){Set(page,"busy",true);Set(page,"listReady",false);page.Handle("Help");Require((bool)Get(page,"modalOpen"),"Loading blocks help");page.Handle("Tab_recent");Require((string)Get(page,"tab")=="all","Modal allowed tab switch");}
            if(state==7){Call(page,"Select","fixture-3");Require((bool)Get(page,"modalOpen"),"Maintenance explanation missing");}
            if(state==3){Require(go.transform.Find("ListRetry").GetComponentInChildren<Text>(true).color==Color.white,"Retry label lacks contrast");page.Handle("Tab_recent");Require((string)Get(page,"message")=="列表加载失败，请重试","Tab erased failure");page.Handle("Tab_all");}
            Call(page,"Render");page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);
            if(state==0){
                var listRoot=((ServerListView)Get(page,"list")).Root.Find("Viewport/Content");
                var card=listRoot.GetChild(0);
                Require(card.Find("Status icon").GetComponent<Image>().sprite!=null,"Status artwork missing");
                Require(card.Find("Recommendation and recent").GetComponent<Text>().text=="推荐 · 最近","Server badges missing");
                Require(!card.Find("Name").GetComponent<Text>().text.Contains("["),"Server badges still appended to name");
                if(width==1920)Require(Mathf.Abs(((RectTransform)card).rect.width-364)<.1f,"Desktop card differs from 364px reference");
            }
            foreach(var action in go.GetComponentsInChildren<Button>(true))Require(action is ServerCardButton||action is ServerActionButton,"Ordinary button missed timing upgrade: "+action.name);
            if(state==6||state==7){
                Require(eventSystem.currentSelectedGameObject==go.transform.Find("Policy reader/Panel/Return").gameObject,"Modal keyboard focus missing state="+state+" size="+width+" selected="+(eventSystem.currentSelectedGameObject?eventSystem.currentSelectedGameObject.name:"null"));
                page.TickMotion(.06f);Require(Mathf.Abs(go.transform.Find("Policy reader").GetComponent<CanvasGroup>().alpha-.5f)<.01f,"Modal half fade timing wrong");page.TickMotion(.06f);Require(go.transform.Find("Policy reader").GetComponent<CanvasGroup>().alpha==1,"Modal fade did not finish");
            }
            if(state==5){page.TickMotion(.25f);Require(Quaternion.Angle(go.transform.Find("ListSpinner").localRotation,Quaternion.Euler(0,0,-90))<.1f,"Spinner is not one turn per second");page.ReduceMotion=true;page.TickMotion(.1f);Require(Quaternion.Angle(go.transform.Find("ListSpinner").localRotation,Quaternion.identity)<.1f,"Reduced motion spinner moved");Set(page,"foreground",false);page.ReduceMotion=false;page.TickMotion(.25f);Require((float)Get(page,"spinnerAngle")==0,"Background animation advanced");Set(page,"foreground",true);}
            var list=(ServerListView)Get(page,"list");Require(list.PoolSize<=12,"Long list created unbounded cells");
            if(state==6||state==7){var information=(PolicyReader)Get(page,"information");Require(information.Root.GetSiblingIndex()==go.transform.childCount-1,"List rendered above modal");Require(information.Root.Find("Panel").GetComponent<Image>().sprite!=null||width<1000,"Desktop modal skin missing");}
            if(state==0){
                if(width<1000){
                    foreach(var utility in new[]{"Settings","Notice","Help"}){
                        var button=go.transform.Find("Compact server select/"+utility).GetComponent<Button>();Require(button.IsInteractable(),"Compact utility unavailable: "+utility);
                        string selected=catalog.Selected;button.onClick.Invoke();Require((bool)Get(page,"modalOpen"),"Compact utility did not open: "+utility);
                        page.Handle("Tab_recent");Require((string)Get(page,"tab")=="all","Utility allowed background tab");page.Handle("SystemBack");Require(catalog.Selected==selected,"Utility changed selection");
                        page.LayoutForSize(true,width-inset*2,height,new Vector2(inset,0),1);
                    }
                }
                Require((bool)Call(page,"CanEnter"),"Local development server blocked");
                var card=list.Root.GetComponentInChildren<ServerCardButton>();int clicks=0;card.onClick.AddListener(()=>clicks++);
                var press=new PointerEventData(eventSystem){button=PointerEventData.InputButton.Left,position=Vector2.zero};card.OnPointerDown(press);press.position=new Vector2(30,0);card.OnPointerClick(press);Require(clicks==0,"Drag selected card");
                press.position=Vector2.zero;card.OnPointerDown(press);card.BoundId="recycled";card.OnPointerClick(press);Require(clicks==0,"Recycled card consumed stale press");list.RefreshCells();
                card.OnPointerDown(press);card.OnPointerClick(press);Require(clicks==1,"Ordinary click suppressed");
                Require(card.transform.Find("Selected marker").gameObject.activeSelf,"Selected checkmark missing");
                page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);
                Canvas.ForceUpdateCanvases();list.Scroll.verticalNormalizedPosition=0;list.RefreshCells();bool last=false;foreach(var cell in list.Root.GetComponentsInChildren<ServerCardButton>())if(cell.BoundId=="fixture-999")last=true;Require(last,"Last server unreachable");
                list.Scroll.verticalNormalizedPosition=1;list.RefreshCells();
                card=list.Root.GetComponentInChildren<ServerCardButton>();eventSystem.SetSelectedGameObject(card.gameObject);
                for(int step=0;step<20;step++){var focused=eventSystem.currentSelectedGameObject.GetComponent<ServerCardButton>();focused.OnMove(new AxisEventData(eventSystem){moveDir=MoveDirection.Down});}
                var keyboard=eventSystem.currentSelectedGameObject.GetComponent<ServerCardButton>();int expected=20*(int)Get(list,"columns");Require(keyboard.BoundId=="fixture-"+expected,"Keyboard did not cross pooled window");
                string submittedId=keyboard.BoundId;int submitted=0;keyboard.onClick.AddListener(()=>submitted++);keyboard.OnSubmit(new BaseEventData(eventSystem));Require(submitted==1&&catalog.Selected==submittedId,"Keyboard submit did not select current identity");
                if((bool)Get(page,"modalOpen"))page.Handle("SystemBack");
                Call(list,"MoveFocus","fixture-999",MoveDirection.Down);Require(eventSystem.currentSelectedGameObject.GetComponent<ServerCardButton>().BoundId=="fixture-999","Keyboard overflowed last entry");
                Call(list,"MoveFocus","local-1",MoveDirection.Up);Require(eventSystem.currentSelectedGameObject.GetComponent<ServerCardButton>().BoundId=="local-1","Keyboard overflowed first entry");
                catalog.Select("local-1");Set(page,"message",catalog.Notice);Call(page,"Render");page.LayoutForSize(width<1000,width-inset*2,height,new Vector2(inset,0),1);
                if(width<1000){foreach(var filter in new[]{"recommended","recent"}){Set(page,"tab",filter);catalog.ChangeTab(filter);Call(page,"Render");page.LayoutForSize(true,width-inset*2,height,new Vector2(inset,0),1);Require(!go.transform.Find("Compact server select/Empty").gameObject.activeSelf,"Populated filter covered by empty state");}Set(page,"tab","all");catalog.ChangeTab("all");Call(page,"Render");page.LayoutForSize(true,width-inset*2,height,new Vector2(inset,0),1);}
            }else Require(!(bool)Call(page,"CanEnter"),"Invalid state permits entry");
            if(width<1000){var compact=go.transform.Find("Compact server select");Require(compact!=null,"Compact page missing");foreach(var button in compact.GetComponentsInChildren<Button>()){var bounds=button.GetComponent<RectTransform>().rect;Require(bounds.width>=44&&bounds.height>=44,"Small compact touch "+button.name);}foreach(var text in compact.GetComponentsInChildren<Text>())Require(text.fontSize>=13,"Small compact font");}
            Canvas.ForceUpdateCanvases();foreach(var cell in go.GetComponentsInChildren<ServerCardButton>()){
                var status=cell.transform.Find("Status").GetComponent<Text>();var latency=cell.transform.Find("Latency").GetComponent<Text>();
                Require(status.rectTransform.anchoredPosition.x+status.rectTransform.rect.width+11<=latency.rectTransform.anchoredPosition.x,"Status overlaps latency region");Require(status.preferredWidth<=status.rectTransform.rect.width+1,"Status text escapes region");Require(!status.text.StartsWith(" "),"Missing world breaks baseline");
            }camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,state+"-"+width+".png"),image.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(image);
            if(state==0){int generation=(int)Get(page,"generation");Call(page,"OnApplicationPause",true);Require(!(bool)Call(page,"CanEnter")&&(int)Get(page,"generation")>generation,"Background failed to invalidate entry/request");Call(page,"OnApplicationFocus",false);Call(page,"OnApplicationPause",false);Require(!(bool)Get(page,"foreground"),"Resume ignored focus loss");DevelopmentIdentity.AccountId="other-account";Call(page,"LateUpdate");Require(Get(page,"token")==null,"Changed account retained authentication");}
            if(state==7){page.Handle("SystemBack");Require(!(bool)Get(page,"modalOpen"),"System back did not close modal");var help=go.transform.Find("Help").GetComponentInChildren<Button>().gameObject;eventSystem.SetSelectedGameObject(help);page.ReduceMotion=true;page.Handle("Help");Require(go.transform.Find("Policy reader").GetComponent<CanvasGroup>().alpha==1,"Reduced motion modal faded");page.Handle("SystemBack");Require(eventSystem.currentSelectedGameObject==help,"Modal did not restore focus");}
            page.enabled=false;string oldTab=(string)Get(page,"tab");page.Handle("Tab_recent");Require((string)Get(page,"tab")==oldTab&&!((System.Collections.IEnumerator)Call(page,"Fetch")).MoveNext(),"Disabled page accepted actions");
            page.LayoutForSize(false,1920,1080,Vector2.zero,1);Require(go.transform.Find("Compact server select")==null,"Desktop restore failed");
            UnityEngine.Object.DestroyImmediate(root);
        }
        UnityEngine.Object.DestroyImmediate(eventsObject);camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraObject);
    }
}
