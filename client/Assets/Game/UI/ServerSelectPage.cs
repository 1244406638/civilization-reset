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
        [Serializable] public sealed class Entry { public string id,server_id,world_id,name,status;public bool recommended,recent,compatible=true;public int min_client_build; }
        [Serializable] public sealed class Reply { public Entry[] servers;public string last_server_id,last_world_id,resume_server_id; }
        [Serializable] sealed class Envelope {public Reply data;}
        [Serializable] sealed class Build {public int client_build;}
        [Serializable] sealed class AdmissionRequest {public string server_id;public int client_build;}
        [Serializable] sealed class Admission {public string server_id,world_id;}
        [Serializable] sealed class AdmissionReply {public Admission data;public string code;}
        private int clientBuild;
        private string token,tab="all",account,message="";
        private readonly ServerListCatalog catalog=new ServerListCatalog();
        private ServerListView list;
        private bool prepared,busy,listReady,foreground=true,retry,loggingOut;
        private bool focused=true,paused,routeIssued,modalOpen,settingsOpen;
        private PolicyReader information;private EntryAnnouncements announcements;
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
            var prefab=CivilizationReset.Content.ContentAssets.Load<GameObject>("UI03/ServerSelectPage");
            var go=prefab?Instantiate(prefab,previous.transform.parent,false):new GameObject("UI03 Server Select",typeof(RectTransform),typeof(BootPage),typeof(ServerSelectPage));
            if(!prefab){go.transform.SetParent(previous.transform.parent,false);go.GetComponent<BootPage>().ResourceFolder="UI03";}
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<BootPage>().Initialize(CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese"),null);
            var page=go.GetComponent<ServerSelectPage>();page.Prepare();page.token=session;page.account=DevelopmentIdentity.AccountId;page.StartCoroutine(page.Fetch());
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
        }
        private void Start(){Prepare();}
        private Transform Node(string id){return transform.Find(id);}
        private void Show(string id,bool value){var n=Node(id);if(n)n.gameObject.SetActive(value);}
        private void Text(string id,string value){var n=Node(id);if(n){var t=n.GetComponentInChildren<Text>(true);if(t){t.text=value;t.supportRichText=false;}}}
        public void Prepare(){if(prepared)return;prepared=true;ServerTypography.Apply(transform);list=new ServerListView(transform,Art,Select);CreateRefreshButton();information=new PolicyReader(transform,CloseInformation,InformationAction);information.Close();announcements=new EntryAnnouncements(this,information,()=>foreground&&!routeIssued,"返回选服");foreach(var button in GetComponentsInChildren<Button>(true))if(!(button is ServerCardButton))ServerActionButton.Upgrade(button);Message("请从登录页完成本地测试登录",false);Render();}
        private void CloseInformation(){
            announcements?.Close();settingsOpen=false;modalOpen=false;information.Close();Render();
            if(EventSystem.current){var button=returnFocus?returnFocus.GetComponent<Button>():null;var card=returnFocus?returnFocus.GetComponent<ServerCardButton>():null;EventSystem.current.SetSelectedGameObject(button&&button.IsActive()&&button.IsInteractable()&&(!card||card.BoundId==returnCardId)?returnFocus:null);}
            returnFocus=null;returnCardId=null;
        }
        private void InformationAction(){
            if(announcements!=null&&announcements.IsOpen){announcements.Action();return;}
            if(!settingsOpen){CloseInformation();return;}
            if(!isActiveAndEnabled||!foreground||routeIssued)return;
            ReduceMotion=!ReduceMotion;information.ConfigureStatus("仅本次选服页生效",true,"返回选服","减少动态："+(ReduceMotion?"开启":"关闭"),true);Render();
        }
        private void OpenInformation(string title,string body){
            settingsOpen=false;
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
        private string SelectionSummary=>catalog.Current==null?"请选择服务器":"已选："+catalog.Current.name+(string.IsNullOrWhiteSpace(catalog.Current.world_id)?"":" · "+(catalog.Current.world_id=="development-main"?"开发世界":catalog.Current.world_id));
        private Sprite Art(string key){Sprite sprite;if(art.TryGetValue(key,out sprite))return sprite;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI03/"+key);if(!t)return null;sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200);art[key]=sprite;return sprite;}
        private void Message(string message,bool retry){
            this.message=message;this.retry=retry;
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","GoRecommended"})Show(id,false);
            Show("EmptyOrFailureTitle",true);Show("EmptyOrFailureHint",false);Text("EmptyOrFailureTitle",message);Show("ListRetry",retry);
        }
        private IEnumerator Fetch(){
            if(!isActiveAndEnabled||busy||!foreground||routeIssued||modalOpen)yield break;
            if(string.IsNullOrEmpty(token)){listReady=false;Message("登录已失效，请返回登录",false);Render();yield break;}
            busy=true;listReady=false;message="正在获取服务器列表…";retry=false;Render();int requestGeneration=++generation;string requestAccount=account;
            try{clientBuild=JsonUtility.FromJson<Build>(CivilizationReset.Content.ContentAssets.Load<TextAsset>("BootstrapConfig").text).client_build;}catch{clientBuild=0;}
            string url;if(!ServiceEndpoint.TryUrl("/v1/servers",out url)){busy=false;message=ServiceEndpoint.ConfigurationError;retry=false;Render();yield break;}
            using(var r=UnityWebRequest.Get(url)){
                active=r;r.timeout=8;yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);
                if(requestGeneration!=generation||!foreground||!isActiveAndEnabled||account!=requestAccount||DevelopmentIdentity.AccountId!=requestAccount)yield break;
                if(r.result!=UnityWebRequest.Result.Success){
                    busy=false;
                    if(r.responseCode==401){token=null;message="登录已过期，请返回登录";retry=false;}else{message=r.error!=null&&(r.error.IndexOf("timeout",StringComparison.OrdinalIgnoreCase)>=0||r.error.IndexOf("timed out",StringComparison.OrdinalIgnoreCase)>=0)?"列表加载超时，请重试":"列表加载失败，请重试";retry=true;}Render();
                    active=null;yield break;
                }
                Reply data=null;try{data=JsonUtility.FromJson<Envelope>(r.downloadHandler.text).data;if(data.servers==null||data.servers.Length>300)throw new Exception();foreach(var e in data.servers){if(e==null||string.IsNullOrWhiteSpace(e.server_id)||string.IsNullOrWhiteSpace(e.world_id)||e.min_client_build<1||Array.IndexOf(new[]{"normal","busy","full","maintenance","coming_soon"},e.status)<0)throw new Exception();e.id=e.server_id;e.recent=e.id==data.last_server_id&&e.world_id==data.last_world_id;e.compatible=clientBuild>=e.min_client_build&&clientBuild>0;}}catch{data=null;}
                if(data==null||!catalog.Apply(data.servers)){busy=false;message="列表数据无效，请重试";retry=true;Render();active=null;yield break;}
                listLoadedAt=Time.realtimeSinceStartup;listReady=true;message=catalog.Notice;retry=false;
                if(!string.IsNullOrEmpty(data.last_server_id)&&!Array.Exists(catalog.Entries,e=>e.recent&&ServerListCatalog.CanEnter(e)))message="上次服务器暂不可用，请选择推荐服务器。";
                if(!string.IsNullOrEmpty(data.resume_server_id)&&Array.Exists(catalog.Entries,e=>e.id==data.resume_server_id)){tab="all";catalog.Select(data.resume_server_id);message="存在未结束对局，请优先进入原服务器恢复；维护期间请稍后重试。";}
            }
            active=null;busy=false;Render();
        }
        private void Render(){
            foreach(var id in new[]{"ListSpinner","ListLoadingTitle","EmptyOrFailureIcon","EmptyOrFailureTitle","EmptyOrFailureHint","ListRetry","GoRecommended","RecommendedHint"})Show(id,false);
            for(int i=0;i<4;i++)foreach(var prefix in new[]{"ServerCard_","ServerTitle_","ServerStatus_","ServerTrailing_","ServerSelected_"})Show(prefix+i,false);
            var visible=catalog.Visible(tab);bool showList=!busy&&listReady;
            if(list!=null)list.SetEntries(showList?visible:new Entry[0],catalog.Selected,showList&&!modalOpen&&foreground);
            Text("SelectedSummary",SelectionSummary);var summary=Node("SelectedSummary").GetComponentInChildren<Text>(true);summary.horizontalOverflow=HorizontalWrapMode.Overflow;ServerListView.FitText(summary,summary.rectTransform.rect.width);Text("RoleHint",string.IsNullOrEmpty(message)?"角色存档以服务器返回资料为准":message);
            Node("EnterServer").GetComponentInChildren<Button>().interactable=CanEnter();
            Text("EnterLabel","进入角色页");
            foreach(var name in new[]{"recommended","recent","all"}){
                var n=Node("Tab_"+name);ServerTypography.Baseline(n.GetComponentInChildren<Text>(),tab==name?459:454);var image=n.GetComponentInChildren<Image>();image.sprite=Art(tab==name?"btn_compact_normal":"btn_secondary_normal");n.GetComponentInChildren<Text>().color=tab==name?Color.white:new Color(.07f,.23f,.39f);n.GetComponentInChildren<Button>().interactable=!busy&&!modalOpen&&foreground;
            }
            if(!showList||visible.Length==0){string empty=busy||!listReady?message:tab=="recent"?"暂无成功进入记录":tab=="recommended"?"暂无推荐，请查看全部服务器":"暂无服务器";Text("EmptyOrFailureTitle",empty);Show("EmptyOrFailureTitle",true);Show("ListRetry",retry&&!busy);Show("EmptyOrFailureIcon",retry&&!busy);if(retry&&!busy){Text("EmptyOrFailureHint","请检查网络后重试");Show("EmptyOrFailureHint",true);}}
            RefreshLayout();
            foreach(var id in new[]{"BackToLogin","Settings","Notice","Help","ListRetry"}){var node=Node(id);if(node)foreach(var button in node.GetComponentsInChildren<Button>(true))button.interactable=foreground&&!modalOpen&&!routeIssued&&(id!="ListRetry"||!busy&&!string.IsNullOrEmpty(token));}
            Show("ListSpinner",busy&&!modalOpen);if(modalOpen)information.Root.SetAsLastSibling();
        }
        private bool CanEnter(){return isActiveAndEnabled&&!routeIssued&&!modalOpen&&foreground&&listReady&&ListFresh&&!busy&&!string.IsNullOrEmpty(token)&&account==DevelopmentIdentity.AccountId&&Array.Exists(catalog.Visible(tab),e=>e.id==catalog.Selected)&&ServerListCatalog.CanEnter(catalog.Current);}
        private void Select(string id){if(!isActiveAndEnabled||routeIssued||modalOpen||busy||!foreground||!listReady||!Array.Exists(catalog.Visible(tab),e=>e.id==id))return;if(catalog.Select(id)){message=catalog.Notice;if(!ServerListCatalog.CanEnter(catalog.Current))OpenInformation(catalog.Current.compatible?ServerListCatalog.StatusLabel(catalog.Current.status):"需要更新客户端",catalog.Current.name+"\n"+(catalog.Current.compatible?catalog.Notice:"当前构建版本不足，请更新后重试。"));else Render();}}
        private IEnumerator Enter(){
            if(!CanEnter())yield break;var chosen=catalog.Current;busy=true;message="正在校验服务器准入…";Render();int stamp=++generation;
            string url;if(!ServiceEndpoint.TryUrl("/v1/servers/enter",out url)){busy=false;message=ServiceEndpoint.ConfigurationError;Render();yield break;}
            string failure="服务器准入失败，请刷新后重试。";
            using(var r=new UnityWebRequest(url,"POST")){
                active=r;r.timeout=8;r.redirectLimit=0;r.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new AdmissionRequest{server_id=chosen.id,client_build=clientBuild})));r.downloadHandler=new DownloadHandlerBuffer();r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);
                if(stamp!=generation||!foreground||!isActiveAndEnabled||account!=DevelopmentIdentity.AccountId)yield break;
                AdmissionReply response=null;try{response=JsonUtility.FromJson<AdmissionReply>(r.downloadHandler.text);}catch{}
                active=null;busy=false;
                if(r.result==UnityWebRequest.Result.Success&&response?.data!=null&&response.data.server_id==chosen.id&&response.data.world_id==chosen.world_id){routeIssued=true;CharacterPage.Open(GetComponent<BootPage>(),token,chosen.id,response.data.world_id);yield break;}
                if(r.responseCode==401){token=null;message="登录已失效，请返回登录。";Render();yield break;}
                if(response?.code=="SERVER_UNAVAILABLE")failure="服务器状态已变化，请重新选择。";
                if(response?.code=="CLIENT_UPGRADE_REQUIRED")failure="请更新客户端后再进入。";
                if(response?.code=="ACTIVE_MATCH_REQUIRES_RETURN")failure="存在未结束对局，请先返回原服务器恢复。";
            }
            yield return Fetch();if(stamp+1==generation&&isActiveAndEnabled){message=failure;Render();}
        }
        public bool Handle(string id){
            if(prepared)ExpireList(Time.realtimeSinceStartup);
            if(id=="SystemBack"&&isActiveAndEnabled&&foreground&&!routeIssued){if(modalOpen)CloseInformation();else Handle("BackToLogin");return true;}
            if(!isActiveAndEnabled||!foreground||routeIssued||modalOpen||string.IsNullOrEmpty(id))return true;
            if(id=="BackToLogin"){if(loggingOut)return true;Invalidate();busy=true;loggingOut=true;message="正在退出登录…";Render();StartCoroutine(DevelopmentSession.Logout(token,ok=>{if(!this||!isActiveAndEnabled)return;busy=false;loggingOut=false;if(ok){token=null;GetComponent<BootPage>().ShowLogin();}else{message="退出请求失败，请检查网络后重试。";Render();}}));return true;}
            if(id=="Settings"||id=="Notice"||id=="Help"){
                OpenInformation(id=="Help"?"选服帮助":id=="Notice"?"公告":"选服设置",id=="Help"?"选择服务器后查看角色，选服不会加入对局。\n列表失败时请刷新；登录过期时请返回登录。\n推荐与最近使用以服务器记录为准。满服、维护或未开放时请查看说明。":id=="Notice"?"正在加载公告…":"减少动态可关闭卡片选择过渡和加载旋转，不会停止网络请求。");
                if(id=="Notice")announcements.Open(token);
                if(id=="Settings"){settingsOpen=true;information.ConfigureStatus("仅本次选服页生效",true,"返回选服","减少动态："+(ReduceMotion?"开启":"关闭"),true);Render();}return true;
            }
            if(busy)return true;
            if(id.StartsWith("Tab_")){string next=id.Substring(4);if(next!="all"&&next!="recent"&&next!="recommended")return true;if(tab!=next){tab=next;catalog.ChangeTab(tab);if(list!=null)list.Scroll.verticalNormalizedPosition=1;}if(listReady)message=catalog.Notice;Render();return true;}
            if(id.StartsWith("ServerCard_")){int i;var visible=catalog.Visible(tab);if(int.TryParse(id.Substring(11),out i)&&i>=0&&i<visible.Length)Select(visible[i].id);return true;}
            if(id=="EnterServer"&&CanEnter()){StartCoroutine(Enter());return true;}
            if(id=="ListRetry"){StartCoroutine(Fetch());return true;}
            if(id=="GoRecommended"){Handle("Tab_recommended");return true;}
            return true;
        }
        private void Invalidate(){announcements?.Close();generation++;if(active!=null)active.Abort();StopAllCoroutines();active=null;busy=false;listReady=false;}
        private void OnApplicationPause(bool value){paused=value;ForegroundChanged();}
        private void OnApplicationFocus(bool value){focused=value;ForegroundChanged();}
        private void ForegroundChanged(){bool next=focused&&!paused;if(next==foreground)return;foreground=next;Invalidate();if(!prepared||routeIssued)return;modalOpen=false;information.Close();if(!foreground){message="返回前台后将重新读取服务器列表。";Render();}else if(isActiveAndEnabled&&!string.IsNullOrEmpty(token))StartCoroutine(Fetch());else Render();}
        private void OnDisable(){Invalidate();token=null;loggingOut=false;}
        private void Update(){if(prepared&&Input.GetKeyDown(KeyCode.Escape))Handle("SystemBack");}
        private void LateUpdate(){if(!prepared)return;ExpireList(Time.realtimeSinceStartup);if(token!=null&&account!=DevelopmentIdentity.AccountId){Invalidate();token=null;modalOpen=false;information.Close();message="账号已变化，请返回登录。";Render();}else RefreshLayout();TickMotion(Time.unscaledDeltaTime);}
        private void OnDestroy(){list?.Dispose();foreach(var sprite in art.Values)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
    }
}
