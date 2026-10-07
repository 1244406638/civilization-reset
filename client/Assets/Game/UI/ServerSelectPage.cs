using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace CivilizationReset
{
    public sealed partial class ServerSelectPage : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public string id,name,status; }
        [Serializable] public sealed class Reply { public Entry[] servers; }
        private string token,tab="all",account,message="";
        private readonly ServerListCatalog catalog=new ServerListCatalog();
        private ServerListView list;
        private bool prepared,busy,listReady,foreground=true,retry;
        private bool focused=true,paused,routeIssued,modalOpen;
        private PolicyReader information;
        private CanvasGroup informationFade;
        private GameObject returnFocus;private string returnCardId;
        private float modalAge,spinnerAngle;
        public bool ReduceMotion {get;set;}
        public bool FeedbackActive=>isActiveAndEnabled&&foreground;
        private int generation;
        private float listLoadedAt=float.NegativeInfinity;
        private bool ListFresh=>Time.realtimeSinceStartup-listLoadedAt<30;
        private void ExpireList(float now){if(!listReady||now-listLoadedAt<30)return;listReady=false;retry=true;message="服务器列表已过期，请刷新后再进入。";Render();}
        private UnityWebRequest active;
        private readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        public static void Open(BootPage previous,string session){
            var prefab=Resources.Load<GameObject>("UI03/ServerSelectPage");
            var go=prefab?Instantiate(prefab,previous.transform.parent,false):new GameObject("UI03 Server Select",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));
            if(!prefab){go.transform.SetParent(previous.transform.parent,false);go.GetComponent<BootPage>().ResourceFolder="UI03";}
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().Initialize(Resources.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<ServerSelectPage>();page.Prepare();page.token=session;page.account=DevelopmentIdentity.AccountId;page.StartCoroutine(page.Fetch());
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
        }
        private void Start(){Prepare();}
        private Transform Node(string id){return transform.Find(id);}
        private void Show(string id,bool value){var n=Node(id);if(n)n.gameObject.SetActive(value);}
        private void Text(string id,string value){var n=Node(id);if(n){var t=n.GetComponentInChildren<Text>(true);if(t){t.text=value;t.supportRichText=false;}}}
        public void Prepare(){if(prepared)return;prepared=true;ServerTypography.Apply(transform);list=new ServerListView(transform,Art,Select);CreateRefreshButton();information=new PolicyReader(transform,CloseInformation,CloseInformation);information.Close();foreach(var button in GetComponentsInChildren<Button>(true))if(!(button is ServerCardButton))ServerActionButton.Upgrade(button);Message("请从登录页完成本地测试登录",false);Render();}
        private void CloseInformation(){
            modalOpen=false;information.Close();Render();
            if(EventSystem.current){var button=returnFocus?returnFocus.GetComponent<Button>():null;var card=returnFocus?returnFocus.GetComponent<ServerCardButton>():null;EventSystem.current.SetSelectedGameObject(button&&button.IsActive()&&button.IsInteractable()&&(!card||card.BoundId==returnCardId)?returnFocus:null);}
            returnFocus=null;returnCardId=null;
        }
        private void OpenInformation(string title,string body){
            returnFocus=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;var card=returnFocus?returnFocus.GetComponent<ServerCardButton>():null;returnCardId=card?card.BoundId:null;
            modalOpen=true;modalAge=0;information.Open(title,body,"",false);information.ConfigureStatus("选服不会加入对局",false,"返回选服",dialog:true);
            if(!informationFade)informationFade=information.Root.gameObject.AddComponent<CanvasGroup>();informationFade.alpha=ReduceMotion?1:0;Render();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(information.Root.Find("Panel/Return").gameObject);
        }
        public void TickMotion(float delta){
            if(!prepared||!isActiveAndEnabled||!foreground)return;
            if(!modalOpen)list.TickVisual(delta,ReduceMotion);
            if(modalOpen){modalAge+=Mathf.Max(0,delta);informationFade.alpha=ReduceMotion?1:Mathf.Clamp01(modalAge/.12f);}
            if(busy&&!modalOpen){spinnerAngle=ReduceMotion?0:Mathf.Repeat(spinnerAngle+Mathf.Max(0,delta)*360,360);var spinner=Node("ListSpinner");if(spinner&&spinner.gameObject.activeInHierarchy)spinner.localRotation=Quaternion.Euler(0,0,-spinnerAngle);}
        }
        private string SelectionSummary=>catalog.Current==null?"请选择服务器":"已选："+catalog.Current.id+" "+catalog.Current.name;
        private Sprite Art(string key){Sprite sprite;if(art.TryGetValue(key,out sprite))return sprite;var t=Resources.Load<Texture2D>("UI03/"+key);if(!t)return null;sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);art[key]=sprite;return sprite;}
        private void Message(string message,bool retry){
            this.message=message;this.retry=retry;
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","GoRecommended"})Show(id,false);
            Show("EmptyOrFailureTitle",true);Show("EmptyOrFailureHint",false);Text("EmptyOrFailureTitle",message);Show("ListRetry",retry);
        }
        private IEnumerator Fetch(){
            if(!isActiveAndEnabled||busy||!foreground||routeIssued||modalOpen)yield break;
            if(string.IsNullOrEmpty(token)){listReady=false;Message("登录已失效，请返回登录",false);Render();yield break;}
            busy=true;listReady=false;message="正在获取服务器列表…";retry=false;Render();int requestGeneration=++generation;string requestAccount=account;
            string url;if(!ServiceEndpoint.TryUrl("/servers",out url)){busy=false;message=ServiceEndpoint.ConfigurationError;retry=false;Render();yield break;}
            using(var r=UnityWebRequest.Get(url)){
                active=r;r.timeout=8;yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);
                if(requestGeneration!=generation||!foreground||!isActiveAndEnabled||account!=requestAccount||DevelopmentIdentity.AccountId!=requestAccount)yield break;
                if(r.result!=UnityWebRequest.Result.Success){
                    busy=false;
                    if(r.responseCode==401){token=null;message="登录已过期，请返回登录";retry=false;}else{message=r.error!=null&&(r.error.IndexOf("timeout",StringComparison.OrdinalIgnoreCase)>=0||r.error.IndexOf("timed out",StringComparison.OrdinalIgnoreCase)>=0)?"列表加载超时，请重试":"列表加载失败，请重试";retry=true;}Render();
                    active=null;yield break;
                }
                Reply data=null;try{data=JsonUtility.FromJson<Reply>(r.downloadHandler.text);}catch{}
                if(data==null||!catalog.Apply(data.servers)){busy=false;message="列表数据无效，请重试";retry=true;Render();active=null;yield break;}
                listLoadedAt=Time.realtimeSinceStartup;listReady=true;message=catalog.Notice;retry=false;
            }
            active=null;busy=false;Render();
        }
        private void Render(){
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","EmptyOrFailureTitle","EmptyOrFailureHint","ListRetry","GoRecommended","RecommendedHint"})Show(id,false);
            for(int i=0;i<4;i++)foreach(var prefix in new[]{"ServerCard_","ServerTitle_","ServerStatus_","ServerTrailing_","ServerSelected_"})Show(prefix+i,false);
            bool showList=!busy&&listReady&&tab=="all";
            if(list!=null)list.SetEntries(showList?catalog.Entries:new Entry[0],catalog.Selected,showList&&!modalOpen&&foreground);
            Text("SelectedSummary",SelectionSummary);Text("RoleHint",string.IsNullOrEmpty(message)?"角色存档以服务器返回资料为准":message);
            Node("EnterServer").GetComponentInChildren<Button>().interactable=CanEnter();
            Text("EnterLabel","进入角色页");
            foreach(var name in new[]{"recommended","recent","all"}){
                var n=Node("Tab_"+name);var image=n.GetComponentInChildren<Image>();image.sprite=Art(tab==name?"btn_compact_normal":"btn_secondary_normal");n.GetComponentInChildren<Text>().color=tab==name?Color.white:new Color(.07f,.23f,.39f);n.GetComponentInChildren<Button>().interactable=!busy&&!modalOpen&&foreground;
            }
            if(!showList||catalog.Entries.Length==0){string empty=busy||!listReady?message:tab=="recent"?"暂无成功进入记录":tab=="recommended"?"暂无推荐，请查看全部服务器":"暂无服务器";Text("EmptyOrFailureTitle",empty);Show("EmptyOrFailureTitle",true);Show("ListRetry",retry&&!busy);}
            RefreshLayout();
            foreach(var id in new[]{"BackToLogin","Settings","Notice","Help","ListRetry"}){var node=Node(id);if(node)foreach(var button in node.GetComponentsInChildren<Button>(true))button.interactable=foreground&&!modalOpen&&!routeIssued&&(id!="ListRetry"||!busy&&!string.IsNullOrEmpty(token));}
            Show("ListSpinner",busy&&!modalOpen);if(modalOpen)information.Root.SetAsLastSibling();
        }
        private bool CanEnter(){return isActiveAndEnabled&&!routeIssued&&!modalOpen&&foreground&&listReady&&ListFresh&&!busy&&tab=="all"&&!string.IsNullOrEmpty(token)&&account==DevelopmentIdentity.AccountId&&ServerListCatalog.CanEnter(catalog.Current);}
        private void Select(string id){if(!isActiveAndEnabled||routeIssued||modalOpen||busy||!foreground||!listReady||tab!="all")return;if(catalog.Select(id)){message=catalog.Notice;if(!ServerListCatalog.CanEnter(catalog.Current))OpenInformation(ServerListCatalog.StatusLabel(catalog.Current.status),catalog.Current.id+" "+catalog.Current.name+"\n"+catalog.Notice);else Render();}}
        public bool Handle(string id){
            if(prepared)ExpireList(Time.realtimeSinceStartup);
            if(id=="SystemBack"&&isActiveAndEnabled&&foreground&&!routeIssued){if(modalOpen)CloseInformation();else Handle("BackToLogin");return true;}
            if(!isActiveAndEnabled||!foreground||routeIssued||modalOpen||string.IsNullOrEmpty(id))return true;
            if(id=="BackToLogin"){if(busy)return true;Invalidate();busy=true;message="正在退出登录…";Render();StartCoroutine(DevelopmentSession.Logout(token,ok=>{if(!this||!isActiveAndEnabled)return;busy=false;if(ok){token=null;GetComponent<BootPage>().ShowLogin();}else{message="退出请求失败，请检查网络后重试。";Render();}}));return true;}
            if(id=="Settings"||id=="Notice"||id=="Help"){OpenInformation(id=="Help"?"选服帮助":id=="Notice"?"公告":"设置",id=="Help"?"选择服务器后查看角色，选服不会加入对局。\n列表失败时请刷新；登录过期时请返回登录。\n推荐、历史和正式准入服务尚未接入。":"此功能尚未开放。");return true;}
            if(busy)return true;
            if(id.StartsWith("Tab_")){string next=id.Substring(4);if(next!="all"&&next!="recent"&&next!="recommended")return true;if(tab!=next){tab=next;catalog.ChangeTab(tab);if(list!=null)list.Scroll.verticalNormalizedPosition=1;}if(listReady)message=catalog.Notice;Render();return true;}
            if(id.StartsWith("ServerCard_")){int i;if(int.TryParse(id.Substring(11),out i)&&i>=0&&i<catalog.Entries.Length)Select(catalog.Entries[i].id);return true;}
            if(id=="EnterServer"&&CanEnter()){routeIssued=true;CharacterPage.Open(GetComponent<BootPage>(),token,catalog.Selected);return true;}
            if(id=="ListRetry"){StartCoroutine(Fetch());return true;}
            if(id=="GoRecommended"){Handle("Tab_recommended");return true;}
            return true;
        }
        private void Invalidate(){generation++;if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;listReady=false;}
        private void OnApplicationPause(bool value){paused=value;ForegroundChanged();}
        private void OnApplicationFocus(bool value){focused=value;ForegroundChanged();}
        private void ForegroundChanged(){bool next=focused&&!paused;if(next==foreground)return;foreground=next;Invalidate();if(!prepared||routeIssued)return;modalOpen=false;information.Close();if(!foreground){message="返回前台后将重新读取服务器列表。";Render();}else if(isActiveAndEnabled&&!string.IsNullOrEmpty(token))StartCoroutine(Fetch());else Render();}
        private void OnDisable(){Invalidate();token=null;}
        private void Update(){if(prepared&&Input.GetKeyDown(KeyCode.Escape))Handle("SystemBack");}
        private void LateUpdate(){if(!prepared)return;ExpireList(Time.realtimeSinceStartup);if(token!=null&&account!=DevelopmentIdentity.AccountId){Invalidate();token=null;modalOpen=false;information.Close();message="账号已变化，请返回登录。";Render();}else RefreshLayout();TickMotion(Time.unscaledDeltaTime);}
        private void OnDestroy(){list?.Dispose();foreach(var sprite in art.Values)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
    }
}
