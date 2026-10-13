using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed class ServerListView : IDisposable
    {
        public readonly RectTransform Root;
        public readonly ScrollRect Scroll;
        private readonly RectTransform content,viewport;
        private readonly Scrollbar scrollbar;
        private readonly Func<string,Sprite> art;
        private readonly Action<string> select;
        private readonly Font regular,bold;
        private readonly List<Cell> cells=new List<Cell>();
        private ServerSelectPage.Entry[] entries=new ServerSelectPage.Entry[0];
        private string selected;
        private float width,height,cardHeight=94,gap=10;
        private bool compact,enabled=true;private int columns=2;
        private sealed class Cell {public RectTransform Rect;public ServerCardButton Button;public Image Image,Marker,StatusIcon;public Text Title,Status,Latency,Flags;}
        public int PoolSize=>cells.Count;
        public void TickVisual(float delta,bool reduceMotion){foreach(var cell in cells){cell.Button.ReduceMotion=reduceMotion;cell.Button.TickVisual(delta);}}
        public ServerListView(Transform parent,Func<string,Sprite> art,Action<string> select)
        {
            this.art=art;this.select=select;regular=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");bold=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseBold");
            Root=Rect("Server scroll list",parent,0,0,746,302);
            viewport=Rect("Viewport",Root,0,0,726,302);viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;
            content=Rect("Content",viewport,0,0,726,302);
            Scroll=Root.gameObject.AddComponent<ScrollRect>();Scroll.viewport=viewport;Scroll.content=content;Scroll.horizontal=false;Scroll.movementType=ScrollRect.MovementType.Clamped;Scroll.scrollSensitivity=40;
            var track=Rect("Scrollbar",Root,750,0,44,302);var background=track.gameObject.AddComponent<Image>();background.color=new Color(.1f,.25f,.4f,.25f);
            var handle=Rect("Handle",track,0,0,44,302);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.sizeDelta=Vector2.zero;var thumb=handle.gameObject.AddComponent<Image>();thumb.color=new Color(.55f,.7f,.85f,1);
            background.color=Color.clear;thumb.color=Color.clear;
            var rail=Rect("Visual rail",track,16,0,12,1).gameObject.AddComponent<Image>();rail.sprite=art("scroll_track");rail.color=Color.white;StretchRail(rail);
            var grip=Rect("Visual thumb",handle,16,0,12,1).gameObject.AddComponent<Image>();grip.sprite=art("scroll_thumb");grip.color=Color.white;StretchRail(grip);
            scrollbar=track.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle;scrollbar.targetGraphic=grip;scrollbar.direction=Scrollbar.Direction.BottomToTop;Scroll.verticalScrollbar=scrollbar;Scroll.onValueChanged.AddListener(_=>RefreshCells());
        }
        private static void StretchRail(Image image){image.raycastTarget=false;image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=new Vector2(0,1);image.rectTransform.offsetMin=new Vector2(16,0);image.rectTransform.offsetMax=new Vector2(28,0);}
        public static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;}
        private Text TextNode(string name,Transform parent)
        {var text=Rect(name,parent,0,0,1,1).gameObject.AddComponent<LobbyBaselineText>();text.font=regular;text.supportRichText=false;text.raycastTarget=false;text.color=new Color(.07f,.23f,.39f);text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;return text;}
        private void AddCell()
        {
            var rect=Rect("Server card",content,0,0,1,1);var image=rect.gameObject.AddComponent<Image>();var button=rect.gameObject.AddComponent<ServerCardButton>();button.targetGraphic=image;
            button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{pressedSprite=art("server_card_pressed")};
            var cell=new Cell{Rect=rect,Image=image,Button=button,Title=TextNode("Name",rect),Status=TextNode("Status",rect),Latency=TextNode("Latency",rect)};
            cell.Marker=Rect("Selected marker",rect,0,0,24,24).gameObject.AddComponent<Image>();cell.Marker.sprite=art("marker_selected");cell.Marker.raycastTarget=false;
            cell.StatusIcon=Rect("Status icon",rect,0,0,20,20).gameObject.AddComponent<Image>();cell.StatusIcon.raycastTarget=false;
            cell.Flags=TextNode("Recommendation and recent",rect);cell.Flags.color=new Color(.22f,.49f,.74f);
            button.Navigate=direction=>MoveFocus(button.BoundId,direction);
            button.onClick.AddListener(()=>select(button.BoundId));cells.Add(cell);
        }
        public void Layout(float w,float h,bool compactMode)
        {
            if(Mathf.Approximately(width,w)&&Mathf.Approximately(height,h)&&compact==compactMode)return;
            width=w;height=h;compact=compactMode;columns=compact&&w<500?1:2;cardHeight=compact?(columns==1?84:Mathf.Clamp((h-8)/2,60,84)):94;gap=compact?8:10;
            Root.sizeDelta=new Vector2(w,h);viewport.sizeDelta=new Vector2(w-(compact?52:0),h);
            var track=(RectTransform)scrollbar.transform;track.anchoredPosition=new Vector2(compact?w-44:w+8,0);track.sizeDelta=new Vector2(44,h);
            int count=(Mathf.CeilToInt(h/(cardHeight+gap))+2)*columns;while(cells.Count<count)AddCell();ResizeContent();RefreshCells();
        }
        public void SetEntries(ServerSelectPage.Entry[] values,string selection,bool interactive,bool resetScroll=false)
        {entries=values;selected=selection;enabled=interactive;ResizeContent();if(resetScroll){Scroll.StopMovement();content.anchoredPosition=Vector2.zero;}RefreshCells();}
        private void MoveFocus(string id,MoveDirection direction)
        {
            if(!enabled||!Root.gameObject.activeInHierarchy||EventSystem.current==null)return;
            int index=Array.FindIndex(entries,item=>item.id==id);if(index<0)return;
            int step=direction==MoveDirection.Up?-columns:direction==MoveDirection.Down?columns:direction==MoveDirection.Left?-1:direction==MoveDirection.Right?1:0;
            int target=Mathf.Clamp(index+step,0,entries.Length-1);float top=(target/columns)*(cardHeight+gap),bottom=top+cardHeight;
            float y=content.anchoredPosition.y;if(top<y)y=top;else if(bottom>y+height)y=bottom-height;
            Scroll.StopMovement();content.anchoredPosition=new Vector2(0,Mathf.Clamp(y,0,Mathf.Max(0,content.rect.height-height)));RefreshCells();
            foreach(var cell in cells)if(cell.Rect.gameObject.activeSelf&&cell.Button.BoundId==entries[target].id){EventSystem.current.SetSelectedGameObject(cell.Rect.gameObject);break;}
        }
        private void ResizeContent()
        {
            content.sizeDelta=new Vector2(Mathf.Max(1,width-(compact?52:0)),Mathf.Max(height,Mathf.Ceil(entries.Length/(float)columns)*(cardHeight+gap)-gap));
            content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y,0,Mathf.Max(0,content.rect.height-height)));
            scrollbar.gameObject.SetActive(content.rect.height>height+.1f);
        }
        public void RefreshCells()
        {
            int first=Mathf.Max(0,Mathf.FloorToInt(content.anchoredPosition.y/(cardHeight+gap)))*columns;float cardWidth=(width-(compact?52:0)-18*(columns-1))/columns;
            for(int i=0;i<cells.Count;i++){
                var cell=cells[i];int index=first+i;cell.Rect.gameObject.SetActive(index<entries.Length);if(index>=entries.Length)continue;
                var entry=entries[index];if(cell.Button.BoundId!=entry.id&&EventSystem.current&&EventSystem.current.currentSelectedGameObject==cell.Rect.gameObject)EventSystem.current.SetSelectedGameObject(null);
                cell.Button.BoundId=entry.id;cell.Button.interactable=enabled;cell.Rect.anchoredPosition=new Vector2((index%columns)*(cardWidth+18),-(index/columns)*(cardHeight+gap));cell.Rect.sizeDelta=new Vector2(cardWidth,cardHeight);
                cell.Button.BindVisual(art(ServerListCatalog.CanEnter(entry)?"server_card_normal":"server_card_disabled"),art("server_card_selected"),cell.Marker.gameObject,entry.id==selected);cell.Marker.rectTransform.anchoredPosition=new Vector2(cardWidth-38,compact?-12:-18);
                float inset=compact?28:41,titleWidth=cardWidth-inset-48,baseline=compact?cardHeight-(columns==1?25:17):73;
                string flags=(entry.recommended?"推荐":"")+(entry.recommended&&entry.recent?" · ":"")+(entry.recent?"最近":"");
                float flagWidth=flags.Length==0?0:(compact?76:90);
                titleWidth-=flagWidth;
                Position(cell.Title,inset,compact?(columns==1?36:27):40,titleWidth,100);cell.Title.font=bold;cell.Title.fontSize=compact?16:23;cell.Title.text=entry.name;
                Position(cell.Flags,cardWidth-48-flagWidth,compact?(columns==1?36:27):40,flagWidth,100);cell.Flags.fontSize=compact?13:16;cell.Flags.text=flags;cell.Flags.alignment=TextAnchor.UpperRight;
                FitText(cell.Title,titleWidth);
                float statusWidth=Mathf.Max(1,cardWidth-108-12-inset);
                string statusAsset=entry.status=="normal"?"status_open":entry.status=="busy"?"status_busy":entry.status=="maintenance"?"status_maintenance":entry.status=="coming_soon"?"status_not_open":entry.status=="full"?"status_queue":"status_offline";
                cell.StatusIcon.sprite=art(entry.compatible?statusAsset:"status_offline");float iconSize=compact?14:20;cell.StatusIcon.rectTransform.anchoredPosition=new Vector2(inset,-baseline+iconSize);cell.StatusIcon.rectTransform.sizeDelta=new Vector2(iconSize,iconSize);
                statusWidth-=iconSize+4;
                Position(cell.Status,inset+iconSize+4,baseline,statusWidth,100);cell.Status.fontSize=compact?13:18;cell.Status.text=(entry.compatible?ServerListCatalog.StatusLabel(entry.status):"需更新")+(string.IsNullOrWhiteSpace(entry.world_id)?"":" · "+(entry.world_id=="development-main"?"开发世界":entry.world_id));
                FitText(cell.Status,statusWidth);
                Position(cell.Latency,cardWidth-108,baseline,72,100);cell.Latency.fontSize=compact?13:18;cell.Latency.alignment=TextAnchor.UpperRight;cell.Latency.text=ServerListCatalog.CanEnter(entry)?"延迟 —":"查看说明";
            }
        }
        internal static void FitText(Text label,float width){
            string full=label.text;if(label.preferredWidth<=width)return;
            var elements=StringInfo.ParseCombiningCharacters(full);
            for(int count=elements.Length-1;count>=0;count--){label.text=(count==0?"":full.Substring(0,elements[count]))+"…";if(label.preferredWidth<=width)return;}
            label.text="";
        }
        private static void Position(Text text,float x,float y,float w,float h){text.rectTransform.anchoredPosition=new Vector2(x,-y);text.rectTransform.sizeDelta=new Vector2(w,h);}
        public void Dispose(){Root.gameObject.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(Root.gameObject);else UnityEngine.Object.DestroyImmediate(Root.gameObject);}
    }
}
