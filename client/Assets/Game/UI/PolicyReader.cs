using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    // Plain text only. Reading position belongs to this page and this exact document.
    public sealed class PolicyReader
    {
        public readonly RectTransform Root;
        public readonly ScrollRect Scroll;
        public readonly Text Body;
        private readonly RectTransform panel,viewport,content,track,back,retry;
        private readonly Text heading,subtitle;
        public void ConfigureStatus(string status,bool canRetry,string backLabel="返回登录",string retryLabel="重试",bool dialog=false,bool policy=false){layoutDirty=true;policyStatus=policy;isDialog=dialog;subtitle.text=status;failed=canRetry;retry.gameObject.SetActive(canRetry);back.GetComponentInChildren<Text>().text=backLabel;retry.GetComponentInChildren<Text>().text=retryLabel;}
        private readonly Image panelImage;
        private readonly bool loginReference;
        private RectTransform networkBadge,headerClose;
        private Image policyIcon;private Text policyStateTitle;private bool policyStatus;
        private readonly Sprite panelSprite;
        private readonly Scrollbar bar;
        private readonly Dictionary<string,Reading> positions=new Dictionary<string,Reading>();
        private string document;
        private sealed class Reading {public string Body,Version;public float Position=1;}
        private Vector2 size;private bool compact,failed,isDialog,lastDialog,layoutDirty=true;
        public PolicyReader(Transform parent,Action close,Action retryAction)
        {
            var boot=parent.GetComponent<BootPage>();loginReference=boot&&boot.ResourceFolder=="UI02";
            Root=ServerListView.Rect("Policy reader",parent,0,0,1,1);var scrim=Root.gameObject.AddComponent<Image>();scrim.color=new Color(0,0,0,.75f);
            panel=ServerListView.Rect("Panel",Root,0,0,1,1);panelImage=panel.gameObject.AddComponent<Image>();panelImage.color=new Color(.96f,.98f,1,1);
            var original=parent.Find("PolicyPanel")??parent.Find("ModalPanel")??parent.Find("ServerPanel");if(original)panelSprite=original.GetComponentInChildren<Image>(true).sprite;
            heading=Label("Heading",panel,24);subtitle=Label("Subtitle",panel,16);
            viewport=ServerListView.Rect("Viewport",panel,0,0,1,1);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            content=ServerListView.Rect("Content",viewport,0,0,1,1);Body=Label("Plain document",content,25);
            Scroll=viewport.gameObject.AddComponent<ScrollRect>();Scroll.viewport=viewport;Scroll.content=content;Scroll.horizontal=false;Scroll.movementType=ScrollRect.MovementType.Clamped;Scroll.scrollSensitivity=40;
            track=ServerListView.Rect("Scrollbar",panel,0,0,44,1);track.gameObject.AddComponent<Image>().color=new Color(.07f,.23f,.39f,.12f);
            var handle=ServerListView.Rect("Handle",track,0,0,44,1);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.sizeDelta=Vector2.zero;var thumb=handle.gameObject.AddComponent<Image>();thumb.color=new Color(.2f,.45f,.65f,1);
            bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=thumb;bar.direction=Scrollbar.Direction.BottomToTop;Scroll.verticalScrollbar=bar;
            back=ServerListView.Rect("Return",panel,0,0,180,48);back.gameObject.AddComponent<Image>().color=new Color(.08f,.28f,.46f,1);var button=back.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>close());
            var caption=Label("Label",back,18);caption.color=Color.white;caption.alignment=TextAnchor.MiddleCenter;caption.text="返回登录";Place(caption.rectTransform,0,0,180,48);
            retry=ServerListView.Rect("Retry",panel,0,0,88,48);retry.gameObject.AddComponent<Image>().color=new Color(.08f,.28f,.46f,1);retry.gameObject.AddComponent<Button>().onClick.AddListener(()=>retryAction());
            var retryText=Label("Label",retry,18);retryText.color=Color.white;retryText.alignment=TextAnchor.MiddleCenter;retryText.text="重试";Place(retryText.rectTransform,0,0,88,48);
            Skin(back,parent.Find("PolicyBack")??parent.Find("UnavailableReturn")??parent.Find("Tab_recommended")??parent.Find("Appearance_male"));Skin(retry,parent.Find("PolicyRetry")??parent.Find("ListRetry")??parent.Find("leave_confirm_right")??parent.Find("PrimaryAction"));retry.GetComponentInChildren<Text>().color=Color.white;
            track.GetComponent<Image>().color=Color.clear;thumb.color=Color.clear;
                var rail=ServerListView.Rect("Visual rail",track,16,0,12,1).gameObject.AddComponent<Image>();rail.color=new Color(.07f,.23f,.39f,.12f);rail.raycastTarget=false;rail.rectTransform.anchorMin=Vector2.zero;rail.rectTransform.anchorMax=new Vector2(0,1);rail.rectTransform.offsetMin=new Vector2(16,0);rail.rectTransform.offsetMax=new Vector2(28,0);
                var grip=ServerListView.Rect("Visual thumb",handle,16,0,12,1).gameObject.AddComponent<Image>();grip.color=new Color(.2f,.45f,.65f,1);grip.raycastTarget=false;grip.rectTransform.anchorMin=Vector2.zero;grip.rectTransform.anchorMax=new Vector2(0,1);grip.rectTransform.offsetMin=new Vector2(16,0);grip.rectTransform.offsetMax=new Vector2(28,0);bar.targetGraphic=grip;
            if(loginReference){PreserveButton(back);PreserveButton(retry);
                scrim.color=new Color(0,0,0,.48f);
                networkBadge=ServerListView.Rect("Network badge",panel,426,76,108,108);var badge=networkBadge.gameObject.AddComponent<Image>();badge.sprite=parent.Find("Toolbar_settings").GetComponentInChildren<Image>(true).sprite;badge.preserveAspect=true;badge.raycastTarget=false;
                var icon=ServerListView.Rect("Icon",networkBadge,26,26,56,56).gameObject.AddComponent<Image>();icon.sprite=parent.Find("PolicyErrorIcon").GetComponentInChildren<Image>(true).sprite;icon.preserveAspect=true;icon.raycastTarget=false;
                policyStateTitle=Label("Policy state title",panel,32);policyStateTitle.alignment=TextAnchor.UpperCenter;policyIcon=ServerListView.Rect("Policy network icon",panel,562,290,72,72).gameObject.AddComponent<Image>();policyIcon.sprite=icon.sprite;policyIcon.color=new Color(.07f,.23f,.39f);policyIcon.preserveAspect=true;policyIcon.raycastTarget=false;
                headerClose=ServerListView.Rect("Close document",panel,1054,47,104,104);headerClose.gameObject.AddComponent<Image>().color=Color.clear;var x=headerClose.gameObject.AddComponent<Button>();x.onClick.AddListener(()=>close());
                var source=parent.Find("PolicyClose");var images=source.GetComponentsInChildren<Image>(true);var baseImage=ServerListView.Rect("Artwork",headerClose,14,13,76,76).gameObject.AddComponent<Image>();baseImage.sprite=images[0].sprite;baseImage.preserveAspect=true;baseImage.raycastTarget=false;x.targetGraphic=baseImage;x.transition=Selectable.Transition.SpriteSwap;x.spriteState=source.GetComponentInChildren<Button>(true).spriteState;
                var cross=ServerListView.Rect("Icon",headerClose,35,34,34,34).gameObject.AddComponent<Image>();cross.sprite=images[1].sprite;cross.preserveAspect=true;cross.raycastTarget=false;
            }
            if(boot&&(boot.ResourceFolder=="UI03"||boot.ResourceFolder=="UI04")){PreserveButton(back);PreserveButton(retry);}
            Root.gameObject.SetActive(false);
        }
        private static void Skin(RectTransform target,Transform source){if(!source)return;var image=target.GetComponent<Image>();image.sprite=source.GetComponentInChildren<Image>(true).sprite;image.color=Color.white;var button=target.GetComponent<Button>();var original=source.GetComponentInChildren<Button>(true);if(original){button.transition=Selectable.Transition.SpriteSwap;button.spriteState=original.spriteState;}target.GetComponentInChildren<Text>().color=new Color(.07f,.23f,.39f);target.gameObject.AddComponent<BootPressFeedback>().Bind(target.GetComponentsInChildren<Text>());}
        private static void PreserveButton(RectTransform rect){
            var button=rect.GetComponent<Button>();var source=rect.GetComponent<Image>();var art=ServerListView.Rect("Artwork",rect,0,0,1,1).gameObject.AddComponent<Image>();art.sprite=source.sprite;art.color=source.color;art.preserveAspect=true;art.raycastTarget=false;art.rectTransform.pivot=new Vector2(.5f,.5f);art.rectTransform.anchorMin=Vector2.zero;art.rectTransform.anchorMax=Vector2.one;art.rectTransform.offsetMin=art.rectTransform.offsetMax=Vector2.zero;art.transform.SetAsFirstSibling();source.color=Color.clear;button.targetGraphic=art;
        }
        private static void ReferenceLabel(Text label,int size,float baseline,bool bold){
            label.fontSize=size;label.font=CivilizationReset.Content.ContentAssets.Load<Font>(bold?"GameUI/LobbyChineseBold":"GameUI/LobbyChineseRegular");label.fontStyle=FontStyle.Normal;
            var effect=label.GetComponent<BootTextSpacing>();if(!effect)effect=label.gameObject.AddComponent<BootTextSpacing>();effect.AlignBaseline=true;effect.BaselineFromTop=baseline;label.SetVerticesDirty();
        }
        private static Text Label(string name,Transform parent,int fontSize){var t=ServerListView.Rect(name,parent,0,0,1,1).gameObject.AddComponent<Text>();t.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=fontSize;t.color=new Color(.07f,.23f,.39f);t.supportRichText=false;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        private static void Place(RectTransform r,float x,float y,float w,float h){r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public void Open(string title,string body,string version,bool development)
        {
            Save();layoutDirty=true;isDialog=false;policyStatus=!development;back.GetComponentInChildren<Text>().text="返回登录";retry.GetComponentInChildren<Text>().text="重试";Reading reading;if(!positions.TryGetValue(title,out reading)||reading.Body!=body||reading.Version!=version){reading=new Reading{Body=body,Version=version};positions[title]=reading;}
            failed=!development;retry.gameObject.SetActive(failed);document=title;heading.text=title;subtitle.text=development?"仅本地测试 · 非正式协议":"正式协议尚未配置";Body.text=body??"";
            Root.gameObject.SetActive(true);Root.SetAsLastSibling();Reflow();Scroll.StopMovement();Scroll.verticalNormalizedPosition=reading.Position;SyncBar();
        }
        public void Close(){Save();Root.gameObject.SetActive(false);}
        private void Save(){if(document!=null&&Root.gameObject.activeSelf)positions[document].Position=Scroll.verticalNormalizedPosition;}
        public void Layout(bool small,float w,float h,Vector2 origin,float unit,Vector2 canvasSize)
        {
            Root.anchoredPosition=Vector2.zero;Root.localScale=Vector3.one;Root.sizeDelta=canvasSize;
            var next=new Vector2(w,h);float position=Scroll.verticalNormalizedPosition;
            bool changed=layoutDirty||size!=next||compact!=small||lastDialog!=isDialog;layoutDirty=false;lastDialog=isDialog;size=next;compact=small;
            float pw=small?w-16:Mathf.Min(isDialog?960:1196,w-32),ph=small?Mathf.Min(h-16,(isDialog||policyStatus)?420:h-16):Mathf.Min(isDialog?575:864,h-32);
            panelImage.sprite=panelSprite;panelImage.type=Image.Type.Sliced;panelImage.color=panelSprite?Color.white:new Color(.96f,.98f,1,1);
            panel.localScale=Vector3.one*unit;Place(panel,origin.x+(w-pw)*unit/2,-origin.y+(h-ph)*unit/2,pw,ph);
            if(loginReference&&!small&&!isDialog)panel.anchoredPosition+=new Vector2(0,-12*unit);
            bool stacked=small&&w<480&&failed;
            float pad=small?64:88,top=small?128:isDialog?170:199,bottom=small?(stacked?176:94):isDialog?140:191;
            heading.alignment=subtitle.alignment=TextAnchor.MiddleCenter;heading.fontSize=small?22:36;subtitle.fontSize=small?14:20;Body.fontSize=small?16:25;
            Place(heading.rectTransform,small?pad:88,small?52:70,pw-2*pad,small?44:64);Place(subtitle.rectTransform,small?pad:88,small?92:140,pw-2*pad,30);
            Place(viewport,pad,top,pw-2*pad-52,Mathf.Max(44,ph-top-bottom));Place(track,pw-pad-44,top,44,viewport.rect.height);
            float bw=small?Mathf.Min(220,(pw-96)/2):324,bh=small?48:72,total=failed?bw*2+16:bw;Place(back,(pw-total)/2,ph-(small?88:126),bw,bh);Place(retry,(pw-total)/2+bw+16,ph-(small?88:126),bw,bh);Place(back.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);Place(retry.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);
            if(stacked){bw=Mathf.Min(220,pw-96);Place(back,(pw-bw)/2,ph-152,bw,bh);Place(retry,(pw-bw)/2,ph-96,bw,bh);Place(back.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);Place(retry.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);}
            if(loginReference){
                foreach(var text in new[]{heading,subtitle,Body,back.GetComponentInChildren<Text>(),retry.GetComponentInChildren<Text>()}){var effect=text.GetComponent<BootTextSpacing>();if(effect)effect.AlignBaseline=false;}
                back.GetComponentInChildren<Text>().fontSize=retry.GetComponentInChildren<Text>().fontSize=small?18:27;
                Body.lineSpacing=small||isDialog?1:1.17f;
                policyStateTitle.gameObject.SetActive(policyStatus&&!small);policyIcon.gameObject.SetActive(policyStatus&&failed&&!small);
                networkBadge.gameObject.SetActive(isDialog&&!small);headerClose.gameObject.SetActive(!isDialog);
                Place(headerClose,small?pw-60:1054,small?12:47,small?44:104,small?44:104);
                foreach(RectTransform child in headerClose){child.localScale=Vector3.one*(small?44f/104:1);child.anchoredPosition=child.name=="Artwork"?new Vector2(14,-13)*(small?44f/104:1):new Vector2(35,-34)*(small?44f/104:1);}
                if(small)heading.rectTransform.sizeDelta=new Vector2(pw-92,44);
                if(!small){
                    Place(heading.rectTransform,88,isDialog?180:70,pw-176,64);ReferenceLabel(heading,isDialog?42:44,isDialog?52:57,false);
                    Place(subtitle.rectTransform,88,isDialog?301:124,pw-176,40);ReferenceLabel(subtitle,22,isDialog?28:42,false);
                    if(isDialog){Place(viewport,88,254,pw-176,52);Place(track,pw-68,254,44,52);Body.alignment=TextAnchor.UpperCenter;Place(back,(pw-total)/2,402,bw,bh);Place(retry,(pw-total)/2+bw+16,402,bw,bh);ReferenceLabel(Body,27,33,false);}
                    else {Body.alignment=TextAnchor.UpperLeft;ReferenceLabel(Body,25,35,false);}
                    if(policyStatus){
                        Place(policyStateTitle.rectTransform,188,376,pw-376,54);policyStateTitle.text=failed?"协议暂时无法加载":"正在加载协议";ReferenceLabel(policyStateTitle,32,44,false);
                        Place(viewport,188,435,pw-376,70);Body.alignment=TextAnchor.UpperCenter;ReferenceLabel(Body,25,30,false);
                        Place(back,(pw-bw)/2,726,bw,72);Place(retry,(pw-bw)/2,519,bw,83);
                    }
                    ReferenceLabel(back.GetComponentInChildren<Text>(),27,46,false);ReferenceLabel(retry.GetComponentInChildren<Text>(),27,46,false);
                }else Body.alignment=TextAnchor.UpperLeft;
            }
            if(changed){Reflow();Scroll.StopMovement();Scroll.verticalNormalizedPosition=position;SyncBar();}
        }
        private void SyncBar(){track.gameObject.SetActive(content.rect.height>viewport.rect.height+1);bar.size=Mathf.Clamp01(viewport.rect.height/Mathf.Max(1,content.rect.height));bar.SetValueWithoutNotify(Scroll.verticalNormalizedPosition);}
        private void Reflow(){float width=Mathf.Max(1,viewport.rect.width);Body.rectTransform.sizeDelta=new Vector2(width,1);float height=Mathf.Max(viewport.rect.height,Body.preferredHeight+(isDialog?0:16));content.sizeDelta=new Vector2(width,height);Body.rectTransform.sizeDelta=new Vector2(width,height);Canvas.ForceUpdateCanvases();SyncBar();}
    }
}
