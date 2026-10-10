using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public static class ServerTypography
    {
        public static void Baseline(Text text,float y)
        {
            var effect=text.GetComponent<BootTextSpacing>();if(!effect)effect=text.gameObject.AddComponent<BootTextSpacing>();
            effect.AlignBaseline=true;effect.BaselineFromTop=y+text.rectTransform.anchoredPosition.y;text.SetVerticesDirty();
        }
        public static void Apply(Transform root)
        {
            var bold=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold");
            var heavy=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseHeavy");
            foreach(var text in root.GetComponentsInChildren<Text>(true)){
                string id=text.transform.parent.name;
                if(text.fontStyle==FontStyle.Bold&&bold){text.font=bold;text.fontStyle=FontStyle.Normal;}
                if(id=="ListRetry"||id=="GoRecommended")text.color=Color.white;
                if(id=="EnterLabel"&&heavy){text.font=heavy;text.fontStyle=FontStyle.Normal;}
                if(id.StartsWith("ServerTitle_")||id.StartsWith("ServerStatus_")||id=="SelectedSummary"||id=="RoleHint"||id=="AccountLabel"||id=="GameCaption")text.alignment=TextAnchor.MiddleLeft;
                if(id.StartsWith("ServerTrailing_"))text.alignment=TextAnchor.MiddleRight;
                if(id=="RoleHint"||id.StartsWith("ServerTrailing_"))text.color=new Color(88/255f,117/255f,143/255f);
                if(id=="BackToLogin"){
                    text.alignment=TextAnchor.MiddleLeft;text.rectTransform.anchoredPosition=new Vector2(156,-49);text.rectTransform.sizeDelta=new Vector2(160,50);
                }
                if(id=="Title"){
                    var spacing=text.GetComponent<BootTextSpacing>();if(!spacing)spacing=text.gameObject.AddComponent<BootTextSpacing>();spacing.Spacing=3;spacing.Centered=true;
                }
                switch(id){
                    case "Title":Baseline(text,366);break;
                    case "Subtitle":Baseline(text,402);break;
                    case "BackToLogin":Baseline(text,86);break;
                    case "AccountLabel":Baseline(text,991);break;
                    case "GameCaption":Baseline(text,1033);break;
                    case "FooterTagline":Baseline(text,1040);break;
                    case "SelectedSummary":Baseline(text,855);break;
                    case "RoleHint":Baseline(text,893);break;
                }
                if(id.StartsWith("Tab_")&&bold){text.font=bold;text.fontStyle=FontStyle.Normal;}
            }
        }
    }
}
