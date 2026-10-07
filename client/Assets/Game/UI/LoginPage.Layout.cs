using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CivilizationReset
{
    public sealed partial class LoginPage
    {
        private PolicyReader reader;
        private RectTransform compactRoot;
        private Vector2 compactSize;
        private readonly Dictionary<Transform,Vector3> originalScales=new Dictionary<Transform,Vector3>();
        private readonly Dictionary<string,Button> compactButtons=new Dictionary<string,Button>();
        private RectTransform spinner;
        private Text compactHint,compactConsent,compactLogin;
        public void TickActivity(float time){if(spinner)spinner.localRotation=Quaternion.Euler(0,0,-time*360);}
        private void LateUpdate(){if(prepared){RefreshLayout();TickActivity(Time.unscaledTime);}}
        private void RefreshLayout(){
            if(reader==null||!isActiveAndEnabled)return;var parent=(RectTransform)transform;var safe=Screen.safeArea;
            float density=Application.isMobilePlatform&&Screen.dpi>0?Mathf.Clamp(Screen.dpi/160f,1,4):1;
            float scale=Mathf.Min(Screen.width/Mathf.Max(1,parent.rect.width),Screen.height/Mathf.Max(1,parent.rect.height));
            float unit=Mathf.Min(parent.rect.width/Mathf.Max(1,Screen.width),parent.rect.height/Mathf.Max(1,Screen.height))*density;
            LayoutForSize(25*scale/density<14,safe.width/density,safe.height/density,new Vector2(safe.x*parent.rect.width/Mathf.Max(1,Screen.width),-(Screen.height-safe.yMax)*parent.rect.height/Mathf.Max(1,Screen.height)),unit);
        }
        private static Text CompactText(Transform parent,string value,float x,float y,float w,float h,int size){var t=ServerListView.Rect("Label",parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=Resources.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=size;t.text=value;t.supportRichText=false;t.raycastTarget=false;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        private Text CompactButton(string id,string title,float x,float y,float w,float h){var rect=ServerListView.Rect(id,compactRoot,x,y,w,h);rect.gameObject.AddComponent<Image>().color=new Color(.08f,.28f,.46f,1);var b=rect.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>Handle(id));compactButtons[id]=b;var text=CompactText(rect,title,4,0,w-8,h,18);rect.gameObject.AddComponent<BootPressFeedback>().Bind(new[]{text});return text;}
        public void LayoutForSize(bool small,float w,float h,Vector2 origin,float unit){
            if(reader==null||!isActiveAndEnabled)return;
            if(!small){foreach(var pair in originalScales)if(pair.Key)pair.Key.localScale=pair.Value;originalScales.Clear();if(compactRoot){compactRoot.gameObject.SetActive(false);Remove(compactRoot.gameObject);compactRoot=null;compactButtons.Clear();}}
            else {
                if(!compactRoot||compactSize!=new Vector2(w,h)){
                    if(compactRoot){compactRoot.gameObject.SetActive(false);Remove(compactRoot.gameObject);}compactButtons.Clear();compactSize=new Vector2(w,h);
                    compactRoot=ServerListView.Rect("Compact login",transform,0,0,w,h);compactRoot.gameObject.AddComponent<Image>().color=new Color(.025f,.095f,.18f,1);
                    float cw=Mathf.Min(w-32,520),left=(w-cw)/2;
                    CompactText(compactRoot,"文明重置：逆转玩家",left,12,cw,44,24);
                    compactHint=CompactText(compactRoot,"",left,64,cw,56,16);
                    compactLogin=CompactButton("LoginButton","一键登录",left,132,cw,56);
                    compactConsent=CompactButton("ConsentCheckbox","□ 我已阅读并同意",left,200,cw,44);
                    float half=(cw-8)/2;CompactButton("TermsLink","用户协议",left,252,half,44);CompactButton("PrivacyLink","隐私政策",left+half+8,252,half,44);
                }
                foreach(Transform child in transform){if(child==compactRoot||child==reader.Root||child==spinner)continue;if(!originalScales.ContainsKey(child))originalScales[child]=child.localScale;child.localScale=Vector3.zero;}
                compactRoot.anchoredPosition=origin;compactRoot.localScale=Vector3.one*unit;
                var source=transform.Find("StatusHint");compactHint.text=source?source.GetComponentInChildren<Text>(true).text:"";
                if(source)compactHint.color=source.GetComponentInChildren<Text>(true).color.r>.5f?new Color(1,.65f,.35f):Color.white;
                bool consent=previewConsent,busy=waiting;string login="一键登录";
#if UNITY_EDITOR
                var test=GetComponent<LocalApiTest>();if(test){consent=test.HasConsent;busy=waiting||test.IsBusy;login="测试登录";}
#endif
                compactConsent.color=consentAttention?new Color(1,.65f,.35f):Color.white;
                compactConsent.text=consent?"已勾选：我已阅读并同意":"未勾选：我已阅读并同意";var label=transform.Find("LoginLabel");compactLogin.text=label?label.GetComponentInChildren<Text>(true).text:(busy?"请稍候…":login);
                foreach(var button in compactButtons.Values)button.interactable=!policyOpen&&!busy;
            }
            if(!spinner){spinner=ServerListView.Rect("Login activity",transform,0,0,32,32);for(int i=0;i<8;i++){var tick=ServerListView.Rect("Tick",spinner,16+Mathf.Sin(i*Mathf.PI/4)*12,-16-Mathf.Cos(i*Mathf.PI/4)*12,3,7);var image=tick.gameObject.AddComponent<Image>();image.color=new Color(.35f,.7f,1,(i+1)/8f);image.raycastTarget=false;}}
            spinner.gameObject.SetActive(waiting&&!policyOpen);spinner.localScale=Vector3.one*unit;spinner.anchoredPosition=origin+new Vector2((small?w/2+Mathf.Min(w-32,520)/2-36:(w-1920)/2+1530)*unit,-(small?170:(h-1080)/2+700)*unit);spinner.SetAsLastSibling();
            reader.Layout(small,w,h,origin,unit,((RectTransform)transform).rect.size);if(policyOpen)reader.Root.SetAsLastSibling();
        }
        private static void Remove(GameObject go){if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);}
    }
}
