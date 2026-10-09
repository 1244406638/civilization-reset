using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BootReferenceDisc : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices){
            vertices.Clear();var rect=rectTransform.rect;var center=rect.center;vertices.AddVert(center,color,Vector2.zero);
            const int segments=48;
            for(int i=0;i<=segments;i++){float angle=i*2*Mathf.PI/segments;vertices.AddVert(center+new Vector2(Mathf.Cos(angle)*rect.width/2,Mathf.Sin(angle)*rect.height/2),color,Vector2.zero);if(i>0)vertices.AddTriangle(0,i+1,i);}
        }
    }
    public sealed partial class BootStatusPage
    {
        private bool dimming;
        private Text referenceHint;
        private Image stateIcon,divider,marker;
        private RectTransform primaryArt,helpArt,iconDisc;
        private Text[] referenceLabels,buttonLabels;
        private Button[] utilityLinks;
        private void PrepareReferenceArt(){
            string[] ids={"Toolbar_settings","Toolbar_notice","Footer_agreement","Footer_privacy"};
            string[] captions={"设置","公告","用户协议","隐私政策"};utilityLinks=new Button[4];
            for(int i=0;i<4;i++){string id=ids[i];Text label;var link=Button("Utility "+id,panel,()=>GetComponent<BootPage>().OpenBootUtility(id),out label);label.text=captions[i];Skin(link,"btn_secondary",new Color(.07f,.23f,.39f));var artwork=SeparateButtonArt(link);artwork.pivot=new Vector2(.5f,.5f);artwork.anchorMin=Vector2.zero;artwork.anchorMax=Vector2.one;artwork.offsetMin=artwork.offsetMax=Vector2.zero;utilityLinks[i]=link;}
            downloadIcon=Art("icon_download");networkIcon=Art("icon_network");
            referenceHint=Label("Status hint",panel,23);
            iconDisc=ServerListView.Rect("Icon disc",panel,0,0,62,62);var disc=iconDisc.gameObject.AddComponent<BootReferenceDisc>();disc.color=new Color32(242,232,206,255);disc.raycastTarget=false;
            stateIcon=ReferenceImage("State icon","icon_network",panel);stateIcon.color=new Color32(18,58,99,255);
            divider=ReferenceImage("Divider","divider_gold",panel);
            marker=ReferenceImage("Progress marker","progress_marker",panel);
            primaryArt=SeparateButtonArt(primary);helpArt=SeparateButtonArt(help);
            referenceLabels=new[]{title,detail,progress,buttonLabel,helpLabel,referenceHint};buttonLabels=new[]{buttonLabel,helpLabel};
        }
        private Image ReferenceImage(string name,string asset,Transform parent){
            var image=ServerListView.Rect(name,parent,0,0,1,1).gameObject.AddComponent<Image>();
            image.sprite=Art(asset);image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private RectTransform SeparateButtonArt(Button button){
            var image=ServerListView.Rect("Artwork",button.transform,0,0,1,1).gameObject.AddComponent<Image>();
            image.sprite=button.image.sprite;image.preserveAspect=true;image.raycastTarget=false;
            button.image.color=Color.clear;button.targetGraphic=image;image.transform.SetAsFirstSibling();return image.rectTransform;
        }
        public void ShowMaintenanceNotice(){
            if(state.State!=Stage.Maintenance)return;
            helpOpen=true;noticeOpen=true;Render();
        }
        private void BindReferenceHint(){
            if(!referenceHint)return;
            referenceHint.text=state.State==Stage.Checking?"正在检查更新，请稍候":state.State==Stage.Downloading?"下载完成后将自动校验，请保持网络连接。":state.State==Stage.Verifying?"正在检查资源完整性，请稍候":state.State==Stage.Activating?"完成后即可进入。":state.State==Stage.Offline?"已下载的资源会为你保留。":state.State==Stage.Maintenance?"维护进展可查看已收到的公告。":state.State==Stage.UpgradeRequired?"完成更新后请重新进入。":"";
        }
        private static void ReferenceText(Text text,float x,float y,float width,float height,int size,float baseline,TextAnchor align){
            Place(text.rectTransform,x,y,width,height);text.fontSize=size;text.alignment=align;
            var effect=text.GetComponent<BootTextSpacing>();if(!effect)effect=text.gameObject.AddComponent<BootTextSpacing>();
            effect.AlignBaseline=true;effect.BaselineFromTop=baseline-y;effect.Spacing=0;effect.Skew=0;
            text.SetVerticesDirty();
        }
        private void LayoutReference(bool small,bool updating,float pw,float ph){
            // Reset every property when returning from desktop to a compact/help layout.
            foreach(var label in referenceLabels){
                var effect=label.GetComponent<BootTextSpacing>();if(!effect)effect=label.gameObject.AddComponent<BootTextSpacing>();effect.AlignBaseline=false;
                label.alignment=TextAnchor.UpperLeft;
            }
            buttonLabel.alignment=helpLabel.alignment=TextAnchor.MiddleCenter;help.gameObject.SetActive(!helpOpen);
            iconDisc.gameObject.SetActive(!small&&!updating&&!helpOpen);
            stateIcon.gameObject.SetActive(!small&&!helpOpen);divider.gameObject.SetActive(!small&&!updating&&!helpOpen);
            referenceHint.gameObject.SetActive(!helpOpen);
            primaryArt.pivot=helpArt.pivot=new Vector2(.5f,.5f);
            primaryArt.anchorMin=helpArt.anchorMin=Vector2.zero;primaryArt.anchorMax=helpArt.anchorMax=Vector2.one;
            primaryArt.offsetMin=helpArt.offsetMin=Vector2.zero;primaryArt.offsetMax=helpArt.offsetMax=Vector2.zero;
            for(int i=0;i<utilityLinks.Length;i++){
                utilityLinks[i].gameObject.SetActive(helpOpen&&!noticeOpen);
                Place(utilityLinks[i].GetComponent<RectTransform>(),20+(i%2)*(pw-32)/2,ph-184+(i/2)*56,(pw-48)/2,48);
            }
            if(small||helpOpen){
                Place(referenceHint.rectTransform,20,ph-160,pw-40,36);referenceHint.fontSize=16;
                // Compact copy stays readable; the detailed message remains scrollable.
                referenceHint.gameObject.SetActive(!helpOpen&&ph>=300);
                if(referenceHint.gameObject.activeSelf)viewport.sizeDelta=new Vector2(viewport.rect.width,Mathf.Max(44,ph-248));
                if(helpOpen&&!noticeOpen)viewport.sizeDelta=new Vector2(viewport.rect.width,Mathf.Max(44,ph-264));
                UpdateMarker();return;
            }
            detail.color=referenceHint.color=new Color32(93,119,146,255);
            if(updating){
                ReferenceText(title,80,19,485,47,29,54,TextAnchor.UpperLeft);
                ReferenceText(progress,575,19,94,47,32,54,TextAnchor.UpperRight);
                Place(viewport,40,62,634,36);
                ReferenceText(detail,0,0,634,36,22,26,TextAnchor.UpperLeft);
                ReferenceText(referenceHint,40,138,630,37,23,169,TextAnchor.UpperLeft);
                Place(stateIcon.rectTransform,40,30,24,24);
                stateIcon.sprite=downloadIcon;
                Place(track,40,104,634,22);fill.sizeDelta=new Vector2(634,22);
                primary.gameObject.SetActive(false);help.gameObject.SetActive(false);
            }else{
                // Source panel is (555,333,810,420); all coordinates below are local.
                panel.anchoredPosition+=new Vector2(0,-3*layoutUnit);
                ReferenceText(title,70,112,670,60,40,153,TextAnchor.UpperCenter);
                Place(viewport,60,177,690,78);
                ReferenceText(detail,0,0,690,78,27,29,TextAnchor.UpperCenter);
                bool longMessage=detail.preferredHeight>42;
                referenceHint.gameObject.SetActive(!longMessage);
                ReferenceText(referenceHint,60,217,690,40,23,245,TextAnchor.UpperCenter);
                Place(iconDisc,374,42,62,62);
                Place(stateIcon.rectTransform,385,53,40,40);stateIcon.sprite=networkIcon;
                Place(divider.rectTransform,126,265,558,11);
                Place(help.GetComponent<RectTransform>(),65,289,344,112);
                Place(primary.GetComponent<RectTransform>(),417,289,344,112);
                primaryArt.pivot=helpArt.pivot=new Vector2(0,1);
                primaryArt.anchorMin=primaryArt.anchorMax=helpArt.anchorMin=helpArt.anchorMax=new Vector2(0,1);
                Place(helpArt,10,21,324,72);Place(primaryArt,10,15,324,83);
                // Labels retain stretched anchors; their baseline is 67 below the hit top.
                foreach(var label in buttonLabels){
                    label.fontSize=27;
                    var effect=label.GetComponent<BootTextSpacing>();effect.AlignBaseline=true;effect.BaselineFromTop=67;
                }
            }
            UpdateMarker();
        }
        private Sprite downloadIcon,networkIcon;
        private void UpdateMarker(){
            if(!marker)return;
            bool visible=track.gameObject.activeInHierarchy&&Progress.HasValue&&!helpOpen;
            marker.gameObject.SetActive(visible);if(!visible)return;
            float size=track.rect.height>=22?36:20;
            Place(marker.rectTransform,track.anchoredPosition.x+Mathf.Clamp(track.rect.width*shownProgress,size/2,track.rect.width-size/2)-size/2,-track.anchoredPosition.y+track.rect.height/2-size/2,size,size);
        }
    }
}
