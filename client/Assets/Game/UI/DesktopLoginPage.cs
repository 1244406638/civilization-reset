using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
namespace CivilizationReset {
    public sealed class DesktopLoginPage : MonoBehaviour {
        [Serializable] class Payload {public string username,password,invite_code,agreement_version="desktop-private-v1";}
        [Serializable] class Envelope {public DevelopmentSession.Data data;public string code;}
        LoginPage page;GameObject panel,overlay;InputField username,password,invite;Text status,title,submitText;bool registering,busy,consent,routed;UnityWebRequest active;
        readonly System.Collections.Generic.List<Sprite> accountArt=new System.Collections.Generic.List<Sprite>();
        Sprite Art(string name){var texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI02/"+name);var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,name=="panel_celestial"?new Vector4(300,240,320,220):Vector4.zero);accountArt.Add(sprite);return sprite;}
        void OnDestroy(){foreach(var sprite in accountArt)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
        const string Notice="朋友封闭内测说明：账号用于登录、存档和联机；服务端保存账号、加盐密码摘要及游戏进度，不保存明文密码。内测数据可能重置，无充值或正式运营承诺。邀请码仅在注册时使用。请勿使用其他网站的密码。";
        void Start(){page=GetComponent<LoginPage>();page.Prepare();page.SetWaiting(false);page.TestHint("朋友内测 · 账号密码登录");var label=transform.Find("LoginLabel");if(label)label.GetComponentInChildren<Text>().text="账号登录";}
        public bool Handle(string id){
            if(id=="TermsLink"||id=="PrivacyLink"){page.TestPolicy("朋友内测说明",Notice,"desktop-private-v1");return true;}
            if(id=="ConsentCheckbox"){consent=!consent;page.SetConsentDisplay(consent);return true;}
            if(id!="LoginButton")return false;
            if(!consent){page.RequireConsent();return true;}
            if(!panel)CreatePanel();overlay.SetActive(true);LayoutOverlay();return true;
        }
        RectTransform Rect(string name,Transform parent,float x,float y,float width,float height){var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(width,height);r.anchoredPosition=new Vector2(x,y);return r;}
        Text Label(Transform parent,string name,string value,float x,float y,float w,float h,int size=24){var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");t.fontSize=size;t.text=value;t.color=new Color(.06f,.2f,.35f);t.alignment=TextAnchor.MiddleCenter;t.supportRichText=false;t.raycastTarget=false;return t;}
        InputField Field(string name,float y,string hint,bool secret=false){var r=Rect(name,panel.transform,0,y,500,48);r.gameObject.AddComponent<Image>().color=Color.white;var input=r.gameObject.AddComponent<InputField>();var text=Label(r,"Text","",0,0,475,44,22);text.alignment=TextAnchor.MiddleLeft;var placeholder=Label(r,"Placeholder",hint,0,0,475,44,20);placeholder.alignment=TextAnchor.MiddleLeft;placeholder.color=Color.gray;input.textComponent=text;input.placeholder=placeholder;input.characterLimit=secret?128:name=="Username"?32:128;input.contentType=secret?InputField.ContentType.Password:InputField.ContentType.Standard;return input;}
        Text Button(string name,string value,float x,float y,Action action){var r=Rect(name,panel.transform,x,y,240,46);var art=r.gameObject.AddComponent<Image>();art.sprite=Art(name=="Submit"?"btn_compact_normal":"btn_secondary_normal");art.preserveAspect=true;var b=r.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>{if(!busy)action();});var label=Label(r,"Label",value,0,0,210,44,22);label.color=name=="Submit"?Color.white:new Color(.06f,.2f,.35f);return label;}
        void CreatePanel(){
            overlay=Rect("Account overlay",transform,0,0,0,0).gameObject;
            var cover=(RectTransform)overlay.transform;cover.anchorMin=Vector2.zero;cover.anchorMax=Vector2.one;cover.offsetMin=cover.offsetMax=Vector2.zero;
            overlay.AddComponent<Image>().color=new Color(0,0,0,.55f);
            panel=Rect("Desktop account",overlay.transform,0,0,600,470).gameObject;var plate=panel.AddComponent<Image>();plate.sprite=Art("panel_celestial");plate.type=Image.Type.Sliced;plate.pixelsPerUnitMultiplier=5;
            title=Label(panel.transform,"Title","内测账号登录",0,195,560,45,30);
            username=Field("Username",120,"账号：3–32位字母、数字、下划线");password=Field("Password",55,"密码：10–128个字符",true);invite=Field("Invite",-10,"邀请码（仅注册需要）");invite.gameObject.SetActive(false);
            status=Label(panel.transform,"Status","首次使用请点“注册账号”",0,-75,550,65,20);
            submitText=Button("Submit","登录",135,-150,()=>StartCoroutine(Submit()));Button("Switch","注册／登录切换",-135,-150,()=>{registering=!registering;title.text=registering?"邀请注册":"内测账号登录";submitText.text=registering?"注册并登录":"登录";invite.gameObject.SetActive(registering);status.text=registering?"需要有效的一次性邀请码":"输入已有账号与密码";});Button("Close","返回",0,-210,()=>{password.text="";invite.text="";overlay.SetActive(false);});
            panel.transform.SetAsLastSibling();
        }
        public bool OwnsOverlay(Transform child){return overlay&&child==overlay.transform;}
        public bool IsOpen=>overlay&&overlay.activeSelf;
        public void LayoutOverlay(){
            if(!IsOpen)return;
            var parent=(RectTransform)transform;var safe=Screen.safeArea;
            float sw=Mathf.Max(1,Screen.width),sh=Mathf.Max(1,Screen.height);
            float w=parent.rect.width*safe.width/sw,h=parent.rect.height*safe.height/sh;
            panel.transform.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(w/640f,h/510f));
            ((RectTransform)panel.transform).anchoredPosition=new Vector2(parent.rect.width*(safe.center.x/sw-.5f),parent.rect.height*(safe.center.y/sh-.5f));
            overlay.transform.localScale=Vector3.one;overlay.transform.SetAsLastSibling();
        }
        IEnumerator Submit(){
            if(busy||routed)yield break;string url;
            if(!ServiceEndpoint.TryUrl(registering?"/v1/auth/desktop/register":"/v1/auth/desktop/login",out url)){status.text=ServiceEndpoint.ConfigurationError;yield break;}
            var payload=new Payload{username=username.text,password=password.text,invite_code=registering?invite.text:null};busy=true;status.text="正在验证，请稍候…";
            using(var r=new UnityWebRequest(url,"POST")){
                active=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");r.timeout=10;r.redirectLimit=0;yield return DesktopTransport.Send(r);
                active=null;busy=false;Envelope result=null;try{result=JsonUtility.FromJson<Envelope>(r.downloadHandler.text);}catch{}
                if(r.result!=UnityWebRequest.Result.Success||result==null||!DevelopmentSession.Valid(result.data)){var code=result==null?null:result.code;status.text=code=="INVITE_INVALID"?"邀请码无效、过期或已使用。":code=="ACCOUNT_EXISTS"?"账号已存在，请切换登录。":code=="INVALID_CREDENTIALS"?"账号或密码错误。":code=="RATE_LIMITED"?"尝试过于频繁，请15分钟后重试。":code=="INVALID_ARGUMENT"?"请检查账号和密码长度。":code=="SERVER_MAINTENANCE"?"服务器维护中，请稍后重试。":"连接失败，请检查网络后重试。";yield break;}
                password.text="";invite.text="";DevelopmentSession.Accept(result.data);routed=true;ServerSelectPage.Open(GetComponent<BootPage>(),result.data.token);
            }
        }
        void OnDisable(){if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;if(password)password.text="";}
    }
}
