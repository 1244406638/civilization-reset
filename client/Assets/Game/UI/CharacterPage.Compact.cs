using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class CharacterPage
    {
        private RectTransform compactRoot,compactContent,compactViewport,compactModal;
        private ScrollRect compactScroll;
        private Image compactPortrait;
        private readonly Dictionary<string,Button> compactButtons=new Dictionary<string,Button>();
        private readonly Dictionary<string,Text> compactTexts=new Dictionary<string,Text>();
        private readonly Dictionary<Transform,Vector3> originalScales=new Dictionary<Transform,Vector3>();
        private Transform inputParent;private Vector2 inputPosition,inputSize;private int inputFont,placeholderFont;private Font inputTypeface,placeholderTypeface;private FontStyle inputStyle;
        private Vector2 compactSize;private float lastKeyboard;
        private void LateUpdate(){if(prepared){RefreshInputVisual();RefreshCompact();}}
        private void RefreshCompact(){
            if(!input)return;var parent=(RectTransform)transform;var safe=Screen.safeArea;
            float density=MobileLayout.Density;
            float scale=Mathf.Min(Screen.width/Mathf.Max(1,parent.rect.width),Screen.height/Mathf.Max(1,parent.rect.height));
            float unit=Mathf.Min(parent.rect.width/Mathf.Max(1,Screen.width),parent.rect.height/Mathf.Max(1,Screen.height))*density;
            float keyboard=TouchScreenKeyboard.visible?Mathf.Max(0,TouchScreenKeyboard.area.yMax-safe.yMin)/density:0;
            LayoutForSize(28*scale/density<18,safe.width/density,safe.height/density,new Vector2(safe.x*parent.rect.width/Mathf.Max(1,Screen.width),-(Screen.height-safe.yMax)*parent.rect.height/Mathf.Max(1,Screen.height)),unit,keyboard);
        }
        private Text SmallText(string id,Transform parent,string value,float x,float y,float w,float h,int size){var t=ServerListView.Rect(id,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");t.text=value;t.fontSize=size;t.color=Color.white;t.supportRichText=false;t.raycastTarget=false;t.alignment=TextAnchor.MiddleLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;compactTexts[id]=t;return t;}
        private void SmallButton(string id,Transform parent,string value,float x,float y,float w,float h){
            var r=ServerListView.Rect(id,parent,x,y,w,h);r.gameObject.AddComponent<Image>().color=Color.clear;
            var b=r.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>Handle(id));compactButtons[id]=b;
            var art=ServerListView.Rect("Artwork",r,0,0,w,h).gameObject.AddComponent<Image>();art.preserveAspect=true;art.raycastTarget=false;art.rectTransform.pivot=new Vector2(.5f,.5f);art.rectTransform.anchoredPosition=new Vector2(w/2,-h/2);b.targetGraphic=art;
            var text=SmallText(id+" label",r,value,4,0,w-8,h,18);text.alignment=TextAnchor.MiddleCenter;SkinButton(id,id=="PrimaryAction"||id=="RandomName"||id=="FinishInput");
            if(id=="BackToServers"||id=="Settings"||id=="Notice"||id=="Help"){art.sprite=Art("btn_icon_normal");b.spriteState=new SpriteState{pressedSprite=Art("btn_icon_pressed")};text.color=Color.white;text.fontSize=16;}
        }
        private void SkinButton(string id,bool selected){
            var b=compactButtons[id];var image=(Image)b.targetGraphic;image.sprite=Art(selected?"btn_compact_normal":"btn_secondary_normal");b.transition=Selectable.Transition.SpriteSwap;b.spriteState=new SpriteState{pressedSprite=Art(selected?"btn_compact_pressed":"btn_secondary_pressed")};
            compactTexts[id+" label"].color=selected?Color.white:new Color(.07f,.23f,.39f);
        }
        private void RestoreInput(){if(!inputParent)return;var rect=input.GetComponent<RectTransform>();rect.SetParent(inputParent,false);input.gameObject.SetActive(true);rect.localScale=Vector3.one;rect.anchoredPosition=inputPosition;rect.sizeDelta=inputSize;input.textComponent.fontSize=inputFont;input.textComponent.fontStyle=inputStyle;input.textComponent.rectTransform.offsetMin=input.textComponent.rectTransform.offsetMax=Vector2.zero;input.textComponent.font=inputTypeface;var placeholder=(Text)input.placeholder;placeholder.fontSize=placeholderFont;placeholder.font=placeholderTypeface;input.GetComponent<Image>().color=Color.clear;input.GetComponent<Image>().sprite=null;inputParent=null;}
        public void LayoutForSize(bool small,float w,float h,Vector2 origin,float unit,float keyboard=0){
            if(!input)return;
            if(information!=null)information.Layout(small,w,h,origin,unit,((RectTransform)transform).rect.size);
            if(!small){RestoreInput();foreach(var pair in originalScales)if(pair.Key)pair.Key.localScale=pair.Value;originalScales.Clear();if(compactRoot){compactRoot.gameObject.SetActive(false);Drop(compactRoot.gameObject);compactRoot=null;compactButtons.Clear();compactTexts.Clear();}return;}
            if(!compactRoot||compactSize!=new Vector2(w,h)){
                RestoreInput();if(compactRoot){compactRoot.gameObject.SetActive(false);Drop(compactRoot.gameObject);}compactTexts.Clear();compactButtons.Clear();compactSize=new Vector2(w,h);
                compactRoot=ServerListView.Rect("Compact character",transform,0,0,w,h);compactRoot.gameObject.AddComponent<Image>().color=new Color(.025f,.095f,.18f,.12f);
                SmallButton("BackToServers",compactRoot,"返回",8,8,48,44);SmallText("Title",compactRoot,"",64,8,w-228,44,22);
                SmallButton("Settings",compactRoot,"设置",w-156,8,44,44);SmallButton("Notice",compactRoot,"公告",w-104,8,44,44);SmallButton("Help",compactRoot,"帮助",w-52,8,44,44);
                compactViewport=ServerListView.Rect("Viewport",compactRoot,12,64,w-24,h-76);compactViewport.gameObject.AddComponent<RectMask2D>();compactViewport.gameObject.AddComponent<Image>().color=Color.clear;
                compactContent=ServerListView.Rect("Content",compactViewport,0,0,w-24,344);compactScroll=compactViewport.gameObject.AddComponent<ScrollRect>();compactScroll.viewport=compactViewport;compactScroll.content=compactContent;compactScroll.horizontal=false;compactScroll.movementType=ScrollRect.MovementType.Clamped;compactScroll.scrollSensitivity=36;
                float totalWidth=w-24;float cw=w>=560?totalWidth*.57f:totalWidth;float formX=w>=560?totalWidth-cw:0;cw-=60;
                float portraitX=w>=560?8:totalWidth*.2f,portraitY=w>=560?4:304;
                float portraitWidth=w>=560?totalWidth-cw-12:totalWidth*.6f;
                float portraitHeight=w>=560?Mathf.Max(240,h-118):Mathf.Min(370,Mathf.Max(200,h-410));
                compactContent.sizeDelta=new Vector2(totalWidth,w>=560?344:portraitY+portraitHeight+40);
                var portraitRect=ServerListView.Rect("Character preview",compactContent,portraitX,portraitY,portraitWidth,portraitHeight);
                compactPortrait=portraitRect.gameObject.AddComponent<Image>();compactPortrait.preserveAspect=true;compactPortrait.raycastTarget=false;
                SmallText("Preview caption",compactContent,"初始旅装",portraitX,portraitY+portraitHeight,portraitWidth,28,16).alignment=TextAnchor.MiddleCenter;
                var form=ServerListView.Rect("Form plate",compactContent,formX-8,-4,cw+76,w>=560?Mathf.Min(332,h-72):332).gameObject.AddComponent<Image>();form.sprite=Art("panel_celestial");form.type=Image.Type.Sliced;form.pixelsPerUnitMultiplier=8;form.raycastTarget=false;form.transform.SetAsFirstSibling();
                SmallText("Appearance",compactContent,"选择外观",0,0,cw,28,18);SmallButton("Appearance_female",compactContent,"女性",0,32,(cw-8)/2,44);SmallButton("Appearance_male",compactContent,"男性",(cw+8)/2,32,(cw-8)/2,44);
                SmallText("Name",compactContent,"昵称",0,88,cw-112,28,18);SmallText("Count",compactContent,"",cw-112,88,112,28,16);
                var field=input.GetComponent<RectTransform>();inputParent=field.parent;inputPosition=field.anchoredPosition;inputSize=field.sizeDelta;inputFont=input.textComponent.fontSize;inputStyle=input.textComponent.fontStyle;inputTypeface=input.textComponent.font;var placeholder=(Text)input.placeholder;placeholderFont=placeholder.fontSize;placeholderTypeface=placeholder.font;
                field.SetParent(compactContent,false);field.anchoredPosition=new Vector2(0,-120);field.sizeDelta=new Vector2(cw-116,48);input.textComponent.fontSize=18;input.textComponent.fontStyle=FontStyle.Normal;input.textComponent.rectTransform.offsetMin=new Vector2(24,0);input.textComponent.rectTransform.offsetMax=new Vector2(-24,0);input.textComponent.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");placeholder.fontSize=18;placeholder.font=input.textComponent.font;input.GetComponent<Image>().color=new Color(.95f,.98f,1,1);
                SmallButton("FinishInput",compactContent,"完成输入",cw-108,120,108,48);SmallText("Message",compactContent,"",0,168,cw,32,16);
                SmallButton("RandomName",compactContent,"随机昵称",0,w>=560?202:240,120,48);SmallButton("PrimaryAction",compactContent,"",132,w>=560?202:240,cw-132,48);
                SmallText("Role",compactContent,"",0,0,cw,156,18);
                foreach(RectTransform child in compactContent){
                    if(child.name=="Character preview"||child.name=="Preview caption"||child.name=="Form plate")continue;
                    child.anchoredPosition+=new Vector2(formX+32,-18);if(child.rect.width>cw-24)child.sizeDelta=new Vector2(cw-24,child.sizeDelta.y);
                    var text=child.GetComponent<Text>();if(text)text.color=new Color(.07f,.23f,.39f);
                }
                compactModal=ServerListView.Rect("Leave confirmation",compactRoot,0,0,w,h);compactModal.gameObject.AddComponent<Image>().color=new Color(0,0,0,.94f);
                var modalPanel=ServerListView.Rect("Panel",compactModal,8,Mathf.Max(8,(h-280)/2),w-16,280);var modalImage=modalPanel.gameObject.AddComponent<Image>();modalImage.sprite=Art("panel_celestial");modalImage.type=Image.Type.Sliced;
                SmallText("Modal title",modalPanel,"返回选服？",64,48,w-144,44,22).color=new Color(.07f,.23f,.39f);SmallText("Modal body",modalPanel,"",64,106,w-144,70,16).color=new Color(.07f,.23f,.39f);
                compactTexts["Modal title"].alignment=TextAnchor.MiddleCenter;
                SmallButton("leave_confirm_left",modalPanel,"返回选服",24,190,(w-80)/2,48);SmallButton("leave_confirm_right",modalPanel,"继续编辑",40+(w-80)/2,190,(w-80)/2,48);
                lastKeyboard=-1;
            }
            foreach(Transform child in transform){if(child==compactRoot||child.name=="Background"||child.name=="FooterShade"||information!=null&&child==information.Root)continue;if(!originalScales.ContainsKey(child))originalScales[child]=child.localScale;child.localScale=Vector3.zero;}
            compactRoot.anchoredPosition=origin;compactRoot.localScale=Vector3.one*unit;
            if(compactPortrait){compactPortrait.sprite=portraitReady?Art(appearance=="appearance_male_01"?"portrait_male":"portrait_female"):null;compactPortrait.enabled=compactPortrait.sprite;compactTexts["Preview caption"].text=portraitReady?"初始旅装":"立绘加载失败，请重试";}
            bool create=selected==null;foreach(var id in new[]{"Appearance","Name","Count"})compactTexts[id].gameObject.SetActive(create);foreach(var id in new[]{"Appearance_female","Appearance_male","RandomName","FinishInput"})compactButtons[id].gameObject.SetActive(create);input.gameObject.SetActive(create);compactTexts["Role"].gameObject.SetActive(!create);
            compactTexts["Appearance"].gameObject.SetActive(false);
            compactTexts["Title"].text=create?"创建角色":"选择角色";compactTexts["Count"].text=NicknameCount(input.text)+" / 10";
            compactTexts["Message"].text=string.IsNullOrEmpty(message)?(create?"允许2—10个汉字、字母或数字":"角色资料以服务器返回为准。"):message;
            if(!create)compactTexts["Role"].text=selected.display_name+(string.IsNullOrEmpty(selected.player_id)?"":"\nUID："+selected.player_id)+"\nLv. "+selected.level+" · 初始装扮\n新手引导："+(selected.onboarding_completion_kind=="finished"?"已完成":selected.onboarding_completion_kind=="skipped"?"已跳过":"待完成");
            foreach(var pair in compactButtons){var source=Node(pair.Key);pair.Value.interactable=!informationOpen&&!leaveConfirm&&!busy&&source&&source.GetComponentInChildren<Button>(true).interactable;}
            compactButtons["FinishInput"].interactable=input.interactable&&!informationOpen&&!leaveConfirm&&!busy;
            compactTexts["PrimaryAction label"].text=Node("PrimaryLabel").GetComponentInChildren<Text>(true).text;
            foreach(var sex in new[]{"female","male"})SkinButton("Appearance_"+sex,appearance=="appearance_"+sex+"_01");
            compactModal.gameObject.SetActive(leaveConfirm);compactTexts["Modal body"].text=pending!=null?"操作结果仍待确认，返回后将保留日志。":"草稿会保留在当前应用，返回此服可继续编辑。";foreach(var id in new[]{"leave_confirm_left","leave_confirm_right"})compactButtons[id].interactable=leaveConfirm&&!busy;
            RefreshInputVisual();if(informationOpen)information.Root.SetAsLastSibling();
            keyboard=Mathf.Clamp(keyboard,0,Mathf.Max(0,h-156));compactViewport.sizeDelta=new Vector2(w-24,h-76-keyboard);
            if(lastKeyboard!=keyboard){compactScroll.StopMovement();compactContent.anchoredPosition=new Vector2(0,keyboard>0&&create?120:0);lastKeyboard=keyboard;}
        }
        private static void Drop(GameObject go){if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);}
    }
}
