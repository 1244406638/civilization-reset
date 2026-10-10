using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class BootStatusPage : MonoBehaviour
    {
        public enum Stage {Ready,Checking,Downloading,Verifying,Activating,Offline,Maintenance,UpgradeRequired,Unsupported,ContentRequired}
        public sealed class Snapshot {
            public Stage State;public ulong Downloaded;public ulong? Total;public bool CanEnter,RequestPending;public string Version,MaintenanceMessage,Message;public uint RetryAfterMs;
        }
        // A view contract, not a production network protocol. The updater owns all state transitions.
        public Action<string> Requested;
        private Snapshot state=new Snapshot{State=Stage.Ready,CanEnter=true};
        private bool prepared,issued;private float retryAt;private string hint="";
        private RectTransform root,panel,viewport,content,track,fill,indeterminate;private Text title,detail,progress,buttonLabel,helpLabel;private Button primary,help,closeHelp;
        private readonly Dictionary<Transform,Vector3> scales=new Dictionary<Transform,Vector3>();
        private readonly List<Sprite> art=new List<Sprite>();
        private Sprite dialogArt,updateArt;
        private Text version;
        private CanvasGroup pageFade,panelFade;private float age,modalAge=1,shownProgress,fromProgress,progressAge=1,targetProgress,layoutUnit=1;private bool modalVisible;
        public bool ReduceMotion {get;set;}
        private bool noticeOpen;
        private bool helpOpen;private Vector2 lastSize;private bool lastSmall;
        public Stage Current=>state.State;
        public float? Progress=>state.State==Stage.Verifying||state.State==Stage.Activating?1f:state.State==Stage.Downloading&&state.Total.HasValue&&state.Total.Value>0?(float?)Math.Min(1d,(double)state.Downloaded/state.Total.Value):null;
        public void Prepare(){
            if(prepared)return;prepared=true;pageFade=gameObject.AddComponent<CanvasGroup>();pageFade.alpha=ReduceMotion?1:0;
            root=ServerListView.Rect("Boot state view",transform,0,0,1,1);root.gameObject.AddComponent<Image>().color=new Color(0,.025f,.065f,.38f);
            panel=ServerListView.Rect("Panel",root,0,0,1,1);panelFade=panel.gameObject.AddComponent<CanvasGroup>();var plate=panel.gameObject.AddComponent<Image>();dialogArt=Art("panel_dialog",180);updateArt=Art("panel_update",96);plate.sprite=dialogArt;plate.type=Image.Type.Sliced;
            version=Label("Client version",root,16);version.alignment=TextAnchor.MiddleRight;version.color=Color.white;
            title=Label("Title",panel,24);progress=Label("Progress",panel,18);
            viewport=ServerListView.Rect("Viewport",panel,0,0,1,1);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            content=ServerListView.Rect("Content",viewport,0,0,1,1);detail=Label("Detail",content,16);var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=36;
            track=ServerListView.Rect("Progress track",panel,0,0,1,12);track.gameObject.AddComponent<Image>().color=new Color(.1f,.25f,.4f,1);fill=ServerListView.Rect("Progress fill",track,0,0,1,12);fill.gameObject.AddComponent<Image>().color=new Color(.25f,.7f,1,1);
            track.gameObject.AddComponent<RectMask2D>();
            indeterminate=ServerListView.Rect("Indeterminate light",track,0,0,1,12);var light=indeterminate.gameObject.AddComponent<Image>();light.color=new Color(.6f,.9f,1,1);light.raycastTarget=false;
            primary=Button("Primary",panel,()=>Handle("Primary"),out buttonLabel);help=Button("Help",panel,()=>Handle("Help"),out helpLabel);
            Text close;closeHelp=Button("Close help",panel,()=>{helpOpen=false;noticeOpen=false;issued=false;hint="";Render();},out close);close.text="返回";
            Skin(primary,"btn_compact",Color.white);Skin(help,"btn_secondary",new Color(.07f,.23f,.39f));Skin(closeHelp,"btn_secondary",new Color(.07f,.23f,.39f));
            var trackImage=track.GetComponent<Image>();trackImage.sprite=Art("progress_track");trackImage.color=Color.white;trackImage.raycastTarget=false;
            var fillImage=fill.GetComponent<Image>();fillImage.sprite=Art("progress_fill");fillImage.color=Color.white;fillImage.type=Image.Type.Filled;fillImage.fillMethod=Image.FillMethod.Horizontal;fillImage.fillOrigin=0;fillImage.raycastTarget=false;
            PrepareReferenceArt();
            Render();
        }
        private Sprite Art(string key,float border=0){var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI01/"+key);if(!t)throw new InvalidOperationException("Missing boot art: "+key);var s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,Vector4.one*border);art.Add(s);return s;}
        private void Skin(Button button,string key,Color color){button.image.sprite=Art(key+"_normal");button.image.color=Color.white;button.transition=Selectable.Transition.SpriteSwap;var sprites=button.spriteState;sprites.pressedSprite=Art(key+"_pressed");button.spriteState=sprites;button.GetComponentInChildren<Text>().color=color;button.gameObject.AddComponent<BootPressFeedback>().Bind(button.GetComponentsInChildren<Text>());}
        private void OnDestroy(){foreach(var sprite in art)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
        public static string FormatBytes(ulong bytes){string[] units={"B","KB","MB","GB","TB","PB","EB"};double value=bytes;int i=0;while(value>=1024&&i<units.Length-1){value/=1024;i++;}return value.ToString(i==0?"0":"0.0",System.Globalization.CultureInfo.InvariantCulture)+" "+units[i];}
        private static Text Label(string name,Transform parent,int size){var t=ServerListView.Rect(name,parent,0,0,1,1).gameObject.AddComponent<Text>();t.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=size;t.color=new Color(.07f,.23f,.39f);t.supportRichText=false;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        private static Button Button(string name,Transform parent,Action action,out Text text){var r=ServerListView.Rect(name,parent,0,0,1,48);r.gameObject.AddComponent<Image>().color=new Color(.12f,.36f,.56f,1);var b=r.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>action());text=Label("Label",r,18);text.alignment=TextAnchor.MiddleCenter;text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;return b;}
        public void Apply(Snapshot value){
            if(value==null||!Enum.IsDefined(typeof(Stage),value.State))throw new ArgumentException("Invalid boot snapshot");
            var oldStage=state.State;
            state=new Snapshot{State=value.State,Downloaded=value.Downloaded,Total=value.Total,CanEnter=value.CanEnter,RequestPending=value.RequestPending,Version=value.Version,MaintenanceMessage=value.MaintenanceMessage,Message=value.Message,RetryAfterMs=value.RetryAfterMs};
            float next=Progress??0;if(oldStage!=state.State||next<shownProgress)shownProgress=next;fromProgress=shownProgress;targetProgress=next;progressAge=0;
            issued=false;retryAt=Time.realtimeSinceStartup+state.RetryAfterMs/1000f;hint="";Prepare();Render();
        }
        private bool Enabled()=>!issued&&!state.RequestPending&&(state.State==Stage.Ready?state.CanEnter:state.State==Stage.Offline?Time.realtimeSinceStartup>=retryAt:state.State==Stage.Maintenance||state.State==Stage.UpgradeRequired);
        public bool Handle(string id){
            Prepare();if(helpOpen)return true;
            bool main=id=="Primary"||id=="EnterButton";
            if(main){if(id=="EnterButton"&&state.State!=Stage.Ready||!Enabled())return true;string action=state.State==Stage.Ready?"EnterRequested":state.State==Stage.Offline?"RetryRequested":state.State==Stage.Maintenance?"AnnouncementsRequested":"PlatformUpdateRequested";
                if(Requested!=null){issued=true;Render();Requested(action);}else if(action=="EnterRequested"){issued=true;GetComponent<BootPage>().ShowLogin();}else{hint="此操作尚未接入对应服务，请联系开发者。";Render();}return true;}
            if(id=="Help"||id=="Toolbar_help"||id=="Footer_help"){helpOpen=true;Render();return true;}
            if(id=="Footer_agreement"||id=="Footer_privacy")return false;
            if(state.State!=Stage.Ready)return true;return false;
        }
        private void Render(){
            if(!prepared)return;
            version.text=string.IsNullOrWhiteSpace(state.Version)?"":"版本 "+state.Version;
            string[] names={"资源准备就绪","正在检查资源版本","正在下载更新资源","正在校验资源","正在准备游戏","连接暂时中断","服务器维护中","发现必要更新","当前环境不支持","资源或协议需要更新"};
            title.text=helpOpen?(noticeOpen?"维护公告":"启动帮助"):names[(int)state.State];var p=Progress;progress.text=p.HasValue?Mathf.FloorToInt(p.Value*100)+"%":"—";
            if(noticeOpen)detail.text=!string.IsNullOrWhiteSpace(state.MaintenanceMessage)?state.MaintenanceMessage:!string.IsNullOrWhiteSpace(state.Message)?state.Message:"当前服务器正在维护，暂未提供更多公告。";
            else if(helpOpen)detail.text="检查网络连接后重试。维护时请查看公告，必要更新需要平台更新服务。若检查持续失败，请确认网络和服务状态。";
            else if(hint!="")detail.text=hint;
            else if(!string.IsNullOrWhiteSpace(state.Message))detail.text=state.Message;
            else switch(state.State){
                case Stage.Ready:detail.text="资源已就绪，进入后完成登录。";break;
                case Stage.Checking:detail.text="正在连接更新服务，请稍候。";break;
                case Stage.Downloading:detail.text=FormatBytes(state.Downloaded)+" / "+(state.Total.HasValue&&state.Total>0?FormatBytes(state.Total.Value):"—");break;
                case Stage.Verifying:detail.text="下载已完成";break;
                case Stage.Activating:detail.text="资源校验完成";break;
                case Stage.Offline:detail.text="请检查网络连接后重试。";break;
                case Stage.Maintenance:detail.text=string.IsNullOrWhiteSpace(state.MaintenanceMessage)?"当前服务器正在维护，请稍后再来。":state.MaintenanceMessage;break;
                case Stage.Unsupported:detail.text="当前平台、渠道或协议版本暂不受支持。";break;
                case Stage.ContentRequired:detail.text="资源或协议版本需要更新，请更新游戏后重新打开。";break;
                default:detail.text="请更新小游戏后继续进入。";break;
            }
            BindReferenceHint();
            content.anchoredPosition=Vector2.zero;viewport.GetComponent<ScrollRect>().StopMovement();
            buttonLabel.text=state.State==Stage.Ready?"点击进入":state.State==Stage.Offline?"重新连接":state.State==Stage.Maintenance?"查看公告":state.State==Stage.UpgradeRequired?"立即更新":state.State==Stage.Unsupported||state.State==Stage.ContentRequired?"暂不可进入":"请稍候";helpLabel.text="查看帮助";
            primary.gameObject.SetActive(!helpOpen);help.gameObject.SetActive(!helpOpen);closeHelp.gameObject.SetActive(helpOpen);primary.interactable=Enabled();
            bool showProgress=!helpOpen&&(state.State==Stage.Checking||state.State==Stage.Downloading||state.State==Stage.Verifying||state.State==Stage.Activating);track.gameObject.SetActive(showProgress);progress.gameObject.SetActive(showProgress);fill.gameObject.SetActive(p.HasValue);RefreshLayout();
        }
        private void LateUpdate(){if(!prepared)return;AnimateProgress(Time.unscaledTime);primary.interactable=Enabled();var enter=transform.Find("EnterButton");if(enter){var b=enter.GetComponentInChildren<Button>(true);if(b)b.interactable=state.State==Stage.Ready&&Enabled()&&!helpOpen;}RefreshLayout();TickMotion(Time.unscaledDeltaTime);}
        public void TickPreview(float now){if(prepared)AnimateProgress(now);}
        public void TickMotion(float dt){
            if(!prepared)return;age+=Mathf.Max(0,dt);modalAge+=Mathf.Max(0,dt);progressAge+=Mathf.Max(0,dt);
            pageFade.alpha=ReduceMotion?1:Mathf.Clamp01(age/.25f);
            panelFade.alpha=ReduceMotion?1:Mathf.Clamp01(modalAge/.18f);
            panel.localScale=Vector3.one*layoutUnit*(ReduceMotion?1:Mathf.Lerp(.97f,1,Mathf.Clamp01(modalAge/.18f)));
            root.GetComponent<Image>().color=new Color(.025f,.12f,.21f,dimming?.48f*(ReduceMotion?1:Mathf.Clamp01(modalAge/.15f)):0);
            shownProgress=ReduceMotion?targetProgress:Mathf.Min(targetProgress,Mathf.Lerp(fromProgress,targetProgress,Mathf.Clamp01(progressAge/.15f)));
            fill.GetComponent<Image>().fillAmount=shownProgress;UpdateMarker();
        }
        private void AnimateProgress(float now){
            if(!indeterminate)return;
            bool visible=!helpOpen&&(state.State==Stage.Checking||(state.State==Stage.Downloading&&!Progress.HasValue));
            indeterminate.gameObject.SetActive(visible);if(!visible)return;
            float width=track.rect.width,band=Mathf.Max(24,width*.22f);
            indeterminate.sizeDelta=new Vector2(band,track.rect.height);
            indeterminate.anchoredPosition=new Vector2((ReduceMotion?.5f:Mathf.PingPong(now/1.2f,1))*(width-band),0);
        }
        private void RefreshLayout(){var parent=(RectTransform)transform;var safe=Screen.safeArea;float density=Application.isMobilePlatform&&Screen.dpi>0?Mathf.Clamp(Screen.dpi/160f,1,4):1;float scale=Mathf.Min(Screen.width/Mathf.Max(1,parent.rect.width),Screen.height/Mathf.Max(1,parent.rect.height));float unit=Mathf.Min(parent.rect.width/Mathf.Max(1,Screen.width),parent.rect.height/Mathf.Max(1,Screen.height))*density;LayoutForSize(24*scale/density<16,safe.width/density,safe.height/density,new Vector2(safe.x*parent.rect.width/Mathf.Max(1,Screen.width),-(Screen.height-safe.yMax)*parent.rect.height/Mathf.Max(1,Screen.height)),unit);}
        private static void Place(RectTransform r,float x,float y,float w,float h){r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public void LayoutForSize(bool small,float w,float h,Vector2 origin,float unit){
            if(!prepared||!isActiveAndEnabled)return;bool visible=small||state.State!=Stage.Ready||helpOpen||!string.IsNullOrWhiteSpace(state.Version);root.gameObject.SetActive(visible);
            bool showPanel=small||state.State!=Stage.Ready||helpOpen;if(showPanel&&!modalVisible)modalAge=0;modalVisible=showPanel;layoutUnit=unit;panel.gameObject.SetActive(showPanel);root.GetComponent<Image>().color=new Color(0,.025f,.065f,showPanel?.38f:0);root.GetComponent<Image>().raycastTarget=showPanel;
            foreach(Transform child in transform){if(child==root||child.name=="Background"||child.name=="BrandLogo"||child.name=="FooterShade"||child.name=="Modal")continue;bool hide=showPanel&&(small||child.name=="ReadyBadge"||child.name=="ReadyCheck"||child.name=="ReadyLabel"||child.name=="EnterButton"||child.name=="EnterLabel"||child.name=="Decoration_1310_966");if(hide){if(!scales.ContainsKey(child))scales[child]=child.localScale;child.localScale=Vector3.zero;}else if(scales.ContainsKey(child))child.localScale=scales[child];}if(!showPanel)scales.Clear();
            root.sizeDelta=((RectTransform)transform).rect.size;root.SetAsLastSibling();var policyModal=transform.Find("Modal");if(policyModal&&policyModal.gameObject.activeInHierarchy)policyModal.SetAsLastSibling();float pw=small?w-16:Mathf.Min(810,w-32),ph=small?Mathf.Min(helpOpen?420:360,h-48):Mathf.Min(420,h-32);panel.localScale=Vector3.one*unit;Place(panel,origin.x+(w-pw)*unit/2,-origin.y+((h-ph)/2)*unit,pw,ph);
            primary.gameObject.SetActive(!helpOpen);
            bool updating=!helpOpen&&(state.State==Stage.Checking||state.State==Stage.Downloading||state.State==Stage.Verifying||state.State==Stage.Activating);
            panel.GetComponent<Image>().sprite=updating?updateArt:dialogArt;
            dimming=showPanel&&(!updating||small);root.GetComponent<Image>().color=new Color(.025f,.12f,.21f,dimming?.48f:0);root.GetComponent<Image>().raycastTarget=dimming;
            version.rectTransform.localScale=Vector3.one*unit;Place(version.rectTransform,origin.x+16*unit,-origin.y+(h-30)*unit,w-32,24);
            if(updating&&!small){pw=710;ph=205;Place(panel,origin.x+((w-1920)/2+885)*unit,-origin.y+((h-1080)/2+731)*unit,pw,ph);}
            title.fontSize=small?24:36;detail.fontSize=small?16:24;progress.fontSize=small?18:22;
            buttonLabel.fontSize=helpLabel.fontSize=small?18:24;closeHelp.GetComponentInChildren<Text>().fontSize=small?18:24;
            Place(title.rectTransform,20,16,pw-40,44);Place(viewport,20,72,pw-40,Mathf.Max(44,ph-208));Place(progress.rectTransform,20,ph-128,pw-40,28);Place(track,20,ph-94,pw-40,12);fill.sizeDelta=new Vector2(pw-40,12);fill.GetComponent<Image>().fillAmount=shownProgress;AnimateProgress(Time.unscaledTime);
            float bw=(pw-48)/2,bh=small?48:64,by=ph-bh-16;Place(primary.GetComponent<RectTransform>(),20,by,bw,bh);Place(help.GetComponent<RectTransform>(),28+bw,by,bw,bh);Place(closeHelp.GetComponent<RectTransform>(),20,by,pw-40,bh);
            if(updating&&!small){title.fontSize=28;detail.fontSize=18;Place(title.rectTransform,40,18,500,40);Place(viewport,40,58,634,44);Place(progress.rectTransform,550,18,120,40);progress.alignment=TextAnchor.MiddleRight;Place(track,40,104,634,22);fill.sizeDelta=new Vector2(634,22);primary.gameObject.SetActive(false);Place(help.GetComponent<RectTransform>(),450,140,220,48);}else progress.alignment=TextAnchor.MiddleLeft;
            LayoutReference(small,updating,pw,ph);
            detail.rectTransform.sizeDelta=new Vector2(viewport.rect.width,1);float ch=Mathf.Max(viewport.rect.height,detail.preferredHeight+12);content.sizeDelta=new Vector2(viewport.rect.width,ch);detail.rectTransform.sizeDelta=content.sizeDelta;
            if(lastSize!=new Vector2(w,h)||lastSmall!=small){content.anchoredPosition=Vector2.zero;lastSize=new Vector2(w,h);lastSmall=small;}
        }
    }
}
