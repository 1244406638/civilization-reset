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
            var rect=ServerListView.Rect(id,parent,x,y,w,48);rect.gameObject.AddComponent<Image>().color=new Color(.1f,.32f,.51f,1);var button=rect.gameObject.AddComponent<Button>();button.interactable=enabled;button.onClick.AddListener(()=>Handle(evt));var caption=CompactText("Label",rect,label,4,0,w-8,48,18);caption.alignment=TextAnchor.MiddleCenter;
        }
        private RectTransform ScrollContent(string id,Transform parent,float x,float y,float w,float h,float length){
            var viewport=ServerListView.Rect(id,parent,x,y,w,h);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            var content=ServerListView.Rect("Content",viewport,0,0,w,Mathf.Max(h,length));var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=36;return content;
        }
        private void DrawCompact(string phase,Dictionary<string,string> copy){
            float w=safeSize.x,h=safeSize.y;
            var background=ServerListView.Rect("Compact background",root,0,0,w,h).gameObject.AddComponent<Image>();background.color=new Color(.025f,.095f,.18f,1);background.raycastTarget=false;
            CompactButton("Back",root,"返回","BackRequested",8,8,88,CanCancel&&modal==null);
            CompactText("Title",root,"匹配集结",108,8,w-216,48,22);
            CompactButton("Help",root,"帮助","HelpRequested",w-96,8,88,modal==null);
            var body=ScrollContent("Compact scroll",root,12,64,w-24,Mathf.Max(60,h-136),278);
            string status=rejection!=null?"匹配不可用":cancelPending?"取消结果待确认":phase=="joining"?"等待入队确认":phase=="locked"?"阵容已锁定":phase=="filling"?"正在补齐席位":"等待集结";
            CompactText("Phase",body,transportTitle??status,0,0,w-24,32,22);
            var role=CompactText("Role",body,roleName,0,34,w-24,28,16);var full=role.text;while(role.preferredWidth>w-24&&full.Length>0){full=full.Substring(0,full.Length-1);role.text=full+"…";}
            CompactText("Population",body,copy["PopulationValue"],0,66,w-24,42,30);
            CompactText("Humans",body,copy["HumanCount"],0,110,w-24,28,16);CompactText("Bots",body,copy["BotCount"],0,140,w-24,28,16);
            CompactText("Wait",body,copy["WaitTimer"],0,170,w-24,28,16);CompactText("Status",body,copy["StatusHint"],0,204,w-24,64,16);
            CompactButton("Cancel",root,copy["MainActionLabel"],"CancelRequested",12,h-60,w-24,MainEnabled&&modal==null);
            if(modal==null)return;
            var scrim=ServerListView.Rect("Compact modal",root,0,0,w,h);scrim.gameObject.AddComponent<Image>().color=new Color(.015f,.045f,.09f,.98f);
            string heading=modal=="help"?"匹配帮助":modal=="cancel_confirm"?"取消匹配？":"暂时无法匹配";
            string detail=modal=="help"?"人数以匹配服务返回为准。真人和机器人合计最多50席位。\n取消需要服务确认；阵容锁定后不能取消。\n当前视图尚未接入正式匹配服务。":modal=="cancel_confirm"?"确认后将请求取消，结果仍需服务确认。确认前可继续等待。":rejection;
            CompactText("Modal heading",scrim,heading,16,12,w-32,44,22);
            var modalBody=ScrollContent("Modal scroll",scrim,16,64,w-32,Mathf.Max(44,h-140),44);var text=CompactText("Modal body",modalBody,detail,0,0,w-32,44,16);float length=Mathf.Max(h-140,text.preferredHeight+16);modalBody.sizeDelta=new Vector2(w-32,length);text.rectTransform.sizeDelta=modalBody.sizeDelta;
            if(modal=="cancel_confirm"){
                float bw=(w-40)/2;CompactButton("Confirm cancel",scrim,"确认取消","CancelConfirmed",16,h-60,bw,CanCancel);CompactButton("Keep waiting",scrim,"继续等待","ModalClosed",24+bw,h-60,bw,true);
            }else CompactButton("Modal return",scrim,modal=="help"?"返回":"返回大厅",modal=="help"?"ModalClosed":"LobbyRequested",16,h-60,w-32,true);
        }
    }
}
