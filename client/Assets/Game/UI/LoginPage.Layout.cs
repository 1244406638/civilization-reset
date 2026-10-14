using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class LoginPage
    {
        private PolicyReader reader;
        private RectTransform compactRoot;
        private Vector2 compactSize;
        private readonly Dictionary<Transform,Vector3> originalScales=new Dictionary<Transform,Vector3>();
        private readonly Dictionary<string,Button> compactButtons=new Dictionary<string,Button>();
        private RectTransform spinner;
        private Text compactHint,compactConsent,compactLogin;
        private readonly Dictionary<string,Sprite> compactArt=new Dictionary<string,Sprite>();
        private Sprite CompactArt(string key){Sprite sprite;if(compactArt.TryGetValue(key,out sprite))return sprite;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI02/"+key);sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,key=="panel_celestial"?new Vector4(300,240,320,220):Vector4.zero);compactArt[key]=sprite;return sprite;}
        private void DisposeCompactArt(){foreach(var sprite in compactArt.Values)if(sprite)Remove(sprite);compactArt.Clear();}
        private static void Remove(Sprite sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}

        public void TickActivity(float time){if(spinner)spinner.localRotation=Quaternion.Euler(0,0,ReduceMotion?0:-time*360);}
        private void LateUpdate(){if(prepared){RefreshLayout();TickActivity(Time.unscaledTime);}}
        private void RefreshLayout(){
            if(reader==null||!isActiveAndEnabled)return;var parent=(RectTransform)transform;var safe=Screen.safeArea;
            float density=MobileLayout.Density;
            float scale=Mathf.Min(Screen.width/Mathf.Max(1,parent.rect.width),Screen.height/Mathf.Max(1,parent.rect.height));
            float unit=Mathf.Min(parent.rect.width/Mathf.Max(1,Screen.width),parent.rect.height/Mathf.Max(1,Screen.height))*density;
            LayoutForSize(25*scale/density<14,safe.width/density,safe.height/density,new Vector2(safe.x*parent.rect.width/Mathf.Max(1,Screen.width),-(Screen.height-safe.yMax)*parent.rect.height/Mathf.Max(1,Screen.height)),unit);
        }
        private static Text CompactText(Transform parent,string value,float x,float y,float w,float h,int size){var t=ServerListView.Rect("Label",parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=size;t.text=value;t.supportRichText=false;t.raycastTarget=false;t.color=new Color(.07f,.23f,.39f);t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        private Text CompactButton(string id,string title,float x,float y,float w,float h){
            var rect=ServerListView.Rect(id,compactRoot,x,y,w,h);rect.gameObject.AddComponent<Image>().color=Color.clear;var b=rect.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>Handle(id));compactButtons[id]=b;
            string key=id.StartsWith("Toolbar_")?"btn_icon":id=="LoginButton"?"btn_compact":"btn_secondary";
            var art=ServerListView.Rect("Artwork",rect,0,0,w,h).gameObject.AddComponent<Image>();art.sprite=CompactArt(key+"_normal");art.preserveAspect=true;art.raycastTarget=false;art.rectTransform.pivot=new Vector2(.5f,.5f);art.rectTransform.anchorMin=Vector2.zero;art.rectTransform.anchorMax=Vector2.one;art.rectTransform.offsetMin=art.rectTransform.offsetMax=Vector2.zero;
            b.targetGraphic=art;b.transition=Selectable.Transition.SpriteSwap;b.spriteState=new SpriteState{pressedSprite=CompactArt(key+"_pressed")};
            var text=CompactText(rect,title,4,0,w-8,h,18);text.color=id=="LoginButton"||id.StartsWith("Toolbar_")?Color.white:new Color(.07f,.23f,.39f);
            if(id=="ConsentCheckbox")art.gameObject.SetActive(false);
            rect.gameObject.AddComponent<BootPressFeedback>().Bind(new[]{text});return text;
        }
        public void LayoutForSize(bool small,float w,float h,Vector2 origin,float unit){
            if(reader==null||!isActiveAndEnabled)return;
            var account=GetComponent<DesktopLoginPage>();
            if(!small){foreach(var pair in originalScales)if(pair.Key)pair.Key.localScale=pair.Value;originalScales.Clear();if(compactRoot){compactRoot.gameObject.SetActive(false);Remove(compactRoot.gameObject);compactRoot=null;compactButtons.Clear();}}
            else {
                if(!compactRoot||compactSize!=new Vector2(w,h)){
                    if(compactRoot){compactRoot.gameObject.SetActive(false);Remove(compactRoot.gameObject);}compactButtons.Clear();compactSize=new Vector2(w,h);
                    bool landscape=w>=560&&w>h;
                    float panelW=landscape?Mathf.Min(w*.51f,470):Mathf.Min(w-24,620);
                    compactRoot=ServerListView.Rect("Compact login",transform,0,0,landscape?w:panelW,landscape?h:320);
                    float px=landscape?w-panelW-52:0,py=landscape?Mathf.Max(90,h-260):0;
                    var plate=ServerListView.Rect("Login panel",compactRoot,px,py,panelW,landscape?248:320).gameObject.AddComponent<Image>();plate.sprite=CompactArt("panel_celestial");plate.type=Image.Type.Sliced;plate.pixelsPerUnitMultiplier=landscape?3:1;plate.raycastTarget=false;
                    float cw=panelW-48,left=px+24;
                    CompactText(compactRoot,"准备好，逆转这一局",left,py+(landscape?22:62),cw,30,20);
                    compactHint=CompactText(compactRoot,"",left,py+(landscape?54:94),cw,26,14);
                    compactLogin=CompactButton("LoginButton","一键登录",left,py+(landscape?82:122),cw,landscape?64:52);
                    compactConsent=CompactButton("ConsentCheckbox","□ 我已阅读并同意",left,py+(landscape?145:174),cw,44);
                    float half=(cw-8)/2;CompactButton("TermsLink","用户协议",left,py+(landscape?190:218),half,44);CompactButton("PrivacyLink","隐私政策",left+half+8,py+(landscape?190:218),half,44);
                    if(landscape){
                        var logo=ServerListView.Rect("Brand",compactRoot,px+20,4,panelW-40,Mathf.Max(80,py-8)).gameObject.AddComponent<Image>();logo.sprite=CompactArt("logo_game");logo.preserveAspect=true;logo.raycastTarget=false;
                        CompactText(compactRoot,"在崩塌的文明之间\n寻找新的可能。",16,18,Mathf.Max(180,px-32),60,20).color=Color.white;
                        string[] ids={"Toolbar_settings","Toolbar_notice","Toolbar_help"};string[] captions={"设置","公告","帮助"};
                        for(int i=0;i<3;i++)CompactButton(ids[i],captions[i],w-48,8+i*56,44,48);
                        var art=compactButtons["LoginButton"].targetGraphic as Image;art.sprite=CompactArt("btn_primary_normal");compactButtons["LoginButton"].spriteState=new SpriteState{pressedSprite=CompactArt("btn_primary_pressed")};
                        compactLogin.rectTransform.anchoredPosition+=new Vector2(cw*.07f,0);compactLogin.rectTransform.sizeDelta-=new Vector2(cw*.14f,0);
                    }
                }
                foreach(Transform child in transform){if((account&&account.OwnsOverlay(child))||child==compactRoot||child==reader.Root||child==spinner||child.name=="Background"||child.name=="FooterShade")continue;if(!originalScales.ContainsKey(child))originalScales[child]=child.localScale;child.localScale=Vector3.zero;}
                bool landscapeLayout=w>=560&&w>h;float fit=landscapeLayout?1:Mathf.Min(1,(h-24)/320f);
                compactRoot.anchoredPosition=origin+new Vector2((w-compactRoot.sizeDelta.x*fit)*unit/2,landscapeLayout?0:-(h-320*fit)*unit/2);compactRoot.localScale=Vector3.one*unit*fit;
                var source=transform.Find("StatusHint");compactHint.text=source?source.GetComponentInChildren<Text>(true).text:"";
                if(source)compactHint.color=source.GetComponentInChildren<Text>(true).color.r>.5f?new Color(.65f,.27f,.18f):new Color(.07f,.23f,.39f);
                bool consent=previewConsent,busy=waiting;string login="一键登录";
#if UNITY_EDITOR
                var test=GetComponent<LocalApiTest>();if(test){consent=test.HasConsent;busy=waiting||test.IsBusy;login="测试登录";}
#endif
                compactConsent.color=consentAttention?new Color(.65f,.27f,.18f):new Color(.07f,.23f,.39f);
                compactConsent.text=consent?"已勾选：我已阅读并同意":"未勾选：我已阅读并同意";var label=transform.Find("LoginLabel");compactLogin.text=label?label.GetComponentInChildren<Text>(true).text:(busy?"请稍候…":login);
                foreach(var button in compactButtons.Values)button.interactable=!policyOpen&&!busy&&!(account&&account.IsOpen);
            }
            if(!spinner){spinner=ServerListView.Rect("Login activity",transform,0,0,32,32);for(int i=0;i<8;i++){var tick=ServerListView.Rect("Tick",spinner,16+Mathf.Sin(i*Mathf.PI/4)*12,-16-Mathf.Cos(i*Mathf.PI/4)*12,3,7);var image=tick.gameObject.AddComponent<Image>();image.color=new Color(.35f,.7f,1,(i+1)/8f);image.raycastTarget=false;}}
            spinner.gameObject.SetActive(waiting&&!policyOpen);spinner.localScale=Vector3.one*unit;spinner.anchoredPosition=origin+new Vector2((small?w/2+Mathf.Min(w-32,520)/2-36:(w-1920)/2+1530)*unit,-(small?(h-Mathf.Min(h-16,400))/2+170:(h-1080)/2+700)*unit);spinner.SetAsLastSibling();
            reader.Layout(small,w,h,origin,unit,((RectTransform)transform).rect.size);if(account)account.LayoutOverlay();if(policyOpen)reader.Root.SetAsLastSibling();
        }
        private static void Remove(GameObject go){if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);}
    }
}
