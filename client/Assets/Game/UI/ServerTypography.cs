using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public static class ServerTypography
    {
        public static void Apply(Transform root)
        {
            var bold=Resources.Load<Font>("GameUI/PrototypeChineseBold");
            var heavy=Resources.Load<Font>("GameUI/PrototypeChineseHeavy");
            foreach(var text in root.GetComponentsInChildren<Text>(true)){
                string id=text.transform.parent.name;
                if(text.fontStyle==FontStyle.Bold&&bold){text.font=bold;text.fontStyle=FontStyle.Normal;}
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
                if(id.StartsWith("Tab_")&&bold){text.font=bold;text.fontStyle=FontStyle.Normal;}
            }
        }
    }
}
