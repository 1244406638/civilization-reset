using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class MatchView
    {
        private bool compact;
        private Vector2 safeSize=new Vector2(1920,1080),safeOrigin;
        private float logicalUnit=1;
        // Owner supplies safe logical dimensions on viewport changes; no network or state changes.
        public void SetViewport(bool small,float width,float height,Vector2 origin,float unit=1){
            if(disposed)return;if(width<=0||height<=0||unit<=0)throw new ArgumentOutOfRangeException();
            var size=new Vector2(width,height);if(compact==small&&safeSize==size&&safeOrigin==origin&&logicalUnit==unit)return;
            compact=small;safeSize=size;safeOrigin=origin;logicalUnit=unit;
            root.localScale=small?Vector3.one*unit:Vector3.one;root.anchoredPosition=small?origin:Vector2.zero;root.sizeDelta=small?size:new Vector2(1920,1080);Redraw();
        }
        private Text CompactText(string id,Transform parent,string value,float x,float y,float w,float h,int size){
            var text=ServerListView.Rect(id,parent,x,y,w,h).gameObject.AddComponent<Text>();text.font=regular;text.fontSize=size;text.color=Color.white;text.text=value;text.supportRichText=false;text.raycastTarget=false;text.alignment=TextAnchor.MiddleLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;return text;
        }
        private void CompactButton(string id,Transform parent,string label,string evt,float x,float y,float w,bool enabled){
            var rect=ServerListView.Rect(id,parent,x,y,w,48);rect.gameObject.AddComponent<Image>().color=Color.clear;var button=rect.gameObject.AddComponent<Button>();button.interactable=enabled;button.onClick.AddListener(()=>Handle(evt));
            var art=CompactArt("Artwork",rect,"UI06/"+(w<100?"btn_icon_normal":"btn_compact_normal"),0,0,w,48);art.color=enabled?Color.white:new Color(.46f,.5f,.54f,1);button.targetGraphic=art;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{pressedSprite=Art("UI06/"+(w<100?"btn_icon_pressed":"btn_compact_pressed"))};
            var caption=CompactText("Label",rect,label,8,0,w-16,48,18);caption.alignment=TextAnchor.MiddleCenter;caption.color=enabled?Color.white:new Color(.65f,.7f,.75f);
        }
        private Image CompactArt(string id,Transform parent,string asset,float x,float y,float w,float h){var image=ServerListView.Rect(id,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=Art(asset);image.preserveAspect=true;image.rectTransform.pivot=new Vector2(.5f,.5f);image.rectTransform.anchoredPosition=new Vector2(x+w/2,-y-h/2);image.raycastTarget=false;return image;}
        private RectTransform ScrollContent(string id,Transform parent,float x,float y,float w,float h,float length){
            var viewport=ServerListView.Rect(id,parent,x,y,w,h);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            var content=ServerListView.Rect("Content",viewport,0,0,w,Mathf.Max(h,length));var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=36;return content;
        }
        private void DrawCompact(string phase,Dictionary<string,string> copy){
            float w=safeSize.x,h=safeSize.y;
            var background=ServerListView.Rect("Compact background",root,0,0,w,h).gameObject.AddComponent<Image>();background.sprite=Art("UI06/bg_lobby_museum");background.color=Color.white;background.raycastTarget=false;
            // Fill rather than stretch the reference illustration in portrait orientation.
            if(!root.GetComponent<RectMask2D>())root.gameObject.AddComponent<RectMask2D>();
            float fill=Mathf.Max(w/background.sprite.rect.width,h/background.sprite.rect.height);background.rectTransform.sizeDelta=background.sprite.rect.size*fill;background.rectTransform.anchoredPosition=new Vector2((w-background.rectTransform.sizeDelta.x)/2,(background.rectTransform.sizeDelta.y-h)/2);
            CompactButton("Back",root,"返回","BackRequested",8,8,88,CanCancel&&modal==null);
            var brand=CompactArt("Brand",root,"UI06/logo_game",w*.3f,0,w*.4f,60);
            CompactButton("Help",root,"帮助","HelpRequested",w-96,8,88,modal==null);
            bool wide=w>=560;float artWidth=wide?w*.34f:w*.42f,artHeight=wide?h-178:150;
            CompactArt("Entrance artwork",root,FindNode("queued","MatchPortal").asset,12,64,artWidth,artHeight);
            CompactArt("Character preview",root,"UI06/"+(appearance=="appearance_male_01"?"portrait_male":"portrait_female"),12+artWidth*.27f,76,artWidth*.46f,artHeight-22);
            float bx=wide?artWidth+24:12,by=wide?64:222,bw=wide?w-bx-12:w-24,bh=Mathf.Max(60,h-by-64);
            var panel=CompactArt("Status panel",root,"UI06/panel_celestial",bx-6,by-4,bw+12,bh+8);panel.type=Image.Type.Sliced;panel.preserveAspect=false;panel.pixelsPerUnitMultiplier=6;
            var body=ScrollContent("Compact scroll",root,bx+14,by+10,bw-28,bh-20,wide?212:280);float tw=bw-28;
            string status=rejection!=null?"匹配不可用":cancelPending?"取消结果待确认":phase=="joining"?"等待入队确认":phase=="locked"?"阵容已锁定":phase=="loading"?"加载副本":phase=="syncing"?"等待场景同步":phase=="filling"?"正在补齐席位":"等待集结";
            CompactText("Phase",body,transportTitle??status,0,0,tw,26,22);
            var role=CompactText("Role",body,roleName,0,26,tw,26,16);var full=role.text;while(role.preferredWidth>tw&&full.Length>0){full=full.Substring(0,full.Length-1);role.text=full+"…";}
            CompactText("Population",body,copy["PopulationValue"],0,52,tw,36,30);
            if(phase!="loading"&&phase!="syncing")for(int index=0;index<50;index++){string seat=seats==null||index>=seats.Humans+seats.Bots?"seat_empty":index<seats.Humans?"seat_human":"seat_bot";CompactArt("Seat "+index,body,"UI07/"+seat,index%10*(tw/10),88+index/10*11,12,12);}
            else CompactText("Load stage",body,copy["LoadStage"],0,88,tw,56,16);
            CompactText("Humans",body,copy["HumanCount"],0,146,tw/2,22,16);CompactText("Bots",body,copy["BotCount"],tw/2,146,tw/2,22,16);
            if(wide){var timer=CompactText("Wait",root,copy["WaitTimer"],12,h-112,artWidth,38,16);timer.alignment=TextAnchor.MiddleCenter;}
            else CompactText("Wait",body,copy["WaitTimer"],0,206,tw,34,16);
            CompactText("Status",body,copy["StatusHint"],0,wide?168:242,tw,wide?44:58,16);
            foreach(var captionText in body.GetComponentsInChildren<Text>())captionText.color=new Color(.07f,.23f,.39f);
            CompactButton("Cancel",root,copy["MainActionLabel"],"CancelRequested",12,h-60,w-24,MainEnabled&&modal==null);
            if(modal==null)return;
            var scrim=ServerListView.Rect("Compact modal",root,0,0,w,h);var modalPlate=scrim.gameObject.AddComponent<Image>();modalPlate.sprite=Art("UI06/panel_celestial");modalPlate.type=Image.Type.Sliced;modalPlate.pixelsPerUnitMultiplier=6;
            string heading=modal=="help"?"匹配帮助":modal=="cancel_confirm"?"取消匹配？":"暂时无法匹配";
            string detail=modal=="help"?"人数以匹配服务返回为准。真人和机器人合计最多50席位。\n取消需要服务确认；阵容锁定后不能取消。\n连接或加载失败时，请按页面提示重试或返回。":modal=="cancel_confirm"?"确认后将请求取消，结果仍需服务确认。确认前可继续等待。":rejection;
            CompactText("Modal heading",scrim,heading,24,12,w-48,44,22).color=new Color(.07f,.23f,.39f);
            var modalBody=ScrollContent("Modal scroll",scrim,16,64,w-32,Mathf.Max(44,h-140),44);var text=CompactText("Modal body",modalBody,detail,0,0,w-32,44,16);float length=Mathf.Max(h-140,text.preferredHeight+16);modalBody.sizeDelta=new Vector2(w-32,length);text.rectTransform.sizeDelta=modalBody.sizeDelta;text.color=new Color(.07f,.23f,.39f);
            if(modal=="cancel_confirm"){
                float actionWidth=(w-40)/2;CompactButton("Confirm cancel",scrim,"确认取消","CancelConfirmed",16,h-60,actionWidth,CanCancel);CompactButton("Keep waiting",scrim,"继续等待","ModalClosed",24+actionWidth,h-60,actionWidth,true);
            }else CompactButton("Modal return",scrim,modal=="help"?"返回":"返回大厅",modal=="help"?"ModalClosed":"LobbyRequested",16,h-60,w-32,true);
        }
    }
}
