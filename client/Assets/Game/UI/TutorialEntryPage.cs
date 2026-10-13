using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace CivilizationReset
{
    // Entry/skip/lobby adapter only. No training completion is inferred by this page.
    public sealed class TutorialEntryPage : MonoBehaviour
    {
        [Serializable] private sealed class Role { public string role_id,player_id,world_id,display_name,appearance_id,onboarding_completion_kind;public int level,revision; }
        [Serializable] private sealed class Snapshot { public LobbyView.Feature[] features;public LobbyView.DevelopmentSummary development_summary;public LobbyView.Notifications development_notifications;public LobbyView.DevelopmentMap development_map;public Role role,profile;public string server_id,scope;public MatchAccess match_access;public LobbyReply world_summary,leaderboard_summary;public bool wallet_available,room_preview_available;public bool can_skip,training_available,matching_available;public int progress_revision; }
        [Serializable] private sealed class MatchAccess {public bool allowed;public string block_reason;}
        [Serializable] private sealed class LobbyEnvelope {public Snapshot data;}
        [Serializable] private sealed class RequestData { public string server_id,role_id,mutation_id;public int expected_revision; }
        [Serializable] private sealed class Status { public string kind; }
        private CharacterPage previous;private string token,server,roleId,skipPayload,skipId,destination;private Snapshot snapshot;
        [Serializable] private sealed class LobbyRequest {public string server_id,role_id,page_instance_id,request_id;}
        [Serializable] private sealed class LobbyReply {public string server_id,role_id,page_instance_id,request_id,kind,message,code;public LobbyCampaign campaign;public LobbyRanking ranking;}
        private readonly string pageId=Guid.NewGuid().ToString("N");private readonly LobbyCampaignStore campaigns=new LobbyCampaignStore();
        private readonly LobbyRankingStore rankings=new LobbyRankingStore();private UnityWebRequest rankingRequest;private bool rankingBusy,rankingRequested=true;private float rankingExpires;private string rankingState="loading";
        private UnityWebRequest summaryRequest;private bool summaryBusy;private float summaryExpires;
        private UnityWebRequest campaignRequest;private bool foreground=true;private float nextCampaign;private Coroutine campaignLoop;
        private UnityWebRequest admissionRequest;private int admissionGeneration;private bool admissionBusy;
        private LobbyView lobbyView;private int requestGeneration;private bool connected,progressStale=true;private string lastSync="尚未同步";private readonly LobbyReconnect reconnect=new LobbyReconnect();
        private RectTransform content;private Font font;private Text hint;private bool busy;private UnityWebRequest active;
        private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        public static void Open(CharacterPage previous,string token,string server,string roleId,string destination,string recoveryTicket=null,string recoveryResult=null)
        {
            var go=new GameObject("Tutorial and lobby entry",typeof(RectTransform),typeof(TutorialEntryPage));go.transform.SetParent(previous.transform.parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var page=go.GetComponent<TutorialEntryPage>();page.previous=previous;page.token=token;page.server=server;page.roleId=roleId;page.destination=destination;page.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");
            previous.gameObject.SetActive(false);if(destination=="reconnect"||destination=="result"){page.destination="lobby";page.StartCoroutine(page.RestoreRoom(recoveryTicket,recoveryResult));}else page.StartCoroutine(page.Load());
        }
        private IEnumerator RestoreRoom(string ticket,string result)
        {
            yield return PrepareEntryResources();
            if(!CivilizationReset.Content.ContentRuntime.Instance.Success){ShowResourceFailure();yield break;}
            RoomPreviewPage.Open(this,token,recoveryTicket:ticket,recoveryResult:result);
        }
        private RectTransform Rect(string name,float x,float y,float w,float h,Transform parent=null)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent?parent:content,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        private Image Art(string key,float x,float y,float w,float h,bool sliced=false)
        {Sprite s;if(!sprites.TryGetValue(key,out s)){var texture=CivilizationReset.Content.ContentAssets.Load<Texture2D>(key);if(!texture)throw new InvalidOperationException("Missing entry asset: "+key);s=Sprite.Create(texture,new UnityEngine.Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,sliced?new Vector4(300,240,320,220):Vector4.zero);sprites[key]=s;}var image=Rect(key,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=s;image.raycastTarget=false;if(sliced)image.type=Image.Type.Sliced;return image;}
        private Text Label(string value,float x,float y,float w,float h,int size=30,Color? color=null)
        {var text=Rect("Label",x,y,w,h).gameObject.AddComponent<Text>();text.font=font;text.fontSize=size;text.color=color??new Color(.07f,.23f,.39f);text.text=value;text.alignment=TextAnchor.MiddleCenter;text.supportRichText=false;text.raycastTarget=false;return text;}
        private void Button(string title,float x,float y,float w,Action action,bool enabled=true)
        {var image=Art("UI04/btn_compact_normal",x,y,w,90);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.interactable=enabled&&!busy;button.onClick.AddListener(()=>action());var state=button.spriteState;state.pressedSprite=GetSprite("UI04/btn_compact_pressed");button.transition=Selectable.Transition.SpriteSwap;button.spriteState=state;Label(title,x+8,y+12,w-16,60,27,Color.white);}
        private Sprite GetSprite(string key){if(!sprites.ContainsKey(key)){var i=Art(key,-1000,-1000,1,1);i.gameObject.SetActive(false);}return sprites[key];}
        private string lobbyOutfit;
        private IEnumerator RestoreCostume(){yield return Send("/v1/profile/appearance",null,(code,body)=>{try{if(code==200){var value=JsonUtility.FromJson<CostumeEnvelope>(body).data;lobbyOutfit=value.slots.outfit;lobbyView?.SetCostume(lobbyOutfit);}}catch{}});}
        [Serializable] private sealed class CostumeEnvelope {public WardrobePanel.Appearance data;}
        private void Draw()
        {
            if(lobbyView!=null){lobbyView.Dispose();lobbyView=null;}
            if(content){content.gameObject.SetActive(false);Destroy(content.gameObject);}content=Rect("Reference canvas",0,0,1920,1080,transform);
            if(destination=="lobby"){
                if(snapshot!=null)ProfileSettingsClient.Bind(token);
                lobbyView=new LobbyView(content,font,LobbyEvent);lobbyView.ConfigureNotices(server+"/"+roleId,key=>PlayerPrefs.GetInt(key,0)==1,key=>{PlayerPrefs.SetInt(key,1);PlayerPrefs.Save();});lobbyView.Render(snapshot!=null?snapshot.role.display_name:null,snapshot!=null?snapshot.role.level:0,server,snapshot!=null?snapshot.role.appearance_id:null,snapshot!=null?snapshot.role.onboarding_completion_kind:null,snapshot==null);
                lobbyView.SetCostume(lobbyOutfit);if(snapshot!=null)StartCoroutine(RestoreCostume());lobbyView.SetMap(snapshot!=null?snapshot.development_map:null);lobbyView.SetFeatures(snapshot!=null?snapshot.features:null);lobbyView.SetDevelopment(snapshot!=null?snapshot.development_summary:null);lobbyView.SetNotifications(snapshot!=null?snapshot.development_notifications:null);if(snapshot!=null)lobbyView.SetProfileIdentity(snapshot.role.player_id);if(snapshot!=null)lobbyView.SetConnection(connected,lastSync,false);if(campaigns.Current!=null)lobbyView.SetCampaign(campaigns.Current,null,progressStale);lobbyView.SetRanking(rankings.Current,rankingState);hint=Label(Application.isEditor&&DevelopmentSession.Mode!="wechat-mini"&&snapshot!=null&&snapshot.room_preview_available?"开发匹配使用测试账本，与正式排行和世界进度隔离。":"",500,920,950,80,26,Color.white);Resize();return;
            }
            Art("UI05/bg_tutorial_museum",0,0,1920,1080);Art("UI04/panel_celestial",455,203,1010,667,true);Label("欢迎来到训练场",570,280,780,90,42);
            Label("私人训练将介绍移动、交互、身份与生存。\n可暂停、保存退出，或确认跳过后进入大厅。",565,400,790,155,30);
            if(snapshot!=null)Button("开始 / 恢复训练",710,675,500,()=>StartTraining(false),snapshot.training_available);
            hint=Label(busy?"正在连接服务器…":"",500,920,950,80,26,Color.white);
            Button("返回角色",50,35,280,Back,skipPayload==null);
            if(!busy&&snapshot==null)Button("重试连接",790,780,340,()=>StartCoroutine(Load()));
            if(!busy&&skipPayload!=null)Button("查询保存结果",790,800,340,()=>StartCoroutine(Resolve()));
            Resize();
        }
        private void Resize(){if(!content)return;var parent=(RectTransform)transform;var area=Screen.safeArea;float w=parent.rect.width,h=parent.rect.height;float scale=Mathf.Min(w*area.width/Mathf.Max(1,Screen.width)/1920f,h*area.height/Mathf.Max(1,Screen.height)/1080f);content.localScale=Vector3.one*scale;content.anchoredPosition=new Vector2(w*(area.x+area.width*.5f)/Mathf.Max(1,Screen.width)-960*scale,-h*(1-(area.y+area.height*.5f)/Mathf.Max(1,Screen.height))+540*scale);if(lobbyView!=null){float density=Application.isMobilePlatform&&Screen.dpi>0?Mathf.Clamp(Screen.dpi/160f,1,4):1;lobbyView.ApplyCompact(Mathf.Min(area.width/1920f,area.height/1080f)/density);}}
        private void BeginLogout(){
            loggingOut=true;CancelSummary();CancelAdmission();requestGeneration++;
            if(active!=null)active.Abort();if(rankingRequest!=null)rankingRequest.Abort();if(campaignRequest!=null)campaignRequest.Abort();
            StopAllCoroutines();campaignLoop=null;busy=false;rankingBusy=false;codexBusy=false;appearanceBusy=false;announcementBusy=false;notificationBusy=false;
            connected=false;reconnect.Reset();lobbyView.SetConnection(false,lastSync,false);lobbyView.LogoutState(true);
            StartCoroutine(ExitSession());
        }
        private IEnumerator ExitSession(){
            bool ok=false;yield return DevelopmentSession.Logout(token,result=>ok=result);
            if(!this||!isActiveAndEnabled)yield break;
            loggingOut=false;
            if(ok){token=null;TrainingAuthExpired();}
            else lobbyView.LogoutState(false,"退出请求失败，请检查网络后重试。尚未确认会话已注销。");
        }
        private bool loggingOut;
        private void LobbyEvent(string evt){if(loggingOut)return;if(evt=="DeletionOpen"){lobbyView?.Handle("ModalClosed");AccountDeletionPanel.Open(this,token);return;}if(evt=="WishesOpen"){lobbyView?.Handle("ModalClosed");WishPanel.Open(this,token);return;}if(evt=="SettingsOpen"){var settings=ProfileSettingsClient.Bind(token);ProfileSettingsPanel.Open(this,settings,e=>lobbyView?.Handle(e),()=>connected);return;}if(evt=="LogoutConfirmed"){BeginLogout();return;}if(evt=="CodexRefresh"){lobbyView?.Handle("ModalClosed");CodexPanel.Open(this,token);return;}if(evt=="AppearanceRefresh"||evt=="AppearanceSave"){lobbyView?.Handle("ModalClosed");WardrobePanel.Open(this,token,id=>{lobbyOutfit=id;lobbyView?.SetCostume(id);summaryExpires=0;});return;}if(evt=="AnnouncementsRefresh"||evt.StartsWith("AnnouncementsPage:")||evt.StartsWith("AnnouncementRead:")){if(!announcementBusy&&connected)StartCoroutine(LoadAnnouncements(evt));else if(!connected)lobbyView?.AnnouncementRequest(false,"当前离线，请返回大厅重新连接。");return;}if(evt=="NotificationsRefresh"||evt.StartsWith("NotificationsPage:")||evt.StartsWith("NotificationRead:")){if(!notificationBusy&&connected)StartCoroutine(LoadNotifications(evt));return;}if(evt=="RankingRequested"||evt=="RankingRetryRequested"){if(snapshot?.role!=null&&!string.IsNullOrEmpty(snapshot.role.world_id)&&snapshot.role.world_id!="development-main"){lobbyView?.Handle("ModalClosed");WeeklyRankingPanel.Open(this,token);return;}if(evt=="RankingRetryRequested"||rankingState=="failed"||Time.realtimeSinceStartup>=rankingExpires)rankingRequested=true;return;}if(evt=="CampaignRetryRequested"){nextCampaign=0;return;}if(evt=="ReconnectRequested"||evt=="LobbyRetryRequested"){if(!busy){reconnect.Reset();StartCoroutine(RefreshLobby());}return;}if(evt=="MatchCancelled"){CancelAdmission();return;}if(busy||admissionBusy)return;if(!connected&&(evt=="MatchPrepareRequested"||evt=="TrainingRequested"))return;if(evt=="MatchPrepareRequested"){StartCoroutine(CheckMatch());return;}if(evt=="TrainingRequested")StartTraining(snapshot!=null&&snapshot.role.onboarding_completion_kind!="in_progress");else if(evt=="CharactersRequested")Back();else if(evt=="LobbyRetryRequested")StartCoroutine(Load());}
        private void Update(){if(loggingOut)return;if(destination=="lobby"&&foreground&&connected&&snapshot!=null&&!busy&&!summaryBusy&&!notificationBusy&&lobbyView!=null&&!lobbyView.HasModal&&Time.realtimeSinceStartup>=summaryExpires)StartCoroutine(RefreshSummary());if(destination=="lobby"&&lobbyView==null&&content){rankingBusy=false;Draw();}if(destination=="lobby"&&foreground&&connected&&snapshot!=null&&!rankingBusy&&(rankingRequested||Time.realtimeSinceStartup>=rankingExpires))StartCoroutine(FetchRanking());if(destination=="lobby"&&reconnect.Take(Time.realtimeSinceStartup,foreground,busy))StartCoroutine(RefreshLobby());if(snapshot!=null&&Input.GetKeyDown(KeyCode.Escape)&&lobbyView!=null&&lobbyView.HasModal)lobbyView.Handle("ModalClosed");}
        private void LateUpdate(){Resize();}
        private string Payload(){return JsonUtility.ToJson(new RequestData{server_id=server,role_id=roleId});}
        private IEnumerator Send(string path,string payload,Action<long,string> done,string method=null)
        {string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}int generation=requestGeneration;using(var r=new UnityWebRequest(url,method??(payload==null?"GET":"POST"))){active=r;if(payload!=null)r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;r.redirectLimit=0;r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);if(active==r)active=null;if(generation!=requestGeneration||!isActiveAndEnabled)yield break;done(r.responseCode,r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null);}}
        private IEnumerator Load()
        {yield return PrepareEntryResources();if(!CivilizationReset.Content.ContentRuntime.Instance.Success){ShowResourceFailure();yield break;}if(destination=="lobby"){reconnect.Reset();yield return RefreshLobby();yield break;}if(busy)yield break;busy=true;snapshot=null;Draw();string error=null;yield return Send(destination=="lobby"?"/lobby/open":"/tutorial/open",Payload(),(code,body)=>{if(body!=null){try{snapshot=JsonUtility.FromJson<Snapshot>(body);if(snapshot.role==null)snapshot=null;}catch{snapshot=null;}}if(snapshot==null)error=code==401?"登录已过期，请返回角色页重新登录。":(destination=="lobby"?"大厅加载失败，请重试连接。已保存的训练结果不会重复提交。":"加载失败，请重试。");});busy=false;Draw();if(error!=null){hint.text=error;if(lobbyView!=null){hint.text="";lobbyView.Failed(error);}}else if(destination=="tutorial"||TrainingPage.HasPending(server,roleId))StartTraining(false);else if(destination=="lobby"){nextCampaign=0;if(campaignLoop==null)campaignLoop=StartCoroutine(PollCampaign());}}
        private IEnumerator PrepareEntryResources(){
            var runtime=CivilizationReset.Content.ContentRuntime.Instance;
            if(!runtime.Enabled){yield return runtime.Prepare("lobby");yield break;}
            if(content)Destroy(content.gameObject);content=Rect("Content loading",0,0,1920,1080,transform);
            var status=Label("正在准备页面资源…",360,400,1200,120);
            var prepare=runtime.Prepare("lobby");
            try{while(prepare.MoveNext()){var progress=runtime.Progress;status.text="正在准备页面资源 · "+progress.stage+"\n"+progress.received+" / "+progress.total+" 字节";yield return prepare.Current;}}
            finally{(prepare as IDisposable)?.Dispose();}
        }
        private void ShowResourceFailure(){
            if(content)Destroy(content.gameObject);content=Rect("Content retry",0,0,1920,1080,transform);
            Label(CivilizationReset.Content.ContentRuntime.Instance.Error,360,400,1200,100);
            Button("重新下载",650,550,600,()=>StartCoroutine(Load()));
        }
        private IEnumerator RefreshLobby()
        {
            if(busy||!foreground)yield break;CancelSummary();CancelAdmission();busy=true;connected=false;int generation=requestGeneration;
            if(lobbyView==null||snapshot==null)Draw();else lobbyView.SetConnection(false,lastSync,false);
            Snapshot next=null;long status=0;
            yield return Send("/v1/lobby",null,(code,body)=>{status=code;next=ParseAggregate(body,server,roleId);});
            if(generation!=requestGeneration||!isActiveAndEnabled||!foreground)yield break;
            busy=false;
            if(status==401){reconnect.Reset();TrainingAuthExpired();yield break;}
            if(next==null){
                progressStale=true;if(campaigns.Current!=null)lobbyView.CampaignFailed("核心资料待重新连接");
                reconnect.Failed(Time.realtimeSinceStartup);
                if(snapshot!=null)lobbyView.SetConnection(false,lastSync,true);else lobbyView.Failed("读取失败，可重试连接或返回角色。");
                yield break;
            }
            reconnect.Reset();snapshot=next;connected=true;summaryExpires=Time.realtimeSinceStartup+SummaryInterval(next);
            bool campaignReady=next.world_summary!=null&&next.world_summary.kind=="ready"&&next.world_summary.campaign!=null&&next.world_summary.campaign.Valid();
            if(campaignReady)campaigns.Apply(next.world_summary.campaign);progressStale=!campaignReady;
            bool rankReady=next.leaderboard_summary!=null&&next.leaderboard_summary.kind=="ready"&&rankings.Apply(next.leaderboard_summary.ranking,roleId);
            rankingState=rankReady?"ready":"failed";rankingRequested=false;rankingExpires=Time.realtimeSinceStartup+30;
            lastSync=DateTime.Now.ToString("HH:mm:ss");Draw();
            if(TrainingPage.HasPending(server,roleId)){StartTraining(false);yield break;}
            nextCampaign=Time.realtimeSinceStartup+30;if(campaignLoop==null)campaignLoop=StartCoroutine(PollCampaign());
        }
        private static float SummaryInterval(Snapshot value){
            var data=value==null?null:value.development_summary;
            if(data!=null&&data.Valid())foreach(var result in data.results)if(result.state=="pending")return 2;
            return 30;
        }
        private void CancelSummary(){if(summaryRequest!=null)summaryRequest.Abort();summaryRequest=null;summaryBusy=false;}
        private IEnumerator RefreshSummary(){
            summaryBusy=true;summaryExpires=Time.realtimeSinceStartup+30;
            int generation=requestGeneration;
            string url;if(!ServiceEndpoint.TryUrl("/v1/lobby",out url)){summaryBusy=false;yield break;}
            using(var r=UnityWebRequest.Get(url)){
                summaryRequest=r;r.timeout=8;
                yield return DevelopmentSession.Ready(token);
                if(summaryRequest!=r||generation!=requestGeneration||!foreground||!isActiveAndEnabled)yield break;
                DevelopmentSession.Authorize(r,token);
                yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);
                if(summaryRequest!=r)yield break;
                summaryRequest=null;summaryBusy=false;
                if(generation!=requestGeneration||!foreground||!isActiveAndEnabled||lobbyView==null)yield break;
                if(r.responseCode==401){TrainingAuthExpired();yield break;}
                // Never overwrite an interactive notification page or an acknowledgement.
                if(notificationBusy||lobbyView.HasModal){summaryExpires=Time.realtimeSinceStartup+2;yield break;}
                var next=ParseAggregate(r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null,server,roleId);
                snapshot.development_summary=next==null?null:next.development_summary;
                snapshot.development_notifications=next==null?null:next.development_notifications;
                lobbyView.SetDevelopment(snapshot.development_summary);
                lobbyView.SetNotifications(snapshot.development_notifications);
                summaryExpires=Time.realtimeSinceStartup+(next==null?30:SummaryInterval(next));
            }
        }
        private static Snapshot ParseAggregate(string body,string expectedServer,string expectedRole)
        {
            try{var envelope=JsonUtility.FromJson<LobbyEnvelope>(body);var next=envelope==null?null:envelope.data;
                if(next==null||next.profile==null||next.server_id!=expectedServer||next.profile.role_id!=expectedRole||(DevelopmentSession.Mode=="wechat-mini"?(next.scope!="formal"||next.profile.world_id=="development-main"||string.IsNullOrEmpty(next.profile.world_id)):(next.scope=="formal"||next.profile.world_id!="development-main"))||string.IsNullOrEmpty(next.profile.player_id)||next.profile.revision<1||next.match_access==null||next.match_access.allowed||next.matching_available||next.wallet_available&&next.scope!="formal")return null;
                next.role=next.profile;return next;
            }catch{return null;}
        }
        private LobbyRequest LobbyScope(){return new LobbyRequest{server_id=server,role_id=roleId,page_instance_id=pageId,request_id=Guid.NewGuid().ToString("N")};}
        private static LobbyReply ParseLobby(string body,LobbyRequest scope)
        {
            if(body==null)return null;
            try{var reply=JsonUtility.FromJson<LobbyReply>(body);return reply!=null&&reply.server_id==scope.server_id&&reply.role_id==scope.role_id&&reply.page_instance_id==scope.page_instance_id&&reply.request_id==scope.request_id?reply:null;}catch{return null;}
        }
        private void CancelAdmission()
        {
            admissionGeneration++;admissionBusy=false;
            if(admissionRequest!=null){admissionRequest.Abort();admissionRequest=null;}
        }
        [Serializable] private sealed class CodexEnvelope {public LobbyView.CodexCatalog data;}
        private bool codexBusy;
        private IEnumerator LoadCodex(){
            if(lobbyView==null||!foreground)yield break;codexBusy=true;int generation=requestGeneration;lobbyView.CodexRequest(true);LobbyView.CodexCatalog next=null;
            yield return Send("/v1/profile/codex",null,(c,b)=>{try{if(c==200)next=JsonUtility.FromJson<CodexEnvelope>(b).data;}catch{next=null;}});
            if(generation!=requestGeneration||!foreground)yield break;codexBusy=false;if(lobbyView==null)yield break;
            if(next==null||!next.Valid()){lobbyView.CodexRequest(false,"图鉴目录读取失败，请重试。");yield break;}lobbyView.SetCodex(next);lobbyView.CodexRequest(false);
        }
        [Serializable] private sealed class AppearanceEnvelope {public LobbyView.OwnedAppearance data;}
        private bool appearanceBusy;private LobbyView.OwnedAppearance ownedAppearance;
        private IEnumerator LoadAppearance(bool save){
            if(lobbyView==null||!foreground)yield break;appearanceBusy=true;int generation=requestGeneration;lobbyView.AppearanceRequest(true);
            string payload=null;if(save){if(ownedAppearance==null){appearanceBusy=false;lobbyView.AppearanceRequest(false,"请先刷新装扮资料。");yield break;}payload="{\"slots\":{\"head\":null,\"outfit\":\"local-initial\",\"back\":null},\"expected_revision\":"+ownedAppearance.revision+"}";}
            LobbyView.OwnedAppearance next=null;long code=0;
            yield return Send("/v1/profile/appearance",payload,(c,b)=>{code=c;try{if(c==200)next=JsonUtility.FromJson<AppearanceEnvelope>(b).data;}catch{next=null;}},save?"PUT":"GET");
            if(generation!=requestGeneration||!foreground)yield break;appearanceBusy=false;if(lobbyView==null)yield break;
            if(next==null||!next.Valid()||snapshot==null||next.role_id!=roleId||next.player_id!=snapshot.role.player_id){lobbyView.AppearanceRequest(false,code==409?"装扮版本或权益已变化，请刷新资料。":save?"保存结果未确认，请刷新资料核对。":"装扮资料读取失败，请重试。");yield break;}
            ownedAppearance=next;lobbyView.SetAppearance(next);lobbyView.AppearanceRequest(false,null,save?"当前装扮已由服务器保存。":null);
        }
        [Serializable] private sealed class AnnouncementEnvelope {public LobbyView.Announcements data;}
        private bool announcementBusy;private string announcementCursor;
        private IEnumerator LoadAnnouncements(string evt){
            if(lobbyView==null||!foreground)yield break;announcementBusy=true;int generation=requestGeneration;lobbyView.AnnouncementRequest(true);bool read=evt.StartsWith("AnnouncementRead:");
            string cursor=evt.StartsWith("AnnouncementsPage:")?evt.Substring("AnnouncementsPage:".Length):read?announcementCursor:null;
            if(read){var parts=evt.Split(':');long status=0;yield return Send("/v1/announcements/"+UnityWebRequest.EscapeURL(parts[1])+"/read","{\"version\":"+parts[2]+",\"client_build\":1}",(c,b)=>status=b==null?0:c);
                if(generation!=requestGeneration||!foreground)yield break;
                if(status!=200){announcementBusy=false;lobbyView?.AnnouncementRequest(false,status==404||status==409?"公告已更新或过期，请刷新。":"已读结果未确认，请重试。");yield break;}}
            LobbyView.Announcements data=null;long code=0;
            yield return Send("/v1/announcements?client_build=1"+(string.IsNullOrEmpty(cursor)?"":"&cursor="+UnityWebRequest.EscapeURL(cursor)),null,(c,b)=>{code=c;try{if(c==200)data=JsonUtility.FromJson<AnnouncementEnvelope>(b).data;}catch{data=null;}});
            if(generation!=requestGeneration||!foreground)yield break;announcementBusy=false;if(lobbyView==null)yield break;
            if(data==null||!data.Valid()){lobbyView.AnnouncementRequest(false,code==409?"公告列表已更新，请刷新。":"公告读取失败，请重试。");yield break;}
            announcementCursor=cursor;lobbyView.SetAnnouncements(data,!read);lobbyView.AnnouncementRequest(false);
        }
        [Serializable] private sealed class NotificationEnvelope {public LobbyView.Notifications data;}
        private bool notificationBusy;private string notificationCursor;
        private IEnumerator LoadNotifications(string evt){
            if(lobbyView==null||!foreground)yield break;notificationBusy=true;int notificationGeneration=requestGeneration;lobbyView.NotificationRequest(true);bool read=evt.StartsWith("NotificationRead:");bool reset=!read;
            string requestedCursor=evt.StartsWith("NotificationsPage:")?evt.Substring("NotificationsPage:".Length):read?notificationCursor:null;
            if(read){
                long status=0;yield return Send("/v1/notifications/"+UnityWebRequest.EscapeURL(evt.Substring("NotificationRead:".Length))+"/read","{}",(c,b)=>status=b==null?0:c);
                if(notificationGeneration!=requestGeneration||!foreground)yield break;
                if(status!=200){notificationBusy=false;lobbyView?.NotificationRequest(false,"已读结果未确认，请重试；不会重复发奖。");yield break;}
            }
            LobbyView.Notifications data=null;
            yield return Send("/v1/notifications?scope=account"+(string.IsNullOrEmpty(requestedCursor)?"":"&cursor="+UnityWebRequest.EscapeURL(requestedCursor)),null,(c,b)=>{try{data=JsonUtility.FromJson<NotificationEnvelope>(b).data;if(data!=null)data.available=true;}catch{data=null;}});
            if(notificationGeneration!=requestGeneration||!foreground)yield break;notificationBusy=false;if(lobbyView==null)yield break;
            if(data==null||!data.Valid()){lobbyView.NotificationRequest(false,"通知读取失败，请重试。");yield break;}
            notificationCursor=requestedCursor;lobbyView.SetNotifications(data,reset);lobbyView.NotificationRequest(false);
        }
        private IEnumerator CheckMatch()
        {
            if(admissionBusy||snapshot==null||lobbyView==null||!connected||!foreground)yield break;
            admissionBusy=true;yield return CivilizationReset.Content.ContentRuntime.Instance.Prepare("map:M001");admissionBusy=false;
            if(!foreground||!isActiveAndEnabled)yield break;
            if(!CivilizationReset.Content.ContentRuntime.Instance.Success){lobbyView.AdmissionFailed(CivilizationReset.Content.ContentRuntime.Instance.Error);yield break;}
            if(snapshot.development_map!=null&&!snapshot.development_map.Compatible()){lobbyView.AdmissionFailed("地图资源与服务器版本不一致，请更新客户端后重试。未创建匹配队列。");yield break;}
            if(DevelopmentSession.Mode=="wechat-mini"&&snapshot.room_preview_available){RoomPreviewPage.Open(this,token,snapshot.role.display_name,snapshot.role.appearance_id);yield break;}
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            if(snapshot!=null&&snapshot.room_preview_available){RoomPreviewPage.Open(this,token,snapshot.role==null?"":snapshot.role.display_name,snapshot.role==null?"":snapshot.role.appearance_id);yield break;}
#endif
            if(admissionBusy||snapshot==null||lobbyView==null||!connected||!foreground)yield break;
            admissionBusy=true;int generation=++admissionGeneration;int pageGeneration=requestGeneration;var scope=LobbyScope();
            string url;if(!ServiceEndpoint.TryUrl("/lobby/prepare",out url)){admissionBusy=false;lobbyView.AdmissionFailed(ServiceEndpoint.ConfigurationError);yield break;}
            using(var r=new UnityWebRequest(url,"POST")){
                admissionRequest=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(scope)));r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;
                r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);
                yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);
                if(admissionRequest==r)admissionRequest=null;
                if(generation!=admissionGeneration)yield break;
                admissionBusy=false;
                if(pageGeneration!=requestGeneration||!foreground||!isActiveAndEnabled||lobbyView==null)yield break;
                if(r.responseCode==401){TrainingAuthExpired();yield break;}
                var reply=ParseLobby(r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null,scope);
                if(r.responseCode==0){lobbyView.AdmissionFailed("连接中断或检查超时，请重试。此次检查未创建匹配队列。");yield break;}
                lobbyView.AdmissionFailed(reply!=null&&reply.kind=="blocked"&&!string.IsNullOrEmpty(reply.message)?reply.message:"准入结果无法确认，请重试检查。此次检查未创建匹配队列。");
            }
        }
        private IEnumerator PollCampaign()
        {
            while(isActiveAndEnabled&&destination=="lobby"){
                if(!foreground||!connected||snapshot==null||Time.realtimeSinceStartup<nextCampaign){yield return null;continue;}
                nextCampaign=Time.realtimeSinceStartup+30;var scope=LobbyScope();int generation=requestGeneration;
                string world=snapshot.role?.world_id;bool formal=!string.IsNullOrEmpty(world)&&world!="development-main";
                string url;if(!ServiceEndpoint.TryUrl(formal?"/v1/worlds/"+Uri.EscapeDataString(world):"/lobby/campaign",out url)){progressStale=true;if(lobbyView!=null)lobbyView.CampaignFailed(ServiceEndpoint.ConfigurationError);continue;}
                using(var r=new UnityWebRequest(url,formal?"GET":"POST")){
                    campaignRequest=r;if(!formal)r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(scope)));r.downloadHandler=new DownloadHandlerBuffer();r.timeout=6;r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);
                    yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);campaignRequest=null;
                    if(!foreground||!isActiveAndEnabled||generation!=requestGeneration)continue;
                    var reply=ParseLobby(r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null,scope);
                    if(formal){reply=null;try{var value=r.responseCode==200?JsonUtility.FromJson<WorldProgressReply>(r.downloadHandler.text)?.data?.Campaign(world):null;if(value!=null)reply=new LobbyReply{kind="ready",campaign=value};}catch{}}
                    bool ready=reply!=null&&reply.kind=="ready"&&reply.campaign!=null&&reply.campaign.Valid();
                    if(ready&&campaigns.Current!=null&&campaigns.Current.campaign_id==reply.campaign.campaign_id&&reply.campaign.revision<campaigns.Current.revision)ready=false;
                    progressStale=!ready;if(ready)campaigns.Apply(reply.campaign);
                    if(r.responseCode==401){TrainingAuthExpired();yield break;}
                    if(lobbyView!=null){if(ready)lobbyView.SetCampaign(campaigns.Current,null);else lobbyView.CampaignFailed(reply!=null&&reply.kind=="unavailable"?reply.message:"进度读取失败，点击重试。");}
                }
            }
            campaignLoop=null;
        }
        private IEnumerator FetchRanking()
        {
            // A script reload can preserve page state while dropping the plain C# view.
            // Do not start a request until that view exists again.
            if(rankingBusy||!foreground||!connected||lobbyView==null)yield break;
            if(DevelopmentSession.Mode=="wechat-mini"){rankingRequested=false;rankingExpires=Time.realtimeSinceStartup+30;yield break;}
            rankingBusy=true;rankingRequested=false;rankingExpires=Time.realtimeSinceStartup+30;rankingState="loading";lobbyView.SetRanking(null,rankingState);
            int generation=requestGeneration;var scope=LobbyScope();
            string url;if(!ServiceEndpoint.TryUrl("/lobby/ranking",out url)){rankingBusy=false;rankingState="failed";lobbyView.SetRanking(null,rankingState);yield break;}
            using(var r=new UnityWebRequest(url,"POST")){
                rankingRequest=r;r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(scope)));r.downloadHandler=new DownloadHandlerBuffer();r.timeout=6;r.SetRequestHeader("Content-Type","application/json");yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);
                yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);rankingRequest=null;rankingBusy=false;
                if(generation!=requestGeneration||!foreground||!isActiveAndEnabled||lobbyView==null){rankingRequested=true;yield break;}
                if(r.responseCode==401){TrainingAuthExpired();yield break;}
                var reply=ParseLobby(r.result==UnityWebRequest.Result.Success?r.downloadHandler.text:null,scope);
                bool valid=reply!=null&&reply.kind=="ready"&&rankings.Apply(reply.ranking,roleId);
                rankingState=valid?"ready":"failed";lobbyView.SetRanking(valid?rankings.Current:null,rankingState);
            }
        }
        private void OnApplicationPause(bool paused)
        {
            foreground=!paused;
            if(destination!="lobby"||loggingOut)return;
            if(paused){CancelSummary();codexBusy=false;appearanceBusy=false;announcementBusy=false;notificationBusy=false;CancelAdmission();rankingRequested=true;if(rankingRequest!=null)rankingRequest.Abort();progressStale=true;requestGeneration++;if(active!=null)active.Abort();if(campaignRequest!=null)campaignRequest.Abort();connected=false;busy=false;if(lobbyView!=null)lobbyView.SetConnection(false,lastSync,false);}
            else{nextCampaign=0;reconnect.Reset();StartCoroutine(RefreshLobby());}
        }
        private IEnumerator Skip()
        {if(busy||snapshot==null||!snapshot.can_skip||skipPayload!=null)yield break;skipId=Guid.NewGuid().ToString("N");skipPayload=JsonUtility.ToJson(new RequestData{server_id=server,role_id=roleId,mutation_id=skipId,expected_revision=snapshot.progress_revision});yield return Submit();}
        private IEnumerator Submit()
        {busy=true;Draw();long response=0;yield return Send("/tutorial/skip",skipPayload,(code,body)=>response=body!=null?code:code==200?0:code);busy=false;if(response==200){skipPayload=null;destination="lobby";snapshot=null;yield return Load();}else if(response==409){skipPayload=null;snapshot=null;yield return Load();hint.text="进度已变化，已重新读取，请再次确认。";}else{Draw();hint.text=response==401?"登录已过期，保存结果未确认。":"保存结果待确认，请查询原操作；不要重复创建角色。";}}
        private IEnumerator Resolve()
        {if(busy||skipPayload==null)yield break;busy=true;Draw();string kind=null;yield return Send("/tutorial/status",JsonUtility.ToJson(new RequestData{server_id=server,role_id=roleId,mutation_id=skipId}),(code,body)=>{if(body!=null)kind=JsonUtility.FromJson<Status>(body).kind;});busy=false;if(kind=="committed"){skipPayload=null;destination="lobby";snapshot=null;yield return Load();}else if(kind=="not_received")yield return Submit();else{Draw();hint.text="尚未确认，请恢复网络后继续查询。";}}
        private void Back(){if(busy||skipPayload!=null)return;previous.gameObject.SetActive(true);previous.RefreshAfterEntry();gameObject.SetActive(false);Destroy(gameObject);}
        private bool trainingReturnConsumed;
        public string MatchRecoveryScope {get{string endpoint;return !string.IsNullOrEmpty(server)&&!string.IsNullOrEmpty(roleId)&&ServiceEndpoint.TryUrl("/v1/match/current",out endpoint)?endpoint+"|"+server+"|"+roleId:null;}}
        public void BeginChildFlow(){trainingReturnConsumed=false;}
        private void StartTraining(bool replay){if(!busy&&!admissionBusy&&snapshot!=null){BeginChildFlow();TrainingPage.Open(this,token,server,roleId,snapshot.role.appearance_id,replay,snapshot.can_skip);}}
        public void TrainingReturn(bool lobby){if(trainingReturnConsumed)return;trainingReturnConsumed=true;gameObject.SetActive(true);busy=false;if(lobby){connected=false;lobbyView?.SetConnection(false,lastSync,false);RoomPreviewPage.ClearRecoveryHint(MatchRecoveryScope);destination="lobby";snapshot=null;StartCoroutine(Load());}else Back();}
        public void TrainingAuthExpired(){previous.gameObject.SetActive(true);previous.GetComponent<BootPage>().ShowLogin();Destroy(gameObject);}
        private void OnDisable(){CancelSummary();codexBusy=false;appearanceBusy=false;announcementBusy=false;notificationBusy=false;CancelAdmission();requestGeneration++;if(rankingRequest!=null)rankingRequest.Abort();rankingBusy=false;rankingRequested=true;if(active!=null)active.Abort();if(campaignRequest!=null)campaignRequest.Abort();StopAllCoroutines();campaignLoop=null;busy=false;}
        private void OnDestroy(){if(lobbyView!=null)lobbyView.Dispose();foreach(var s in sprites.Values)if(s)Destroy(s);}
    }
}
