using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class ServerSelectPage
    {
        private RectTransform compactRoot,refreshRoot;
        private readonly Dictionary<Transform,Vector3> originalScales=new Dictionary<Transform,Vector3>();
        private readonly Dictionary<string,Text> compactLabels=new Dictionary<string,Text>();
        private readonly Dictionary<string,Button> compactButtons=new Dictionary<string,Button>();
        private Vector2 compactSize;
        private Text CompactLabel(string id,Transform root,string value,float x,float y,float w,float h,int size)
        {
            var text=ServerListView.Rect(id,root,x,y,w,h).gameObject.AddComponent<Text>();text.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");text.fontSize=size;text.color=Color.white;text.supportRichText=false;text.raycastTarget=false;text.alignment=TextAnchor.MiddleLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.text=value;compactLabels[id]=text;return text;
        }
        private void CompactButton(string id,string title,float x,float y,float w,float h)
        {
            var rect=ServerListView.Rect(id,compactRoot,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();image.color=Color.clear;var button=rect.gameObject.AddComponent<ServerActionButton>();button.onClick.AddListener(()=>Handle(id));
            var text=CompactLabel(id+" label",rect,title,4,0,w-8,h,18);text.alignment=TextAnchor.MiddleCenter;rect.gameObject.AddComponent<BootPressFeedback>().Bind(new[]{text});compactButtons[id]=button;SkinCompact(button,id=="EnterServer");
        }
        private void SkinCompact(Button button,bool primary){
            var image=ServerListView.Rect("Artwork",button.transform,0,0,1,1).gameObject.AddComponent<Image>();image.sprite=Art(primary?"btn_compact_normal":"btn_secondary_normal");image.preserveAspect=true;image.raycastTarget=false;image.rectTransform.pivot=new Vector2(.5f,.5f);image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;image.transform.SetAsFirstSibling();button.GetComponent<Image>().color=Color.clear;button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{pressedSprite=Art(primary?"btn_compact_pressed":"btn_secondary_pressed")};button.GetComponentInChildren<Text>().color=primary?Color.white:new Color(.07f,.23f,.39f);
        }
        private void CreateRefreshButton()
        {
            refreshRoot=ServerListView.Rect("Refresh list",transform,1490,360,152,44);var image=refreshRoot.gameObject.AddComponent<Image>();image.color=new Color(.08f,.28f,.46f,1);refreshRoot.gameObject.AddComponent<Button>().onClick.AddListener(()=>Handle("ListRetry"));
            var text=ServerListView.Rect("Label",refreshRoot,0,0,152,44).gameObject.AddComponent<Text>();text.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");text.fontSize=22;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;text.text="刷新列表";refreshRoot.gameObject.AddComponent<BootPressFeedback>().Bind(new[]{text});SkinCompact(refreshRoot.GetComponent<Button>(),false);
        }
        private void RefreshLayout()
        {
            if(list==null)return;
            var parent=(RectTransform)transform;var safe=Screen.safeArea;
            float density=MobileLayout.Density;
            float canvasScale=Mathf.Min(Screen.width/Mathf.Max(1,parent.rect.width),Screen.height/Mathf.Max(1,parent.rect.height));
            bool small=Application.isMobilePlatform?23*canvasScale/density<16:Screen.width<1000;
            float unit=Mathf.Min(parent.rect.width/Mathf.Max(1,Screen.width),parent.rect.height/Mathf.Max(1,Screen.height))*density;
            LayoutForSize(small,safe.width/density,safe.height/density,new Vector2(safe.x*parent.rect.width/Mathf.Max(1,Screen.width),-(Screen.height-safe.yMax)*parent.rect.height/Mathf.Max(1,Screen.height)),unit);
        }
        // Explicit safe logical size also makes layout checks independent of the editor Game View.
        public void LayoutForSize(bool small,float w,float h,Vector2 origin,float unit)
        {
            if(list==null)return;
            if(information!=null){information.Root.localScale=Vector3.one;information.Layout(small,w,h,origin,unit,((RectTransform)transform).rect.size);}
            if(!small){
                list.Root.SetParent(transform,false);list.Root.localScale=Vector3.one;
                foreach(var item in originalScales)if(item.Key)item.Key.localScale=item.Value;originalScales.Clear();
                if(compactRoot){compactRoot.gameObject.SetActive(false);DestroyNode(compactRoot.gameObject);compactRoot=null;compactLabels.Clear();compactButtons.Clear();}
                var size=((RectTransform)transform).rect.size;list.Root.anchoredPosition=new Vector2(898+(size.x-1920)/2,-504+(1080-size.y)/2);list.Layout(746,302,false);
                if(refreshRoot){refreshRoot.anchoredPosition=new Vector2(1490+(size.x-1920)/2,-360+(1080-size.y)/2);refreshRoot.GetComponent<Button>().interactable=foreground&&!modalOpen&&!routeIssued&&!busy&&!string.IsNullOrEmpty(token);}
                if(modalOpen)information.Root.SetAsLastSibling();
                return;
            }
            if(!compactRoot||compactSize!=new Vector2(w,h)){
                list.Root.SetParent(transform,false);
                if(compactRoot){compactRoot.gameObject.SetActive(false);DestroyNode(compactRoot.gameObject);}
                compactLabels.Clear();compactButtons.Clear();compactSize=new Vector2(w,h);
                compactRoot=ServerListView.Rect("Compact server select",transform,0,0,w,h);
                var backdrop=compactRoot.gameObject.AddComponent<Image>();backdrop.color=new Color(.025f,.095f,.18f,.12f);backdrop.raycastTarget=false;
                float utilityWidth=(w-48)/5;
                var utilityIds=new[]{"BackToLogin","ListRetry","Settings","Notice","Help"};
                var utilityNames=new[]{"返回","刷新","设置","公告","帮助"};
                for(int i=0;i<utilityIds.Length;i++){
                    CompactButton(utilityIds[i],utilityNames[i],8+i*(utilityWidth+8),8,utilityWidth,44);
                    var utility=compactButtons[utilityIds[i]];((Image)utility.targetGraphic).sprite=Art("btn_icon_normal");utility.spriteState=new SpriteState{pressedSprite=Art("btn_icon_pressed")};
                    var label=utility.GetComponentInChildren<Text>();label.fontSize=16;label.color=Color.white;
                }
                bool wide=w>=560&&w>h;float panelX=wide?w*.43f:8,panelWidth=w-panelX-12;
                var plate=ServerListView.Rect("List plate",compactRoot,panelX-8,58,panelWidth+16,h-66).gameObject.AddComponent<Image>();plate.sprite=Art("panel_celestial");plate.type=Image.Type.Sliced;plate.pixelsPerUnitMultiplier=5;plate.raycastTarget=false;
                if(wide){var logo=ServerListView.Rect("Brand",compactRoot,12,76,panelX-30,120).gameObject.AddComponent<Image>();logo.sprite=Art("logo_game");logo.preserveAspect=true;logo.raycastTarget=false;CompactLabel("World heading",compactRoot,"选择世界入口",24,210,panelX-40,40,24);}
                float tabWidth=(panelWidth-24)/3;
                var ids=new[]{"recommended","recent","all"};var names=new[]{"推荐","最近登录","全部"};
                for(int i=0;i<3;i++)CompactButton("Tab_"+ids[i],names[i],panelX+4+i*(tabWidth+8),70,tabWidth,44);
                CompactLabel("Empty",compactRoot,"",panelX+12,126,panelWidth-24,h-240,18).alignment=TextAnchor.MiddleCenter;
                CompactLabel("Selected",compactRoot,"",panelX+8,h-112,panelWidth-16,28,14);
                CompactLabel("Message",compactRoot,"",panelX+8,h-84,panelWidth-16,26,13);
                CompactButton("EnterServer","进入角色页",panelX+(panelWidth-196)/2,h-56,196,48);
            }
            foreach(Transform child in transform){if(child==compactRoot||child==list.Root||child.name=="Background"||child.name=="FooterShade"||information!=null&&child==information.Root)continue;if(!originalScales.ContainsKey(child))originalScales[child]=child.localScale;child.localScale=Vector3.zero;}
            compactRoot.anchoredPosition=origin;compactRoot.localScale=Vector3.one*unit;
            float listX=w>=560&&w>h?w*.43f:8;float listWidth=w-listX-12;
            list.Root.SetParent(compactRoot,false);list.Root.localScale=Vector3.one;list.Root.anchoredPosition=new Vector2(listX+4,-120);list.Layout(listWidth-8,Mathf.Max(76,h-238),true);
            foreach(var key in new[]{"Selected","Message","Empty"})compactLabels[key].color=new Color(.07f,.23f,.39f);
            bool hasRows=!busy&&listReady&&catalog.Visible(tab).Length>0;
            compactLabels["Empty"].gameObject.SetActive(!hasRows);
            compactLabels["Empty"].text=busy||!listReady?message:tab=="recent"?"暂无成功进入记录":tab=="recommended"?"暂无推荐，请查看全部服务器":"暂无服务器";
            compactLabels["Selected"].text=SelectionSummary;compactLabels["Selected"].horizontalOverflow=HorizontalWrapMode.Overflow;compactLabels["Selected"].verticalOverflow=VerticalWrapMode.Truncate;ServerListView.FitText(compactLabels["Selected"],listWidth-16);
            compactLabels["Message"].text=string.IsNullOrEmpty(message)?"选择后查看角色，尚未进入对局。":message;
            compactButtons["EnterServer"].interactable=CanEnter();compactButtons["ListRetry"].interactable=foreground&&!modalOpen&&!routeIssued&&!busy&&!string.IsNullOrEmpty(token);
            foreach(var id in new[]{"Help","Settings","Notice","BackToLogin"})compactButtons[id].interactable=foreground&&!modalOpen&&!routeIssued;
            if(modalOpen)information.Root.SetAsLastSibling();
            foreach(var id in new[]{"recommended","recent","all"}){var button=compactButtons["Tab_"+id];button.interactable=foreground&&!modalOpen&&!busy;var selected=tab==id;((Image)button.targetGraphic).sprite=Art(selected?"btn_compact_normal":"btn_secondary_normal");button.spriteState=new SpriteState{pressedSprite=Art(selected?"btn_compact_pressed":"btn_secondary_pressed")};button.GetComponentInChildren<Text>().color=selected?Color.white:new Color(.07f,.23f,.39f);}
        }
        private static void DestroyNode(GameObject node){if(Application.isPlaying)Destroy(node);else DestroyImmediate(node);}
    }
}
