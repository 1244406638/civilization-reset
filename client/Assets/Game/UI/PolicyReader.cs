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
        public void ConfigureStatus(string status,bool canRetry,string backLabel="返回登录",string retryLabel="重试",bool dialog=false){isDialog=dialog;subtitle.text=status;failed=canRetry;retry.gameObject.SetActive(canRetry);back.GetComponentInChildren<Text>().text=backLabel;retry.GetComponentInChildren<Text>().text=retryLabel;}
        private readonly Image panelImage;
        private readonly Sprite panelSprite;
        private readonly Scrollbar bar;
        private readonly Dictionary<string,Reading> positions=new Dictionary<string,Reading>();
        private string document;
        private sealed class Reading {public string Body,Version;public float Position=1;}
        private Vector2 size;private bool compact,failed,isDialog,lastDialog;
        public PolicyReader(Transform parent,Action close,Action retryAction)
        {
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
            Skin(back,parent.Find("PolicyBack")??parent.Find("UnavailableReturn")??parent.Find("Tab_recommended"));Skin(retry,parent.Find("PolicyRetry"));retry.GetComponentInChildren<Text>().color=Color.white;
            Root.gameObject.SetActive(false);
        }
        private static void Skin(RectTransform target,Transform source){if(!source)return;var image=target.GetComponent<Image>();image.sprite=source.GetComponentInChildren<Image>(true).sprite;image.color=Color.white;var button=target.GetComponent<Button>();var original=source.GetComponentInChildren<Button>(true);if(original){button.transition=Selectable.Transition.SpriteSwap;button.spriteState=original.spriteState;}target.GetComponentInChildren<Text>().color=new Color(.07f,.23f,.39f);target.gameObject.AddComponent<BootPressFeedback>().Bind(target.GetComponentsInChildren<Text>());}
        private static Text Label(string name,Transform parent,int fontSize){var t=ServerListView.Rect(name,parent,0,0,1,1).gameObject.AddComponent<Text>();t.font=Resources.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=fontSize;t.color=new Color(.07f,.23f,.39f);t.supportRichText=false;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        private static void Place(RectTransform r,float x,float y,float w,float h){r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public void Open(string title,string body,string version,bool development)
        {
            Save();isDialog=false;back.GetComponentInChildren<Text>().text="返回登录";retry.GetComponentInChildren<Text>().text="重试";Reading reading;if(!positions.TryGetValue(title,out reading)||reading.Body!=body||reading.Version!=version){reading=new Reading{Body=body,Version=version};positions[title]=reading;}
            failed=!development;retry.gameObject.SetActive(failed);document=title;heading.text=title;subtitle.text=development?"仅本地测试 · 非正式协议":"正式协议尚未配置";Body.text=body??"";
            Root.gameObject.SetActive(true);Root.SetAsLastSibling();Reflow();Scroll.StopMovement();Scroll.verticalNormalizedPosition=reading.Position;SyncBar();
        }
        public void Close(){Save();Root.gameObject.SetActive(false);}
        private void Save(){if(document!=null&&Root.gameObject.activeSelf)positions[document].Position=Scroll.verticalNormalizedPosition;}
        public void Layout(bool small,float w,float h,Vector2 origin,float unit,Vector2 canvasSize)
        {
            Root.anchoredPosition=Vector2.zero;Root.localScale=Vector3.one;Root.sizeDelta=canvasSize;
            var next=new Vector2(w,h);float position=Scroll.verticalNormalizedPosition;
            bool changed=size!=next||compact!=small||lastDialog!=isDialog;lastDialog=isDialog;size=next;compact=small;
            float pw=small?w-16:Mathf.Min(isDialog?960:1196,w-32),ph=small?h-16:Mathf.Min(isDialog?575:864,h-32);
            panelImage.sprite=small?null:panelSprite;panelImage.type=small?Image.Type.Simple:Image.Type.Sliced;panelImage.color=small?new Color(.96f,.98f,1,1):Color.white;
            panel.localScale=Vector3.one*unit;Place(panel,origin.x+(w-pw)*unit/2,-origin.y+(h-ph)*unit/2,pw,ph);
            float pad=small?16:88,top=small?80:isDialog?170:199,bottom=small?76:isDialog?140:191;
            heading.alignment=subtitle.alignment=small?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;heading.fontSize=small?22:36;subtitle.fontSize=small?14:20;Body.fontSize=small?16:25;
            Place(heading.rectTransform,small?pad:88,small?12:70,pw-2*pad,44);Place(subtitle.rectTransform,small?pad:88,small?48:124,pw-2*pad,30);
            Place(viewport,pad,top,pw-2*pad-52,Mathf.Max(44,ph-top-bottom));Place(track,pw-pad-44,top,44,viewport.rect.height);
            float bw=small?Mathf.Min(260,(pw-48)/2):324,bh=small?48:72,total=failed?bw*2+16:bw;Place(back,(pw-total)/2,ph-(small?60:126),bw,bh);Place(retry,(pw-total)/2+bw+16,ph-(small?60:126),bw,bh);Place(back.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);Place(retry.GetComponentInChildren<Text>().rectTransform,0,0,bw,bh);
            if(changed){Reflow();Scroll.StopMovement();Scroll.verticalNormalizedPosition=position;SyncBar();}
        }
        private void SyncBar(){track.gameObject.SetActive(content.rect.height>viewport.rect.height+1);bar.size=Mathf.Clamp01(viewport.rect.height/Mathf.Max(1,content.rect.height));bar.SetValueWithoutNotify(Scroll.verticalNormalizedPosition);}
        private void Reflow(){float width=Mathf.Max(1,viewport.rect.width);Body.rectTransform.sizeDelta=new Vector2(width,1);float height=Mathf.Max(viewport.rect.height,Body.preferredHeight+16);content.sizeDelta=new Vector2(width,height);Body.rectTransform.sizeDelta=new Vector2(width,height);Canvas.ForceUpdateCanvases();SyncBar();}
    }
}
