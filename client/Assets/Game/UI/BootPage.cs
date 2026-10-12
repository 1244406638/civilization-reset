using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    // UI01 ready state assembled from the delivered coordinates; no simulated network progress.
    public sealed class BootPage : MonoBehaviour
    {
        [Serializable] public sealed class Layout { public Node[] nodes; }
        [Serializable] public sealed class Node
        {
            public string id,type,asset,text,label,color,tint,anchor,pressed_asset,disabled_asset,icon;
            public float[] rect_xywh,hit_rect,icon_rect_xywh,icon_rect,label_baseline;
            public int font_size, font_weight;
            public float letter_spacing_px, skew_x_degrees, baseline_y;
            public string align;
            public bool preserve_aspect;
        }
        public string ResourceFolder="UI01";
        private bool initialized,loginIssued;
        private Font font;
        private void Awake()
        {
            if(!Application.isPlaying)return;
            foreach(var existing in Camera.allCameras)
                if(existing.isActiveAndEnabled && existing.targetTexture==null && existing.targetDisplay==0)return;
            CreateUICamera();
        }
        public static Camera CreateUICamera()
        {
            var camera=new GameObject("UI Background Camera",typeof(Camera)).GetComponent<Camera>();
            camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.04f,.09f,.15f);camera.cullingMask=0;
            camera.transform.position=new Vector3(0,0,-10);camera.allowHDR=false;camera.allowMSAA=false;
            return camera;
        }
        private void Start(){if(!initialized)Initialize(CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese"),null);}
        public void ReleaseGeneratedSpriteOwnership(){allocated.Clear();}
        private Action practice;
        private RectTransform canvas, modal;
        private readonly List<Sprite> allocated = new List<Sprite>();
        private readonly List<Action> resize = new List<Action>();
        public void Initialize(Font value, Action openPractice)
        {
            if(initialized)return;initialized=true;
            font=value;practice=openPractice;canvas=(RectTransform)transform;
            var layout=JsonUtility.FromJson<Layout>(CivilizationReset.Content.ContentAssets.Load<TextAsset>(ResourceFolder+"/layout").text);
            if(transform.childCount==0){foreach(var n in layout.nodes) Build(n);}
            else foreach(var n in layout.nodes){
                var group=transform.Find(n.id) as RectTransform;if(!group)continue;
                var original=group.anchoredPosition;
                resize.Add(()=>{
                    float x=(canvas.rect.width-1920)/2,y=(canvas.rect.height-1080)/2;
                    var a=Screen.safeArea;
                    if(n.anchor=="safe_top_right"){x=canvas.rect.width*a.xMax/Mathf.Max(1,Screen.width)-1920;y=canvas.rect.height*(1-a.yMax/Mathf.Max(1,Screen.height));}
                    if(n.anchor=="safe_bottom")y=canvas.rect.height*(1-a.y/Mathf.Max(1,Screen.height))-1080;
                    group.anchoredPosition=original+new Vector2(x,-y);
                    var art=group.GetComponentInChildren<Image>();
                    if(n.id=="Background"&&art&&art.sprite){group.anchoredPosition=original;var sz=art.sprite.rect.size;float k=Mathf.Max(canvas.rect.width/sz.x,canvas.rect.height/sz.y);art.rectTransform.sizeDelta=sz*k;art.rectTransform.anchoredPosition=new Vector2((canvas.rect.width-sz.x*k)/2,-(canvas.rect.height-sz.y*k)/2);}
                    if(n.id=="FooterShade"&&art){group.anchoredPosition=original;art.rectTransform.sizeDelta=new Vector2(canvas.rect.width,210);art.rectTransform.anchoredPosition=new Vector2(0,210-canvas.rect.height);}
                });
                var b=group.GetComponentInChildren<Button>();if(b)b.onClick.AddListener(()=>Open(n.id));
            }
            CalibrateBootText(layout);
            CalibrateLoginText(layout);
            CalibrateCharacterText(layout);
            if(ResourceFolder=="UI02"){foreach(var control in GetComponentsInChildren<Button>(true)){if(!control.GetComponent<BootPressFeedback>())control.gameObject.AddComponent<BootPressFeedback>().Bind(control.transform.parent.GetComponentsInChildren<Text>(true));}var hit=transform.Find("LoginButton").GetComponentInChildren<Button>(true);var feedback=hit.GetComponent<BootPressFeedback>();if(!feedback)feedback=hit.gameObject.AddComponent<BootPressFeedback>();feedback.Bind(transform.Find("LoginLabel").GetComponentsInChildren<Text>(true));}
            if(ResourceFolder=="UI01"&&Application.isPlaying){var status=GetComponent<BootStatusPage>();if(!status)status=gameObject.AddComponent<BootStatusPage>();status.Prepare();var bootstrap=GetComponent<BootstrapClient>();if(!bootstrap)bootstrap=gameObject.AddComponent<BootstrapClient>();bootstrap.Initialize();}
        }
        private void CalibrateCharacterText(Layout layout)
        {
            if(ResourceFolder!="UI04")return;
            var regular=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");
            foreach(var node in layout.nodes){
                if(node.id=="NameText")continue; // InputField owns this label's local geometry.
                var group=transform.Find(node.id);if(!group)continue;var label=group.GetComponentInChildren<Text>(true);if(!label)continue;
                float baseline=node.baseline_y>0?node.baseline_y:node.label_baseline!=null?node.label_baseline[1]:0;
                if(baseline<=0)continue;
                label.font=regular;label.fontStyle=FontStyle.Normal;
                var effect=label.GetComponent<BootTextSpacing>();if(!effect)effect=label.gameObject.AddComponent<BootTextSpacing>();effect.AlignBaseline=true;effect.BaselineFromTop=baseline+label.rectTransform.anchoredPosition.y;effect.Spacing=node.letter_spacing_px;effect.Skew=node.skew_x_degrees;effect.Centered=node.align!="left";label.SetVerticesDirty();
            }
        }
        private void CalibrateBootText(Layout layout)
        {
            if(ResourceFolder!="UI01")return;
            // Existing serialized prefabs need the same source geometry as dynamic builds.
            var gradient=GetComponentInChildren<BootReadableGradient>(true);
            if(gradient){gradient.rectTransform.anchoredPosition=new Vector2(850,-596);gradient.rectTransform.sizeDelta=new Vector2(780,101);}
            var regular=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");
            var bold=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseBold");
            foreach(var node in layout.nodes){
                if(node.baseline_y<=0)continue;
                var group=transform.Find(node.id);if(!group)continue;
                var label=group.GetComponentInChildren<Text>(true);if(!label)continue;
                // The delivered PNG renders this caption in regular weight, despite SVG 700.
                label.font=node.id=="BrandTagline"?regular:node.font_weight>=700?bold:regular;
                label.fontStyle=FontStyle.Normal;
                var effect=label.GetComponent<BootTextSpacing>();
                if(!effect)effect=label.gameObject.AddComponent<BootTextSpacing>();
                effect.AlignBaseline=true;
                effect.BaselineFromTop=node.baseline_y+label.rectTransform.anchoredPosition.y;
                effect.Spacing=node.letter_spacing_px;effect.Skew=node.skew_x_degrees;
                effect.Centered=node.align!="left";
                label.SetVerticesDirty();
            }
            var enter=transform.Find("EnterButton").GetComponentInChildren<Button>(true);
            var feedback=enter.GetComponent<BootPressFeedback>();if(!feedback)feedback=enter.gameObject.AddComponent<BootPressFeedback>();
            feedback.Bind(transform.Find("EnterLabel").GetComponentsInChildren<Text>(true));
        }
        private void CalibrateLoginText(Layout layout){
            if(ResourceFolder!="UI02")return;
            var baselines=new Dictionary<string,float>{{"LoginTitle",553},{"LoginSubtitle",592},{"LoginLabel",740},{"StatusHint",839},{"ConsentLabel",885},{"TermsLink",885},{"PolicyConjunction",885},{"PrivacyLink",885},{"FooterTagline",1038},{"Toolbar_settings",150},{"Toolbar_notice",278},{"Toolbar_help",406}};
            foreach(var node in layout.nodes){float baseline;if(!baselines.TryGetValue(node.id,out baseline))continue;var group=transform.Find(node.id);if(!group)continue;var label=group.GetComponentInChildren<Text>(true);if(!label)continue;
                label.font=CivilizationReset.Content.ContentAssets.Load<Font>(node.id=="LoginLabel"?"GameUI/LobbyChineseBold":"GameUI/LobbyChineseRegular");label.fontStyle=FontStyle.Normal;
                if(node.id=="StatusHint"){label.rectTransform.anchoredPosition=new Vector2(1155,-807);label.fontSize=22;}
                var effect=label.GetComponent<BootTextSpacing>();if(!effect)effect=label.gameObject.AddComponent<BootTextSpacing>();effect.AlignBaseline=true;effect.BaselineFromTop=baseline+label.rectTransform.anchoredPosition.y;effect.Spacing=node.letter_spacing_px;effect.Skew=node.skew_x_degrees;effect.Centered=node.align!="left";label.SetVerticesDirty();
            }
        }
        public void ShowLogin()
        {
            var bootstrap=GetComponent<BootstrapClient>();
            if(loginIssued||!isActiveAndEnabled||(bootstrap&&!bootstrap.EntryAuthorized))return;
            loginIssued=true;
            var prefab=CivilizationReset.Content.ContentAssets.Load<GameObject>("UI02/LoginPage");
            GameObject next;
            if(prefab)next=Instantiate(prefab,transform.parent,false);
            else {next=new GameObject("UI02 Login",typeof(RectTransform),typeof(BootPage),typeof(LoginPage));next.transform.SetParent(transform.parent,false);next.GetComponent<BootPage>().ResourceFolder="UI02";}
            var rect=next.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            next.GetComponent<BootPage>().Initialize(font,null);
            next.GetComponent<LoginPage>().Prepare();
            gameObject.SetActive(false);Destroy(gameObject);
        }
        private Sprite Load(string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            var key=System.IO.Path.GetFileNameWithoutExtension(path);
            var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>(ResourceFolder+"/"+key);
            if(!t)throw new InvalidOperationException("Missing UI asset: "+ResourceFolder+"/"+key);
            var s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,key=="panel_celestial"?new Vector4(300,240,320,220):Vector4.zero);
            allocated.Add(s);return s;
        }
        private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private static Color ColorOf(string value,Color fallback)
        {Color c;return !string.IsNullOrEmpty(value)&&ColorUtility.TryParseHtmlString(value,out c)?c:fallback;}
        private Text Text(Transform parent,string value,float x,float y,float w,float h,int size,Color color)
        {
            var t=Rect("Text",parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;
            t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;return t;
        }
        private Image Image(Transform parent,string path,float x,float y,float w,float h)
        {
            var i=Rect("Art",parent,x,y,w,h).gameObject.AddComponent<Image>();i.sprite=Load(path);if(path.EndsWith("panel_celestial.png"))i.type=UnityEngine.UI.Image.Type.Sliced;i.raycastTarget=false;return i;
        }
        private void Build(Node n)
        {
            if(ResourceFolder=="UI04" && n.icon_rect_xywh==null)n.icon_rect_xywh=n.icon_rect;
            var a=n.rect_xywh;var group=Rect(n.id,canvas,0,0,1920,1080);
            resize.Add(()=>{
                var screen=Screen.safeArea;float sx=canvas.rect.width/Mathf.Max(1,Screen.width),sy=canvas.rect.height/Mathf.Max(1,Screen.height);
                float x=(canvas.rect.width-1920)/2,y=(canvas.rect.height-1080)/2;
                if(n.anchor=="safe_top_right"){x=(screen.xMax*sx)-1920;y=(Screen.height-screen.yMax)*sy;}
                if(n.anchor=="safe_bottom")y=canvas.rect.height-screen.y*sy-1080;
                group.anchoredPosition=new Vector2(x,-y);
            });
            Image visual=null;
            if(!string.IsNullOrEmpty(n.asset))visual=Image(group,n.asset,a[0],a[1],a[2],a[3]);
            if(visual){visual.color=ColorOf(n.tint,Color.white);visual.preserveAspect=n.preserve_aspect||n.id=="BrandLogo";}
            if(n.id=="Background")resize.Add(()=>{
                group.anchoredPosition=Vector2.zero;
                var t=visual.sprite.rect;float scale=Mathf.Max(canvas.rect.width/t.width,canvas.rect.height/t.height);
                visual.rectTransform.sizeDelta=new Vector2(t.width,t.height)*scale;
                visual.rectTransform.anchoredPosition=new Vector2((canvas.rect.width-t.width*scale)/2,-(canvas.rect.height-t.height*scale)/2);
            });
            if(n.id=="FooterShade")resize.Add(()=>{group.anchoredPosition=Vector2.zero;visual.rectTransform.anchoredPosition=new Vector2(0,-canvas.rect.height+210);visual.rectTransform.sizeDelta=new Vector2(canvas.rect.width,210);});
            if(n.id=="BrandTagline" && ResourceFolder=="UI01")
            {
                var shade=Rect("Readable gradient",group,850,596,780,101).gameObject.AddComponent<BootReadableGradient>();
                shade.raycastTarget=false;
            }
            if(n.type=="text")
            {
                var t=Text(group,n.text,a[0],a[1],a[2],a[3],n.font_size,ColorOf(n.color,Color.white));
                if(n.align=="left")t.alignment=TextAnchor.MiddleLeft;
                if(n.font_weight>=700)t.fontStyle=FontStyle.Bold;
                if(n.letter_spacing_px!=0 || n.skew_x_degrees!=0){var effect=t.gameObject.AddComponent<BootTextSpacing>();effect.Spacing=n.letter_spacing_px;effect.Skew=n.skew_x_degrees;effect.Centered=n.align!="left";}
            }
            if(n.id=="ModalScrim"&&visual)visual.raycastTarget=true;
            if(n.type!="button"&&n.type!="text_button"&&n.type!="tab")return;
            if((n.type=="button"||n.type=="tab")&&n.icon_rect_xywh==null&&!string.IsNullOrEmpty(n.label))Text(group,n.label,a[0],a[1],a[2],a[3],n.font_size,n.id=="PolicyRetry"?Color.white:ColorOf("#123A63",Color.black));
            if(n.icon_rect_xywh!=null){var q=n.icon_rect_xywh;Image(group,n.icon,q[0],q[1],q[2],q[3]);
                if(ResourceFolder=="UI04"&&n.label_baseline!=null){var p=n.label_baseline;bool back=n.id=="BackToServers";var label=Text(group,n.label,back?p[0]:p[0]-70,p[1]-n.font_size*1.15f,back?170:140,n.font_size*1.5f,n.font_size,n.id=="RandomName"?new Color(.07f,.23f,.39f):Color.white);if(back)label.alignment=TextAnchor.MiddleLeft;}
                else Text(group,n.label,a[0]-8,a[1]+96,112,32,n.font_size,Color.white);}
            if(n.type=="text_button")Text(group,n.label,a[0],a[1],a[2],a[3],n.font_size,ColorOf(n.color,Color.white));
            var hit=n.hit_rect??a;var area=Rect("Hit area",group,hit[0],hit[1],hit[2],hit[3]).gameObject.AddComponent<Image>();area.color=Color.clear;
            var b=area.gameObject.AddComponent<Button>();
            if(visual){b.targetGraphic=visual;b.transition=Selectable.Transition.SpriteSwap;var state=new SpriteState();state.pressedSprite=Load(n.pressed_asset);state.disabledSprite=Load(n.disabled_asset);b.spriteState=state;}
            else b.transition=Selectable.Transition.None;
            if(ResourceFolder=="UI01"||ResourceFolder=="UI02")b.gameObject.AddComponent<BootPressFeedback>().Bind(group.GetComponentsInChildren<Text>());
            b.onClick.AddListener(()=>Open(n.id));
        }
        public void RefreshLayout(){foreach(var action in resize)action();if(modal&&layoutUtility!=null)layoutUtility();}
        private void LateUpdate(){RefreshLayout();}
        private void Open(string id)
        {
            if(modal)return;
            if(ResourceFolder=="UI01"&&GetComponent<BootStatusPage>()&&GetComponent<BootStatusPage>().Handle(id))return;
            if(ResourceFolder=="UI01"&&id=="EnterButton"){ShowLogin();return;}
            if(ResourceFolder=="UI02"&&GetComponent<LoginPage>().Handle(id))return;
            if(ResourceFolder=="UI03"&&GetComponent<ServerSelectPage>().Handle(id))return;
            if(ResourceFolder=="UI04"&&GetComponent<CharacterPage>().Handle(id))return;
            if(ResourceFolder=="UI01"){OpenBootUtility(id);return;}
            string title="帮助中心",body="当前为本地开发版本，尚未连接登录和热更新服务。";
            if(id=="EnterButton"){title="登录流程待接入";body="启动页资源已就绪。下一步制作登录／协议页，当前不会执行真实登录。";}
            if(id=="Toolbar_settings"){title="设置";body="设置功能将在后续页面实现。";}
            if(id=="Toolbar_notice"){title="公告";body="公告服务尚未接入，暂无缓存公告。";}
            if(id=="Footer_agreement"){title="用户协议";body="正式用户协议尚未提供，当前无法确认或接受协议。";}
            if(id=="Footer_privacy"){title="隐私政策";body="正式隐私政策尚未提供，当前无法确认或接受政策。";}
            modal=Rect("Modal",canvas,0,0,canvas.rect.width,canvas.rect.height);modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;modal.offsetMin=modal.offsetMax=Vector2.zero;
            var shade=modal.gameObject.AddComponent<Image>();shade.color=new Color(0,0,0,.6f);
            var p=Rect("Dialog",modal,0,0,810,420);p.anchorMin=p.anchorMax=p.pivot=new Vector2(.5f,.5f);p.anchoredPosition=Vector2.zero;
            var bg=p.gameObject.AddComponent<Image>();bg.color=new Color(.98f,.99f,1);
            Text(p,title,40,40,730,70,40,new Color(.07f,.23f,.39f));Text(p,body,60,125,690,140,27,new Color(.36f,.47f,.57f));
            var close=Text(p,"返回",55,310,310,75,30,new Color(.07f,.23f,.39f));close.raycastTarget=true;close.gameObject.AddComponent<Button>().onClick.AddListener(()=>{Destroy(modal.gameObject);modal=null;});
            if(practice!=null&&(id=="Toolbar_help"||id=="Footer_help")){
                var dev=Text(p,"本地演练（开发）",420,310,335,75,27,new Color(.07f,.23f,.39f));dev.raycastTarget=true;dev.gameObject.AddComponent<Button>().onClick.AddListener(()=>practice());
            }
        }
        // UI01 utilities use existing artwork; production legal content is never invented.
        private Action layoutUtility;
        internal void OpenBootUtility(string id)
        {
            if(modal)return;
            bool settings=id=="Toolbar_settings";
            string heading=settings?"设置":id=="Toolbar_notice"?"公告":id=="Footer_agreement"?"用户协议":"隐私政策";
            string copy=settings?"减少动态会关闭启动页淡入和进度插值动画。本次启动有效，不影响资源检查。":id=="Toolbar_notice"?"公告服务尚未接入，暂无缓存公告。维护说明会在收到服务器响应后显示。":id=="Footer_agreement"?"正式用户协议尚未提供，当前无法确认或接受协议。":"正式隐私政策尚未提供，当前无法确认或接受政策。";
            modal=Rect("Modal",canvas,0,0,canvas.rect.width,canvas.rect.height);
            modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;modal.offsetMin=modal.offsetMax=Vector2.zero;
            modal.gameObject.AddComponent<Image>().color=new Color(0,0,0,.48f);
            var panel=Rect("Dialog",modal,0,0,810,420);panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;
            var texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI01/panel_dialog");
            var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,Vector4.one*180);allocated.Add(sprite);
            var plate=panel.gameObject.AddComponent<Image>();plate.sprite=sprite;plate.type=UnityEngine.UI.Image.Type.Sliced;
            var title=Text(panel,heading,0,0,1,1,32,new Color(.07f,.23f,.39f));title.name="Title";
            var view=Rect("Viewport",panel,0,0,1,1);view.gameObject.AddComponent<RectMask2D>();view.gameObject.AddComponent<Image>().color=Color.clear;
            var body=Text(view,copy,0,0,1,1,24,new Color(.36f,.47f,.57f));body.name="Body";body.alignment=TextAnchor.UpperLeft;
            title.font=body.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");
            var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.viewport=view;scroll.content=body.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=36;
            var close=UtilityButton(panel,"返回",()=>{var old=modal;modal=null;layoutUtility=null;old.gameObject.SetActive(false);if(Application.isPlaying)Destroy(old.gameObject);else DestroyImmediate(old.gameObject);});close.name="Close";
            Button toggle=null;
            if(settings){toggle=UtilityButton(panel,"",()=>{var status=GetComponent<BootStatusPage>();if(status){status.ReduceMotion=!status.ReduceMotion;status.TickMotion(0);}UpdateMotionLabel(toggle);});toggle.name="Reduce motion";UpdateMotionLabel(toggle);}
            layoutUtility=()=>{
                float scale=Mathf.Min(Screen.width/Mathf.Max(1,canvas.rect.width),Screen.height/Mathf.Max(1,canvas.rect.height));
                float density=Application.isMobilePlatform&&Screen.dpi>0?Mathf.Clamp(Screen.dpi/160f,1,4):1;
                float sx=canvas.rect.width/Mathf.Max(1,Screen.width),sy=canvas.rect.height/Mathf.Max(1,Screen.height);
                float unit=Mathf.Max(1,Mathf.Min(sx,sy)*density);var safe=Screen.safeArea;
                float w=safe.width*sx/unit,h=safe.height*sy/unit;
                bool compact=canvas.rect.width<810||24*scale/density<16;float pw=Mathf.Min(810,w-24),ph=Mathf.Min(420,h-32);
                if(!compact){unit=1;pw=Mathf.Min(810,canvas.rect.width-32);ph=Mathf.Min(420,canvas.rect.height-32);}
                panel.localScale=Vector3.one*unit;panel.sizeDelta=new Vector2(pw,ph);
                panel.anchoredPosition=compact?new Vector2((safe.center.x-Screen.width/2f)*sx,(safe.center.y-Screen.height/2f)*sy):Vector2.zero;
                UtilityPlace(title.rectTransform,24,20,pw-48,44);title.fontSize=compact?24:32;
                UtilityPlace(view,24,78,pw-48,Mathf.Max(44,ph-(settings?214:156)));body.fontSize=compact?16:24;
                body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,view.rect.width);
                body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(view.rect.height,body.preferredHeight+12));
                UtilityPlace(close.GetComponent<RectTransform>(),24,ph-68,pw-48,48);
                if(toggle)UtilityPlace(toggle.GetComponent<RectTransform>(),24,ph-128,pw-48,48);
            };
            layoutUtility();
        }
        private void UpdateMotionLabel(Button button){var status=GetComponent<BootStatusPage>();button.GetComponentInChildren<Text>().text="减少动态："+(status&&status.ReduceMotion?"开启":"关闭");}
        private Button UtilityButton(Transform parent,string caption,Action action){
            var hit=Rect("Button",parent,0,0,1,48);hit.gameObject.AddComponent<Image>().color=Color.clear;var button=hit.gameObject.AddComponent<Button>();
            var art=Image(hit,"btn_secondary_normal.png",0,0,1,48);art.preserveAspect=true;art.rectTransform.pivot=new Vector2(.5f,.5f);art.rectTransform.anchorMin=Vector2.zero;art.rectTransform.anchorMax=Vector2.one;art.rectTransform.offsetMin=art.rectTransform.offsetMax=Vector2.zero;
            button.targetGraphic=art;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{pressedSprite=Load("btn_secondary_pressed.png")};
            var label=Text(hit,caption,0,0,1,48,18,new Color(.07f,.23f,.39f));label.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            button.gameObject.AddComponent<BootPressFeedback>().Bind(new[]{label});button.onClick.AddListener(()=>action());return button;
        }
        private static void UtilityPlace(RectTransform rect,float x,float y,float w,float h){rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        private void OnDestroy(){foreach(var s in allocated)if(s)Destroy(s);}
    }
}
