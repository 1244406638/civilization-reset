using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class LobbyView
    {
        private RectTransform compactRoot;
        private readonly Dictionary<Transform,Vector3> desktopScales=new Dictionary<Transform,Vector3>();
        private string compactSignature;
        private float compactScale;
        private string Value(string id){Text text;return labels.TryGetValue(id,out text)&&text?text.text:"";}
        public void ApplyCompact(float logicalScale)
        {
            logicalScale=Mathf.Max(.1f,logicalScale);
            var removed=new List<Transform>();foreach(var pair in desktopScales)if(!pair.Key)removed.Add(pair.Key);foreach(var item in removed)desktopScales.Remove(item);
            // 1280x720 is exactly two-thirds of the reference canvas, not .67.
            if(logicalScale>=2f/3f-.001f){
                if(!compactRoot)return;
                foreach(var pair in desktopScales)if(pair.Key)pair.Key.localScale=pair.Value;
                desktopScales.Clear();compactRoot.gameObject.SetActive(false);DestroyOwned(compactRoot.gameObject);compactRoot=null;compactSignature=null;return;
            }
            var signature=new StringBuilder();
            foreach(Transform child in parent){
                if(child==compactRoot)continue;
                if(!desktopScales.ContainsKey(child))desktopScales[child]=child.localScale;
                child.localScale=Vector3.zero;
                foreach(var text in child.GetComponentsInChildren<Text>(false))signature.Append(text.name).Append(':').Append(text.text).Append('|');
                foreach(var button in child.GetComponentsInChildren<Button>(false))signature.Append(button.name).Append(button.interactable);
            }
            signature.Append(appearance).Append(costumeId).Append(online).Append(ready).Append(modal?modal.GetInstanceID():0);
            string key=signature.ToString();
            if(compactRoot&&Mathf.Abs(logicalScale-compactScale)<.001f&&key==compactSignature)return;
            compactScale=logicalScale;compactSignature=key;
            if(compactRoot){compactRoot.gameObject.SetActive(false);DestroyOwned(compactRoot.gameObject);}
            float w=1920*logicalScale,h=1080*logicalScale;
            compactRoot=RectNode("Compact lobby",parent,new float[]{0,0,w,h});compactRoot.localScale=Vector3.one/logicalScale;
            var background=CompactBox("Background",compactRoot,0,0,w,h,Color.white);background.sprite=Art("bg_lobby_museum");
            CompactBox("Shade",compactRoot,0,0,w,62,new Color(.015f,.065f,.13f,.58f));
            var roleLabel=CompactText("Role",compactRoot,(fullRoleName??"")+" · "+Value("RoleLevel"),12,0,w-328,32,20);
            roleLabel.horizontalOverflow=HorizontalWrapMode.Overflow;
            string roleCopy=roleLabel.text;while(roleLabel.preferredWidth>w-328&&roleCopy.Length>1){roleCopy=roleCopy.Substring(0,roleCopy.Length-1);roleLabel.text=roleCopy+"…";}
            CompactText("Server",compactRoot,Value("ServerName"),12,32,w-328,26,16);
            CompactAction("Switch",compactRoot,"切换",w-304,8,68,44,()=>Handle("RoleSwitchRequested"),ready);
            CompactAction("Notice",compactRoot,"公告",w-228,8,68,44,()=>Handle("NoticeRequested"),ready);
            CompactAction("Help",compactRoot,"帮助",w-152,8,68,44,()=>Handle("HelpRequested"),ready);
            CompactAction("Settings",compactRoot,"设置",w-76,8,68,44,()=>Handle("SettingsRequested"),ready);
            float leftWidth=w*.27f, mapX=w*.55f, mapWidth=w-mapX-12,bodyHeight=h-132;
            var world=CompactBox("World panel",compactRoot,8,70,leftWidth,bodyHeight,Color.white);world.sprite=Art("panel_celestial");world.type=Image.Type.Sliced;world.pixelsPerUnitMultiplier=6;
            CompactText("World title",compactRoot,"全服文明解锁",20,82,leftWidth-24,28,18).color=new Color(.07f,.23f,.39f);
            CompactText("World progress",compactRoot,Value("NextZone")+"\n"+Value("GlobalPercentage"),20,112,leftWidth-24,60,16).color=new Color(.2f,.36f,.5f);
            CompactAction("Campaign",compactRoot,"查看文明长卷",18,bodyHeight>210?180:166,leftWidth-20,44,()=>Handle("GrowthRequested"),ready);
            CompactAction("Reconnect",compactRoot,online?"综合排行":"重新连接",18,h-120,leftWidth-20,44,()=>Handle(online?"RankingRequested":"ReconnectRequested"),true);
            float heroX=leftWidth+20,heroWidth=mapX-heroX-6;
            var hero=CompactBox("Character preview",compactRoot,heroX,70,heroWidth,bodyHeight,Color.white);hero.sprite=Art(appearance=="appearance_male_01"?"portrait_male":"portrait_female");hero.preserveAspect=true;
            if(CosmeticArt.Known(costumeId)){var outfit=RectNode("Saved outfit",hero.transform,new float[]{heroWidth*.44f,bodyHeight*.23f,heroWidth*.24f,bodyHeight*.21f}).gameObject.AddComponent<RawImage>();outfit.texture=new CosmeticArt().Texture(costumeId);outfit.uvRect=new Rect(2f/3,0,-1f/3,1);outfit.raycastTarget=false;}
            var mapPanel=CompactBox("Map panel",compactRoot,mapX,70,mapWidth,bodyHeight,Color.white);mapPanel.sprite=Art("panel_celestial");mapPanel.type=Image.Type.Sliced;mapPanel.pixelsPerUnitMultiplier=6;
            CompactText("Map",compactRoot,Value("MapTitle"),mapX+14,80,mapWidth-28,28,20).color=new Color(.07f,.23f,.39f);
            var mapArt=CompactBox("Map illustration",compactRoot,mapX+16,112,mapWidth-32,Mathf.Max(42,bodyHeight-162),Color.white);mapArt.sprite=Art("map_museum_thumb");mapArt.preserveAspect=true;
            CompactText("Map status",compactRoot,Value("MapZone"),mapX+16,h-184,mapWidth-32,24,16).color=new Color(.2f,.36f,.5f);
            CompactText("Rule",compactRoot,"提交目标，并存活到结束",mapX+16,h-160,mapWidth-32,26,16).color=new Color(.07f,.23f,.39f);
            CompactText("Connection",compactRoot,Value("RandomRuleCaption"),heroX,h-90,heroWidth,24,16);
            CompactAction("Match",compactRoot,Value("MatchStartLabel"),mapX+10,h-128,mapWidth-20,56,()=>Handle("MatchPrepareRequested"),ready&&online);
            string[] names={"角色装扮","背包","图鉴","综合排行"};string[] events={"OutfitRequested","InventoryRequested","CodexRequested","RankingRequested"};
            float buttonWidth=(w-40)/4;
            for(int i=0;i<4;i++){string evt=events[i];CompactAction("Navigation "+i,compactRoot,names[i],8+i*(buttonWidth+8),h-56,buttonWidth,48,()=>Handle(evt),ready);}
            if(modal)BuildCompactModal(w,h);
        }
        private Image CompactBox(string name,Transform root,float x,float y,float w,float h,Color color)
        {var rect=RectNode(name,root,new[]{x,y,w,h});var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
        private Text CompactText(string name,Transform root,string value,float x,float y,float w,float h,int size)
        {
            var rect=RectNode(name,root,new[]{x,y,w,h});var text=rect.gameObject.AddComponent<Text>();text.font=size>=20?boldFont:font;text.fontSize=size;text.color=Color.white;text.supportRichText=false;text.raycastTarget=false;text.alignment=TextAnchor.MiddleLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.text=value;return text;
        }
        private Button CompactAction(string name,Transform root,string title,float x,float y,float w,float h,Action action,bool enabled)
        {
            var image=CompactBox(name,root,x,y,w,h,Color.clear);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.interactable=enabled;button.onClick.AddListener(()=>action());
            var art=CompactBox("Artwork",image.transform,0,0,w,h,Color.white);art.sprite=Art(w<90?"btn_icon_normal":"btn_compact_normal");art.preserveAspect=true;art.rectTransform.pivot=new Vector2(.5f,.5f);art.rectTransform.anchoredPosition=new Vector2(w/2,-h/2);art.color=enabled?Color.white:new Color(.46f,.5f,.54f,1);button.targetGraphic=art;
            button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{pressedSprite=Art(w<90?"btn_icon_pressed":"btn_compact_pressed")};

            var text=CompactText("Label",image.transform,title,8,0,w-16,h,18);text.alignment=TextAnchor.MiddleCenter;text.color=enabled?Color.white:new Color(.65f,.7f,.75f);return button;
        }
        private void BuildCompactModal(float w,float h)
        {
            if(modalState=="growth"){BuildGrowthCompact(w,h);return;}
            var scrim=CompactBox("Compact modal scrim",compactRoot,0,0,w,h,new Color(0,0,0,.7f));scrim.raycastTarget=true;
            var plate=CompactBox("Compact modal",compactRoot,8,8,w-16,h-16,Color.white);plate.sprite=Art("panel_celestial");plate.type=Image.Type.Sliced;plate.pixelsPerUnitMultiplier=6;var panel=plate.rectTransform;
            var buttons=modal.GetComponentsInChildren<Button>(false);
            var excluded=new HashSet<string>{"ModalTitle","HelpTitle","GrowthTitle"};
            foreach(var button in buttons){excluded.Add(button.name.Replace(" touch","")+"Label");excluded.Add(button.name.Replace(" touch","")+" label");}
            string title="大厅";var body=new StringBuilder();
            foreach(var text in modal.GetComponentsInChildren<Text>(false)){
                if(text.name=="ModalTitle"||text.name=="HelpTitle"||text.name=="GrowthTitle"){title=text.text;continue;}
                if(!excluded.Contains(text.name)&&!string.IsNullOrEmpty(text.text))body.AppendLine(text.text);
            }
            CompactText("Title",panel,title,24,10,w-72,36,22).color=new Color(.07f,.23f,.39f);
            float available=w-40,buttonWidth=(available-Mathf.Max(0,buttons.Length-1)*8)/Mathf.Max(1,buttons.Length);
            for(int i=0;i<buttons.Length;i++){
                var source=buttons[i];var label=modal.transform.Find(source.name.Replace(" touch","")+"Label")??modal.transform.Find(source.name.Replace(" touch","")+" label");
                string caption=label?label.GetComponent<Text>().text:source.name=="Rank refresh"?"刷新排行":source.name=="Campaign retry"?"刷新进度":"重试";
                CompactAction("Modal action "+i,panel,caption,12+i*(buttonWidth+8),h-76,buttonWidth,48,()=>{if(source&&source.interactable)source.onClick.Invoke();},source.interactable);
            }
            var viewport=RectNode("Scroll viewport",panel,new float[]{12,44,w-56,h-128});viewport.gameObject.AddComponent<RectMask2D>();
            var touch=viewport.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.viewport=viewport;
            var textBody=CompactText("Body",viewport,body.ToString().TrimEnd(),0,0,w-60,1,16);textBody.color=new Color(.07f,.23f,.39f);textBody.alignment=TextAnchor.UpperLeft;textBody.raycastTarget=true;
            var content=textBody.rectTransform;content.sizeDelta=new Vector2(w-60,Mathf.Max(h-128,textBody.preferredHeight+12));scroll.content=content;scroll.verticalNormalizedPosition=1;
        }
    }
}
