using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    // Metadata describes artwork. All personal values are supplied by the existing lobby adapter.
    public sealed partial class LobbyView : IDisposable
    {
        [Serializable] public sealed class DevelopmentMap {
            public string scope,map_id,map_version;public int width,height,columns,rows,room_count,link_count;public bool room_preview_available;
            public bool Valid(){return (scope=="development"||scope=="formal")&&!string.IsNullOrEmpty(map_id)&&!string.IsNullOrEmpty(map_version)&&width>0&&height>0&&width<=1000000&&height<=1000000&&columns>0&&columns<=100&&rows>0&&rows<=100&&room_count==columns*rows&&link_count>=0&&link_count<=10000;}
            public bool Compatible(){if(!Valid())return false;try{var source=CivilizationReset.Content.ContentAssets.Load<TextAsset>("RoomMap");var local=source?JsonUtility.FromJson<RoomMapView.Data>(source.text):null;return local!=null&&local.map_id==map_id&&local.map_version==map_version&&local.width==width&&local.height==height&&local.rooms!=null&&local.rooms.Length==room_count&&local.links!=null&&local.links.Length==link_count;}catch{return false;}}
        }
        private DevelopmentMap developmentMap;
        public void SetMap(DevelopmentMap value){
            developmentMap=value;
            SetLabel("MapTitle",value!=null&&value.Valid()?(value.scope=="formal"?"地图 · ":"开发地图 · ")+value.map_id:"逆转生存");
            SetLabel("MapZone",MapStatus());if(modalState=="map_details")ShowMap();
        }
        private string MapStatus(){return developmentMap==null||!developmentMap.Valid()?"地图资料暂不可用":!Application.isPlaying?"编辑器预览 · 运行时检查地图资源":!CivilizationReset.Content.ContentRuntime.Instance.GroupLoaded("map:M001")?"匹配前按需准备地图":!developmentMap.Compatible()?"地图资源版本不一致":developmentMap.room_preview_available?(developmentMap.scope=="formal"?"匹配前由服务器检查准入":"开发联调可用 · 正式准入未开放"):"房间服务暂不可用";}
        private void ShowMap(){
            var value=developmentMap;bool valid=value!=null&&value.Valid();
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",valid?(value.scope=="formal"?"地图 · ":"开发地图 · ")+value.map_id:"地图详情"},{"ModalBody1",valid?(value.width/1000f)+" × "+(value.height/1000f)+" 格 · "+value.room_count+" 房间 · "+value.link_count+" 通道":"尚未取得地图资料，请刷新大厅。"},{"ModalBody2",valid?MapStatus()+"\n版本："+value.map_version:"读取失败不表示地图已解锁。"},{"ModalPrimaryLabel","刷新大厅"}});modalState="map_details";
            var body=modal.transform.Find("ModalBody2").GetComponent<Text>();body.text=valid?MapStatus()+"\n版本："+value.map_version:"读取失败不表示地图已解锁。";
            var b=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>{CloseModal();dispatch("LobbyRetryRequested");});
        }
        [Serializable] public sealed class AppearanceSlots {public string head,outfit,back;}
        [Serializable] public sealed class OwnedAppearance {
            public string scope,role_id,player_id,base_avatar_id;public int revision;public AppearanceSlots slots;public string[] entitlements;
            public bool Valid(){return scope=="development"&&!string.IsNullOrEmpty(role_id)&&!string.IsNullOrEmpty(player_id)&&(base_avatar_id=="appearance_male_01"||base_avatar_id=="appearance_female_01")&&revision>0&&slots!=null&&string.IsNullOrEmpty(slots.head)&&string.IsNullOrEmpty(slots.back)&&slots.outfit=="local-initial"&&entitlements!=null&&entitlements.Length==1&&entitlements[0]=="local-initial";}
        }
        private OwnedAppearance ownedAppearance;private bool appearanceBusy;private string appearanceError,appearanceNotice;
        public void SetAppearance(OwnedAppearance value){ownedAppearance=value!=null&&value.Valid()?value:null;appearanceError=null;if(modalState=="owned_appearance"||modalState=="owned_inventory")ShowAppearance(modalState=="owned_inventory");}
        public void AppearanceRequest(bool busy,string error=null,string notice=null){appearanceBusy=busy;appearanceError=error;appearanceNotice=notice;if(modalState=="owned_appearance"||modalState=="owned_inventory")ShowAppearance(modalState=="owned_inventory");}
        private void ShowAppearance(bool inventory){
            string detail=ownedAppearance==null?"请读取服务器装扮资料。":inventory?"已拥有 1 项外观；此处不包含对局临时物品。":"头部：未装备 · 服装：初始旅装 · 背部：未装备\n其他服装及动作预览资源待接入。";
            if(appearanceNotice!=null)detail=appearanceNotice;if(appearanceError!=null)detail=appearanceError;if(appearanceBusy)detail="正在读取或保存装扮…";
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",inventory?"背包 · 外观权益":"角色装扮"},{"ModalBody1",ownedAppearance==null?"装扮资料暂不可用":"初始旅装 · 已拥有 · "+(ownedAppearance.base_avatar_id=="appearance_male_01"?"男角色":"女角色")},{"ModalBody2",detail},{"ModalPrimaryLabel",appearanceError!=null||ownedAppearance==null||inventory?"刷新资料":"保存当前装扮"}});modalState=inventory?"owned_inventory":"owned_appearance";
            modal.transform.Find("ModalBody2").GetComponent<Text>().text=detail;
            var button=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();button.onClick.RemoveAllListeners();button.interactable=!appearanceBusy;button.onClick.AddListener(()=>dispatch(appearanceError!=null||ownedAppearance==null||inventory?"AppearanceRefresh":"AppearanceSave"));
            if(ownedAppearance!=null)MediaButton("appearance","local-initial","预览已拥有外观",820);
        }
        [Serializable] public sealed class CodexEntry {public string entry_id,title,category,era_id;public bool unlocked,story_available;}
        [Serializable] public sealed class CodexCatalog {
            public string scope,catalog_version,next_cursor;public CodexEntry[] items;
            public bool Valid(){if(scope!="development"||string.IsNullOrEmpty(catalog_version)||items==null||items.Length>100)return false;var ids=new HashSet<string>();foreach(var e in items)if(e==null||string.IsNullOrEmpty(e.entry_id)||!ids.Add(e.entry_id)||string.IsNullOrEmpty(e.title)||e.title.Length>80||string.IsNullOrEmpty(e.era_id)||(e.category!="MYTH"&&e.category!="RELIC"&&e.category!="LITERATURE"&&e.category!="ORIGINAL"))return false;return true;}
        }
        private CodexCatalog codexCatalog;private int catalogIndex;private bool codexBusy;private string codexError;
        public void SetCodex(CodexCatalog value){codexCatalog=value!=null&&value.Valid()?value:null;catalogIndex=0;codexError=null;if(modalState=="codex_catalog")ShowCodex();}
        public void CodexRequest(bool busy,string error=null){codexBusy=busy;codexError=error;if(modalState=="codex_catalog")ShowCodex();}
        private void ShowCodex(){
            int count=codexCatalog==null?0:codexCatalog.items.Length;if(count>0)catalogIndex%=count;var e=count>0?codexCatalog.items[catalogIndex]:null;
            string category=e==null?"":e.category=="MYTH"?"神话叙事":e.category=="RELIC"?"可考文物资料":e.category=="LITERATURE"?"文学与后世文化意象":"游戏原创内容";
            string detail=e==null?"请读取服务器图鉴目录。":category+" · "+e.era_id+" · "+(e.unlocked?"开发已解锁":"开发未解锁")+"\n故事卡、视频及审核来源尚未发布。";
            if(codexError!=null)detail=codexError;if(codexBusy)detail="正在读取图鉴…";
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle","图鉴目录"+(e==null?"":" · "+(catalogIndex+1)+" / "+count)},{"ModalBody1",e==null?codexCatalog==null?"图鉴资料暂不可用":"暂无该类条目":e.entry_id+" · "+e.title},{"ModalBody2",detail},{"ModalPrimaryLabel",codexError!=null||e==null?"刷新目录":count>1?"下一条":"返回大厅"}});modalState="codex_catalog";
            modal.transform.Find("ModalBody2").GetComponent<Text>().text=detail;var button=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();button.onClick.RemoveAllListeners();button.interactable=!codexBusy;
            button.onClick.AddListener(()=>{if(codexError!=null||e==null)dispatch("CodexRefresh");else if(count>1){catalogIndex++;ShowCodex();}else CloseModal();});
            if(e!=null&&e.unlocked){MediaButton("codex",e.entry_id,"查看图鉴资源",660);if(e.story_available)MediaButton("video",e.entry_id,"播放故事视频",980);}
        }
        private void MediaButton(string kind,string key,string label,float x){
            if(!Application.isPlaying||CivilizationReset.Content.ContentRuntime.Instance.FindBinding(kind,key)==null)return;
            var r=RectNode("Media "+kind,modal.transform,new float[]{x,535,280,55});var image=r.gameObject.AddComponent<Image>();image.sprite=Art("btn_secondary_normal");r.gameObject.AddComponent<Button>().onClick.AddListener(()=>CivilizationReset.Content.ContentMediaView.Open(kind,key));
            var t=new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();t.transform.SetParent(r,false);t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;t.font=font;t.fontSize=22;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(.07f,.23f,.39f);t.text=label;t.raycastTarget=false;
        }
        [Serializable] public sealed class Feature {public string module,reason;public bool enabled;}
        [Serializable] public sealed class DevelopmentResult {public string match_id,state,outcome,collection_coin_delta;public int score;}
        [Serializable] public sealed class DevelopmentSummary {
            public bool available;public string scope,balance;public string[] codex_ids;public DevelopmentResult[] results;
            public bool Valid(){
                if(!available||(scope!="development"&&scope!="formal")||!Amount(balance)||codex_ids==null||results==null||results.Length>20)return false;
                foreach(var id in codex_ids)if(string.IsNullOrEmpty(id)||id.Length>80)return false;
                foreach(var r in results)if(r==null||string.IsNullOrEmpty(r.match_id)||(r.state!="pending"&&r.state!="committed")||(r.outcome!="victory"&&r.outcome!="survived_unqualified"&&r.outcome!="eliminated"&&r.outcome!="aborted")||r.score<0||r.score>100||!Amount(r.collection_coin_delta)||(r.state=="pending"&&r.collection_coin_delta!="0"))return false;
                return true;
            }
            private static bool Amount(string value){if(string.IsNullOrEmpty(value)||value.Length>40||(value.Length>1&&value[0]=='0'))return false;foreach(char c in value)if(c<'0'||c>'9')return false;return true;}
        }
        [Serializable] public sealed class Announcement {public string announcement_id,title,body,starts_at,ends_at;public int priority,min_client_build,version;public bool read;}
        [Serializable] public sealed class Announcements {
            public bool configured;public Announcement[] items;public string next_cursor;public int unread_count;
            public bool Valid(){if(items==null||items.Length>20||unread_count<0)return false;foreach(var a in items)if(a==null||string.IsNullOrEmpty(a.announcement_id)||a.announcement_id.Length>64||string.IsNullOrEmpty(a.title)||a.title.Length>80||string.IsNullOrEmpty(a.body)||a.body.Length>8000||a.version<1)return false;return true;}
        }
        private Announcements announcements;private int announcementIndex,announcementPage;private bool announcementBusy;private string announcementError;
        public void SetAnnouncements(Announcements data,bool reset=true){announcements=data!=null&&data.Valid()?data:null;if(reset){announcementIndex=0;announcementPage=0;}announcementError=null;if(modalState=="announcements")ShowAnnouncements();}
        public void AnnouncementRequest(bool busy,string error=null){announcementBusy=busy;announcementError=error;if(modalState=="announcements")ShowAnnouncements();}
        private static string[] AnnouncementPages(string value){
            var lines=new List<string>();var line="";int length=0;var elements=System.Globalization.StringInfo.GetTextElementEnumerator(value.Replace("\r","").Replace("\t"," "));
            while(elements.MoveNext()){string c=(string)elements.Current;if(c=="\n"){lines.Add(line);line="";length=0;continue;}if(length==28){lines.Add(line);line="";length=0;}line+=c;length++;}lines.Add(line);
            var pages=new List<string>();for(int i=0;i<lines.Count;i+=3)pages.Add(string.Join("\n",lines.GetRange(i,Math.Min(3,lines.Count-i))));return pages.ToArray();
        }
        private void ShowAnnouncements(){
            var items=announcements==null?null:announcements.items;int count=items==null?0:items.Length;if(count>0)announcementIndex=Math.Min(announcementIndex,count-1);
            var a=count>0?items[announcementIndex]:null;string title="公告",body=announcements==null?"公告暂不可用。":announcements.configured?"暂无有效公告。":"尚未发布公告。",detail="公告不会阻挡进入游戏。",label="刷新";
            var bodyPages=a==null?new string[0]:AnnouncementPages(a.body);int pages=bodyPages.Length;announcementPage=Math.Max(0,Math.Min(announcementPage,Math.Max(0,pages-1)));
            if(a!=null){title="公告 "+(announcementIndex+1)+" / "+count+" · "+(a.read?"已读":"未读");body=a.title;detail=bodyPages[announcementPage];label=announcementPage+1<pages?"下一页":!a.read?"标为已读":announcementIndex+1<count?"下一条":!string.IsNullOrEmpty(announcements.next_cursor)?"更多公告":"返回大厅";}
            if(announcementError!=null){detail=announcementError;label="重试";}
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",title},{"ModalBody1",body},{"ModalBody2",announcementBusy?"正在读取公告…":detail},{"ModalPrimaryLabel",label}});modalState="announcements";
            foreach(string name in new[]{"ModalBody1","ModalBody2"}){var t=modal.transform.Find(name).GetComponent<Text>();t.text=name=="ModalBody1"?body:announcementBusy?"正在读取公告…":detail;t.supportRichText=false;t.fontSize=25;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;var r=t.rectTransform;r.sizeDelta=new Vector2(800,100);r.anchoredPosition=new Vector2(560,name=="ModalBody1"?-480:-580);t.alignment=TextAnchor.UpperCenter;}
            var primary=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();primary.onClick.RemoveAllListeners();primary.interactable=!announcementBusy;
            primary.onClick.AddListener(()=>{if(announcementError!=null||a==null)dispatch("AnnouncementsRefresh");else if(announcementPage+1<pages){announcementPage++;ShowAnnouncements();}else if(!a.read)dispatch("AnnouncementRead:"+a.announcement_id+":"+a.version);else if(announcementIndex+1<count){announcementIndex++;announcementPage=0;ShowAnnouncements();}else if(!string.IsNullOrEmpty(announcements.next_cursor))dispatch("AnnouncementsPage:"+announcements.next_cursor);else CloseModal();});
        }
        private void ShowMessageMenu(){
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle","公告与通知"},{"ModalBody1","查看公告，或查看已保存的结算通知。"},{"ModalBody2","公告和通知不会重复发放奖励。"},{"ModalPrimaryLabel","查看公告"},{"ModalSecondaryLabel","结算通知"}});
            var buttons=modal.GetComponentsInChildren<Button>();foreach(var button in buttons){if(button.name=="ModalPrimary touch"){button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>Handle("AnnouncementsRequested"));}else if(button.name=="ModalSecondary touch"){button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>Handle("NotificationsRequested"));}}
            var r=RectNode("MessageClose touch",modal.transform,new float[]{1040,610,360,60});var image=r.gameObject.AddComponent<Image>();image.sprite=Art("btn_secondary_normal");var close=r.gameObject.AddComponent<Button>();close.onClick.AddListener(()=>Handle("ModalClosed"));
            var text=RectNode("MessageCloseLabel",modal.transform,new float[]{1040,610,360,60}).gameObject.AddComponent<Text>();text.font=font;text.fontSize=25;text.color=new Color(.07f,.23f,.39f);text.alignment=TextAnchor.MiddleCenter;text.text="返回大厅";text.raycastTarget=false;
            var wr=RectNode("WishOpen touch",modal.transform,new float[]{480,610,360,60});var wi=wr.gameObject.AddComponent<Image>();wi.sprite=Art("btn_secondary_normal");var wc=wr.gameObject.AddComponent<Button>();wc.onClick.AddListener(()=>dispatch("WishesOpen"));
            var wt=RectNode("WishOpenLabel",modal.transform,new float[]{480,610,360,60}).gameObject.AddComponent<Text>();wt.font=font;wt.fontSize=25;wt.color=new Color(.07f,.23f,.39f);wt.alignment=TextAnchor.MiddleCenter;wt.text="提交愿望";wt.raycastTarget=false;
        }
        private DevelopmentSummary development;private int resultIndex,codexIndex;
        [Serializable] public sealed class Notification {public string notification_id,type,match_id,collection_coin_delta,title,body;public int score;public bool read;}
        [Serializable] public sealed class Notifications {
            public bool available;public string scope,next_cursor;public Notification[] items;public int unread_count;
            public bool Valid(){
                long cursor;if(!available||(scope!="development"&&scope!="account")||items==null||items.Length>20||unread_count<0||(!string.IsNullOrEmpty(next_cursor)&&(!long.TryParse(next_cursor,out cursor)||cursor<=0)))return false;
                foreach(var n in items){if(scope=="account"){Guid key;if(n==null||!Guid.TryParse(n.notification_id,out key)||string.IsNullOrEmpty(n.title)||string.IsNullOrEmpty(n.body)||n.body.Length>8000||(n.type!="result_committed"&&n.type!="world_opened"&&n.type!="wish_adopted"&&n.type!="feedback_resolved"))return false;continue;}Guid id;long amount;if(n==null||!Guid.TryParse(n.notification_id,out id)||n.match_id!=n.notification_id||n.type!="development.result_committed"||n.score<0||n.score>100||!long.TryParse(n.collection_coin_delta,out amount)||amount<0)return false;}return true;
            }
        }
        private Notifications notifications;private int notificationIndex,notificationPage;private bool notificationBusy;private string notificationError;
        public void SetNotifications(Notifications value,bool reset=true){notifications=value!=null&&value.Valid()?value:null;if(reset){notificationIndex=0;notificationPage=0;}notificationError=null;if(modalState=="development_notifications")ShowNotifications();}
        public void NotificationRequest(bool busy,string error=null){notificationBusy=busy;notificationError=error;if(modalState=="development_notifications")ShowNotifications();}
        private void ShowNotifications(){
            var items=notifications==null?null:notifications.items;int count=items==null?0:items.Length;if(count>0)notificationIndex=Math.Min(notificationIndex,count-1);
            var item=count>0?items[notificationIndex]:null;string label="刷新",body="通知暂不可用。",detail="这里展示开发结算通知，公告请从公告入口查看。";
            if(notifications!=null){body=item==null?"暂无结算通知。":(item.read?"已读":"未读")+" · 奖励已入账 · 测试币 +"+item.collection_coin_delta;detail=item==null?detail:"本局 "+item.score+"分；点击已读不会再次发奖。";label=item==null?"刷新":!item.read?"标为已读":notificationIndex+1<count?"下一条":!string.IsNullOrEmpty(notifications.next_cursor)?"更早通知":"返回大厅";}
            if(notifications?.scope=="account"){body=item==null?"暂无通知。":(item.read?"已读 · ":"未读 · ")+item.title;detail=item==null?"奖励、展区开放、愿望及反馈处理结果将在此显示。":item.body;}
            if(notificationError!=null){detail=notificationError;label="重试";}
            var storyText=new System.Globalization.StringInfo(detail);int textPages=Math.Max(1,(storyText.LengthInTextElements+119)/120);notificationPage=Math.Min(notificationPage,textPages-1);if(textPages>1){detail=storyText.SubstringByTextElements(notificationPage*120,Math.Min(120,storyText.LengthInTextElements-notificationPage*120))+"（"+(notificationPage+1)+"/"+textPages+"）";if(notificationPage+1<textPages)label="下一页";}
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",(notifications?.scope=="account"?"通知":"测试通知")+(notifications==null?"":" · 未读 "+notifications.unread_count)},{"ModalBody1",body},{"ModalBody2",notificationBusy?"正在查询服务器…":detail},{"ModalPrimaryLabel",label}});modalState="development_notifications";foreach(var plain in modal.GetComponentsInChildren<Text>())plain.supportRichText=false;
            var b=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();b.onClick.RemoveAllListeners();b.interactable=!notificationBusy;
            b.onClick.AddListener(()=>{if(notificationError!=null||notifications==null||item==null)dispatch("NotificationsRefresh");else if(notificationPage+1<textPages){notificationPage++;ShowNotifications();}else if(!item.read)dispatch("NotificationRead:"+item.notification_id);else if(notificationIndex+1<count){notificationIndex++;notificationPage=0;ShowNotifications();}else if(!string.IsNullOrEmpty(notifications.next_cursor))dispatch("NotificationsPage:"+notifications.next_cursor);else CloseModal();});
        }
        private string walletServer;
        public void SetDevelopment(DevelopmentSummary value){
            development=value!=null&&value.Valid()?value:null;
            SetLabel("ServerName",(walletServer??"")+(DevelopmentSession.Mode=="wechat-mini"?" · 收藏币 ":" · 测试币 ")+(development==null?"—":development.balance));
        }
        private void ShowDevelopment(bool codex){
            string title=codex?"测试图鉴":"测试结算",body="资料暂不可用，请重新连接大厅。",detail="开发记录不计入正式排行与世界进度。";
            if(development?.scope=="formal"){title=codex?"图鉴":"对局结算";detail="结果由服务器保存。";}
            int count=development==null?0:codex?development.codex_ids.Length:development.results.Length;
            if(development!=null){
                if(count==0)body=codex?"尚未解锁图鉴。":"暂无已保存的对局结果。";
                else if(codex){codexIndex%=count;title+=" "+(codexIndex+1)+" / "+count;body="已解锁："+development.codex_ids[codexIndex];detail="解锁记录已保存；故事正文与正式展示资源待接入。";}
                else {resultIndex%=count;var r=development.results[resultIndex];title+=" "+(resultIndex+1)+" / "+count;body=(r.state=="pending"?"结算待确认":"结算已保存")+" · "+(r.outcome=="victory"?"胜利":r.outcome=="eliminated"?"已淘汰":r.outcome=="aborted"?"对局作废":"存活但目标未完成")+" · "+r.score+"分";detail=r.state=="pending"?"奖励尚未确认，返回大厅刷新后再查看。":(development.scope=="formal"?"本局收藏币 +":"本局测试币 +")+r.collection_coin_delta+"；余额 "+development.balance;}
            }
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",title},{"ModalBody1",body},{"ModalBody2",detail},{"ModalPrimaryLabel",count>1?"下一条":"返回大厅"}});
            var button=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>{if(count>1){if(codex)codexIndex++;else resultIndex++;ShowDevelopment(codex);}else CloseModal();});
        }
        private readonly Dictionary<string,Feature> features=new Dictionary<string,Feature>();
        public void SetFeatures(Feature[] values)
        {
            features.Clear();if(values==null)return;
            foreach(var value in values)if(value!=null&&!string.IsNullOrEmpty(value.module)&&!features.ContainsKey(value.module))features[value.module]=value;
        }
        private string ModuleReason(string evt)
        {
            string module=evt=="OutfitRequested"?"character_outfit":evt=="InventoryRequested"?"inventory":evt=="CodexRequested"||evt=="MapInfoRequested"?"civilization_codex":evt=="NoticeRequested"?"notice":evt=="SettingsRequested"?"settings":null;
            Feature feature;
            if(module==null||!features.TryGetValue(module,out feature))return "尚未取得该功能的开放状态，请刷新大厅后重试。";
            if(feature.enabled)return "当前客户端尚未接入此功能页面。";
            return string.IsNullOrEmpty(feature.reason)?"服务器暂未开放此功能。":feature.reason;
        }
        [Serializable] public sealed class Node {public string id,type,asset,text,@event,svg,color;public float[] rect,hit;public float size,baseline,anchorX;public bool center;}
        [Serializable] public sealed class State {public string name;public Node[] nodes;}
        [Serializable] private sealed class Catalog {public State[] states;}
        private readonly Catalog catalog;private readonly Font font,boldFont;private readonly Transform parent;private readonly Action<string> dispatch;
        private readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        private readonly Dictionary<string,Text> labels=new Dictionary<string,Text>();private Image progress;private LobbyCampaign campaign;private string campaignError="正在读取全服进度…",modalState;private bool checking;
        private LobbyRanking ranking;private string rankingState="loading";
        private bool online=true,campaignStale;private string roleScope;private Func<string,bool> noticeRead;private Action<string> noticeRemember;
        private GameObject modal;private string appearance,completion,fullRoleName;private bool ready;
        public LobbyView(Transform parent,Font font,Action<string> dispatch){this.parent=parent;this.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseRegular");boldFont=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/LobbyChineseBold");if(!this.font||!boldFont)throw new InvalidOperationException("Missing UI bold font");this.dispatch=dispatch;catalog=JsonUtility.FromJson<Catalog>(CivilizationReset.Content.ContentAssets.Load<TextAsset>("UI06/states").text);}
        private Sprite Art(string name){Sprite result;if(sprites.TryGetValue(name,out result))return result;var t=CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI06/"+name);if(!t)throw new InvalidOperationException("Missing lobby asset: "+name);result=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,name=="panel_celestial"?new Vector4(300,240,320,220):Vector4.zero);sprites[name]=result;return result;}
        private static RectTransform RectNode(string name,Transform parent,float[] rect){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(rect[0],-rect[1]);r.sizeDelta=new Vector2(rect[2],rect[3]);return r;}
        public void Render(string roleName,int level,string server,string appearance,string completion,bool loading)
        {
            accountServer=server;fullRoleName=roleName;this.appearance=appearance;this.completion=completion;ready=!loading;
            walletServer=server;
            var copy=new Dictionary<string,string>{{"RoleName",roleName??""},{"RoleLevel",level>0?"Lv. "+level:""},{"ServerName",(server??"")+(DevelopmentSession.Mode=="wechat-mini"?" · 收藏币 —":" · 测试币 —")},
                {"NextZone","全服进度暂不可用"},{"GlobalPercentage","—"},{"GlobalContributionCount","尚未接入进度服务"},
                {"MyRank","正在加载排行…"},{"MyScore",""},{"WinCondition","存活  +  已提交目标"},{"MapTitle","逆转生存"},{"MapZone","副本准入尚未开放"},
                {"MatchStartLabel",loading?"加载中…":"开始匹配"},{"RandomRuleCaption","私人训练不计排行与全服进度"}};
            for(int i=0;i<3;i++){copy["RankNumber"+i]="";copy["RankName"+i]="";copy["RankScore"+i]="";}
            Draw(parent,loading?"loading":appearance=="appearance_male_01"?"ready_male":"ready",false,copy);
        }
        private void AddAccountButton(){
            var r=RectNode("AccountSettings touch",modal.transform,new float[]{1040,564,320,60});var image=r.gameObject.AddComponent<Image>();image.sprite=Art("btn_secondary_normal");r.gameObject.AddComponent<Button>().onClick.AddListener(()=>Handle("AccountSettingsRequested"));
            var label=RectNode("AccountSettingsLabel",modal.transform,new float[]{1040,564,320,60}).gameObject.AddComponent<Text>();label.font=font;label.fontSize=25;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.07f,.23f,.39f);label.text="账号与退出";label.raycastTarget=false;
        }
        private void ShowAccount(bool confirm,string error=null){
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",confirm?"确认退出登录？":"账号信息"},{"ModalBody1",confirm?"退出当前登录会话，保留角色和已保存进度。":"UID："+(playerId??"暂不可用")},{"ModalBody2",error??(confirm?"再次进入时需要重新登录。":"当前服务器："+(accountServer??"暂不可用"))},{"ModalPrimaryLabel",confirm?"确认退出":"退出登录"},{"ModalSecondaryLabel",confirm?"取消":"返回大厅"}});
            if(!confirm){var dr=RectNode("Deletion touch",modal.transform,new float[]{750,620,420,52});dr.gameObject.AddComponent<Image>().sprite=Art("btn_secondary_normal");dr.gameObject.AddComponent<Button>().onClick.AddListener(()=>dispatch("DeletionOpen"));var dt=RectNode("Deletion label",modal.transform,new float[]{750,620,420,52}).gameObject.AddComponent<Text>();dt.font=font;dt.fontSize=22;dt.color=new Color(.07f,.23f,.39f);dt.alignment=TextAnchor.MiddleCenter;dt.text="账号删除申请与查询";dt.raycastTarget=false;}
            modalState="account_logout";var b=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>{if(logoutBusy)return;if(confirm)dispatch("LogoutConfirmed");else ShowAccount(true);});
        }
        public void LogoutState(bool pending,string error=null){
            logoutBusy=false;ShowAccount(true,error);logoutBusy=pending;
            if(pending){modal.transform.Find("ModalBody2").GetComponent<Text>().text="正在退出登录…";foreach(var button in modal.GetComponentsInChildren<Button>())button.interactable=false;}
        }
        private string playerId,accountServer;private bool logoutBusy;
        public void SetProfileIdentity(string uid){playerId=uid;}
        private Image costumePortrait;private RawImage costumeOverlay;private string costumeId;
        private static RawImage FittedPortrait(Image portrait,string id,bool male){
            var art=new CosmeticArt();var uv=art.FrameUV(male,0);
            var r=new GameObject("Saved outfit",typeof(RectTransform),typeof(RawImage)).GetComponent<RectTransform>();r.SetParent(portrait.transform,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var raw=r.GetComponent<RawImage>();raw.raycastTarget=false;raw.texture=art.FittedTexture(id,male);raw.uvRect=uv;
            var fit=r.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=uv.width*raw.texture.width/(uv.height*raw.texture.height);
            portrait.color=new Color(1,1,1,0);return raw;
        }
        public void SetCostume(string id){
            costumeId=id;if(labels.ContainsKey("OutfitLabel"))labels["OutfitLabel"].text=id=="star-atlas"?"星图旅装":id=="bronze-watch"?"青铜守望":id=="frost-rover"?"霜蓝巡游":"初始旅装";
            if(!costumePortrait)return;if(costumeOverlay)UnityEngine.Object.Destroy(costumeOverlay.gameObject);costumePortrait.color=Color.white;
            if(CosmeticArt.Known(id))costumeOverlay=FittedPortrait(costumePortrait,id,appearance=="appearance_male_01");
        }        private void Draw(Transform root,string state,bool overlay,Dictionary<string,string> copy)
        {
            foreach(var s in catalog.states){if(s.name!=state)continue;bool inModal=false;
                foreach(var n in s.nodes){if(n.id=="ModalScrim")inModal=true;if(overlay&&!inModal)continue;

                    var r=RectNode(n.id,root,n.rect);
                    if(n.type=="text"){
                        var text=r.gameObject.AddComponent<LobbyBaselineText>();text.font=n.svg.Contains("700")?boldFont:font;text.fontSize=Mathf.RoundToInt(n.size);text.fontStyle=FontStyle.Normal;text.supportRichText=false;text.raycastTarget=false;
                        string replacement;text.text=copy!=null&&copy.TryGetValue(n.id,out replacement)?replacement:n.text;
                        Color color;ColorUtility.TryParseHtmlString(n.color=="white"?"#FFFFFF":n.color,out color);text.color=color;
                        text.alignment=n.center?TextAnchor.UpperCenter:TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
                        float width=n.rect[2];if(n.center)width=Mathf.Max(width,900);
                        r.anchoredPosition=new Vector2(n.center?n.anchorX-width/2:n.anchorX,-n.baseline);r.sizeDelta=new Vector2(width,Mathf.Max(100,n.rect[3]));
                        text.contentWidth=n.id=="RoleName"?155:n.id=="ServerName"?285:n.id.StartsWith("RankName")?175:n.id.StartsWith("RankScore")||n.id=="MyScore"?100:n.id=="MyRank"?230:n.id=="NextZone"?330:n.id=="GlobalContributionCount"?210:n.id.StartsWith("EraTitle")?565:n.id.StartsWith("ModalBody")?800:0;
                        text.SetContent(text.text);
                        if(!overlay)labels[n.id]=text;
                        if(n.svg.Contains("stroke=")){var outline=r.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(36,69,102,255);outline.effectDistance=new Vector2(1.5f,-1.5f);}
                    }else{
                        var image=r.gameObject.AddComponent<Image>();image.color=Color.white;image.raycastTarget=n.id=="ModalScrim";
                        if(!string.IsNullOrEmpty(n.asset)){image.sprite=Art(n.asset);if(!overlay&&(n.asset=="portrait_female"||n.asset=="portrait_male")){costumePortrait=image;SetCostume(costumeId);}if(n.asset=="panel_celestial")image.type=Image.Type.Sliced;}
                        else image.color=Color.clear;
                        if(!overlay&&n.id=="GlobalProgressFill"){progress=image;r.sizeDelta=new Vector2(322,r.sizeDelta.y);image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.fillAmount=0;image.enabled=false;}
                        if(n.type=="button"){
                            var hit=RectNode(n.id+" touch",root,n.hit);var touch=hit.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
                            var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=image;button.interactable=(overlay||ready)&&(online||n.@event!="TrainingRequested");
                            string evt=n.@event;button.onClick.AddListener(()=>Handle(evt));
                            if(!string.IsNullOrEmpty(n.asset)&&n.asset.EndsWith("_normal")){string pressed=n.asset.Replace("_normal","_pressed");if(CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI06/"+pressed)){var ss=button.spriteState;ss.pressedSprite=Art(pressed);button.spriteState=ss;button.transition=Selectable.Transition.SpriteSwap;}}
                        }
                    }
                }
            }
        }
        public void CloseModal(){if(modal){modal.SetActive(false);DestroyOwned(modal);}modal=null;modalState=null;}
        public bool HasModal {get{return modal!=null;}}
        public void Show(string state,Dictionary<string,string> copy=null){CloseModal();modalState=state;modal=RectNode("Lobby modal",parent,new float[]{0,0,1920,1080}).gameObject;Draw(modal.transform,state,true,copy??new Dictionary<string,string>());}
        public void Failed(string message){Show("load_failed",new Dictionary<string,string>{{"ModalBody1","大厅资料未读取完成"},{"ModalBody2",message}});}
        public void Handle(string evt)
        {
            if(logoutBusy)return;
            if(evt=="AccountSettingsRequested"){ShowAccount(false);return;}
            if(evt=="CodexRequested"){catalogIndex=0;codexError=null;ShowCodex();dispatch("CodexRefresh");return;}
            if(evt=="OutfitRequested"||evt=="InventoryRequested"){appearanceError=appearanceNotice=null;ShowAppearance(evt=="InventoryRequested");dispatch("AppearanceRefresh");return;}
            if(evt=="MapInfoRequested"){ShowMap();return;}
            if(evt=="NoticeRequested"){ShowMessageMenu();return;}
            if(evt=="AnnouncementsRequested"){announcementIndex=announcementPage=0;ShowAnnouncements();dispatch("AnnouncementsRefresh");return;}
            if(evt=="NotificationsRequested"){notificationIndex=0;ShowNotifications();dispatch("NotificationsRefresh");return;}
            if(evt=="DevelopmentResultsRequested"){resultIndex=0;ShowDevelopment(false);return;}
            if(evt=="ModalClosed"||evt=="PrepareCancelled"){if(checking){checking=false;dispatch("MatchCancelled");}CloseModal();TryReleaseNotice();return;}
            if(evt=="ReconnectRequested"){dispatch(evt);return;}
            if(!online&&(evt=="MatchPrepareRequested"||evt=="TrainingRequested"))return;
            if(evt=="MatchPrepareRequested"){if(checking)return;checking=true;Show("match_check");dispatch(evt);return;}
            if(evt=="SettingsRequested"){dispatch("SettingsOpen");return;}
            if(evt=="HelpRequested"){Show("help",new Dictionary<string,string>{{"HelpExplanation0","完成并提交目标，且存活到结束。"},{"SkippedTutorialHint",!online?"当前离线，请先返回大厅重新连接。":completion=="skipped"?"上次跳过了引导，可以在这里补练。":"引导已完成，可以再次练习。"}});return;}
            if(evt=="RoleSwitchRequested"){
                Show("role_switch",new Dictionary<string,string>{{"ModalBody1","当前角色："+(fullRoleName??"")+"\nUID："+(playerId??"暂不可用")},{"ModalBody2",development==null?"测试币：暂不可用。返回角色列表不会删除角色。":(development.scope=="formal"?"收藏币余额：":"测试币余额：")+development.balance}});
                var identity=modal.transform.Find("ModalBody1").GetComponent<RectTransform>();identity.anchoredPosition+=new Vector2(0,20);
                var r=RectNode("DevelopmentResults touch",modal.transform,new float[]{750,590,420,60});var image=r.gameObject.AddComponent<Image>();image.sprite=Art("btn_secondary_normal");var b=r.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>Handle("DevelopmentResultsRequested"));
                var label=RectNode("DevelopmentResultsLabel",modal.transform,new float[]{750,590,420,60}).gameObject.AddComponent<Text>();label.font=font;label.fontSize=26;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.07f,.23f,.39f);label.text="查看测试结算";label.raycastTarget=false;
                return;
            }
            if(evt=="RankingRequested"){ShowRanking();dispatch("RankingRequested");return;}
            if(evt=="GrowthRequested"){
                growthInfo=null;ShowGrowth();return;
            }
            if(evt=="TrainingRequested"||evt=="CharactersRequested"||evt=="LobbyRetryRequested"){dispatch(evt);return;}
            string title=evt=="MatchPrepareRequested"?"匹配尚未开放":evt=="OutfitRequested"?"角色装扮":evt=="InventoryRequested"?"背包":evt=="CodexRequested"||evt=="MapInfoRequested"?"文明图鉴":evt=="RankingRequested"?"综合排行":evt=="NoticeRequested"?"公告":"设置";
            Show("match_failed",new Dictionary<string,string>{{"ModalTitle",title},{"ModalBody1",ModuleReason(evt)},{"ModalBody2",evt=="MatchPrepareRequested"?"尚未创建匹配队列，可先在帮助中进行新手训练。":"返回大厅后可继续查看角色和新手训练。"},{"ModalPrimaryLabel","返回大厅"}});
            var primary=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();primary.onClick.RemoveAllListeners();primary.onClick.AddListener(CloseModal);
        }
        private void SetLabel(string id,string value){Text label;if(labels.TryGetValue(id,out label)&&label)((LobbyBaselineText)label).SetContent(value);}
        public void SetCampaign(LobbyCampaign value,string error,bool stale=false)
        {
            campaign=value;campaignError=error;
            campaignStale=stale;
            SetLabel("NextZone",value==null?"全服进度暂不可用":value.next_zone_name+" · "+LobbyCampaign.StateName(value.release_state));
            SetLabel("GlobalPercentage",value==null?"—":value.target==0?"—":Math.Floor(Math.Min(100,100.0*value.current/value.target))+"%");
            SetLabel("GlobalContributionCount",value==null?"数据暂不可用":value.current.ToString("N0")+(value.target==0?" · "+LobbyCampaign.StateName(value.release_state):" / "+value.target.ToString("N0")));
            if(progress){progress.enabled=value!=null&&value.target>0;progress.fillAmount=value==null||value.target==0?0:(float)Math.Min(1,(double)value.current/value.target);}
            if(stale&&value!=null){SetLabel("NextZone","进度待刷新 · "+value.next_zone_name);SetLabel("GlobalContributionCount","旧数据 · 点击长卷重试");}
            if(modalState=="growth")ShowGrowth();
            TryReleaseNotice();
        }
        private int growthPage;private string growthInfo;
        private void ShowGrowth()
        {
            if(growthInfo!=null){ShowGrowthInformation();return;}
            var copy=new Dictionary<string,string>{{"GrowthSubtitle",campaign==null?campaignError:campaignStale?"旧进度，仅供参考 · 点击下方重新读取":campaign.release_state=="preparing"?"达标，等待开放 · 以服务端发布为准":"全服共享进度 · "+LobbyCampaign.StateName(campaign.release_state)}};
            int pages=campaign==null?1:(campaign.stages.Length+3)/4;growthPage=Mathf.Clamp(growthPage,0,pages-1);
            if(campaign!=null&&!string.IsNullOrEmpty(campaign.world_id)){
                copy["GrowthSubtitle"]="当前："+campaign.current_era_name+" · 累计 "+campaign.current+" · "+(campaign.release_state=="preparing"?"已达成，内容筹备中":LobbyCampaign.StateName(campaign.release_state));
                copy["ContributionRule"]=campaign.data_scope=="development"?"内测地图 M001 · 内测不累计正式全服贡献，后续门槛及内容待配置":"已开放："+string.Join("、",campaign.opened_maps)+" · 本人最近10局贡献："+campaign.recent_contribution;
            }
            for(int i=0;i<4;i++){
                int at=growthPage*4+i;
                bool exists=campaign!=null&&at<campaign.stages.Length;
                copy["EraNumber"+i]=exists?(at+1).ToString("00"):"";
                copy["EraTitle"+i]=exists?campaign.stages[at].title:"";
                copy["EraState"+i]=exists?LobbyCampaign.StateName(campaign.stages[at].state):"待接入";
                copy["EraSubtitle"+i]=exists?(campaign.stages[at].category=="history"?"历史文明":campaign.stages[at].category=="myth"?"神话文明":"架空文明"):"开放状态以服务端发布为准";
            }
            if(campaign!=null&&!string.IsNullOrEmpty(campaign.world_id))for(int i=0;i<4;i++)if(growthPage*4+i<campaign.stages.Length&&campaign.stages[growthPage*4+i].title==campaign.next_zone_name)copy["EraSubtitle"+i]=string.IsNullOrEmpty(campaign.next_story_preview)?"故事预告待公布":campaign.next_story_preview;
            if(pages>1)copy["GrowthTitle"]="文明长卷 · "+(growthPage+1)+" / "+pages;
            if(campaign!=null){copy["GrowthSubtitle"]=(campaignStale?"旧数据 · ":campaign.data_scope=="development"?"内测展示 · ":"")+"当前："+campaign.current_era_name+" · 累计 "+ShortNumber(campaign.current)+" / "+(campaign.target>0?ShortNumber(campaign.target):campaign.release_state=="complete"?"全部已开放":"门槛待配置");copy["ContributionRule"]=(campaignStale?"进度待刷新 · ":"")+(campaign.data_scope=="development"?"内测不计正式贡献 · ":"本人近期贡献 "+campaign.recent_contribution+" · ")+"更新："+GrowthStamp(campaign.as_of);}
            Show("growth",copy);
            for(int i=0;i<4;i++)if(campaign==null||growthPage*4+i>=campaign.stages.Length)foreach(var prefix in new[]{"EraPlaque","EraNumber","EraTitle","EraState","EraSubtitle"}){var empty=modal.transform.Find(prefix+i);if(empty)empty.gameObject.SetActive(false);}
            if(campaign!=null&&campaign.target>0){var subtitle=modal.transform.Find("GrowthSubtitle").GetComponent<RectTransform>();subtitle.anchoredPosition+=new Vector2(0,12);var track=RectNode("World progress",modal.transform,new float[]{650,318,620,6});track.gameObject.AddComponent<Image>().color=new Color(.12f,.25f,.37f);var fill=RectNode("Fill",track,new float[]{0,0,620*Mathf.Clamp01((float)((double)campaign.current/campaign.target)),6});fill.gameObject.AddComponent<Image>().color=new Color(.25f,.7f,.95f);}
            for(int i=0;i<4;i++){int at=growthPage*4+i;if(campaign==null||at>=campaign.stages.Length)continue;var icon=RectNode("Era icon "+i,modal.transform,new float[]{1190,368+i*115,28,28}).gameObject.AddComponent<Image>();icon.sprite=Art(GrowthIcon(campaign.stages[at].state));icon.preserveAspect=true;icon.color=new Color(.12f,.3f,.48f);icon.raycastTarget=false;var hit=RectNode("Era detail "+i,modal.transform,new float[]{525,330+i*115,864,108});hit.gameObject.AddComponent<Image>().color=Color.clear;hit.gameObject.AddComponent<Button>().onClick.AddListener(()=>{growthInfo=campaign.stages[at].zone_id;ShowGrowth();});}
            GrowthButton("Era previous","上一页",510,844,240,()=>{growthPage=Math.Max(0,growthPage-1);ShowGrowth();},growthPage>0);
            GrowthButton("Era page",growthPage==pages-1?"回到首页":"下一页",1160,844,240,()=>{growthPage=(growthPage+1)%pages;ShowGrowth();},pages>1);
            GrowthButton("Growth rules","贡献说明",515,250,180,()=>{growthInfo="rules";ShowGrowth();});
            GrowthButton("Growth records","贡献记录",1230,250,180,()=>{growthInfo="records";ShowGrowth();});
            if(campaign==null||campaignStale)GrowthButton("Progress retry","进度待刷新 · 点击重试",610,786,700,()=>dispatch("CampaignRetryRequested"));
        }

        public static string ShortNumber(long value){return value>=1000000000000L?(value/1000000000000d).ToString("0.#")+"万亿":value>=100000000?(value/100000000d).ToString("0.#")+"亿":value>=10000?(value/10000d).ToString("0.#")+"万":value.ToString();}
        public void SetRanking(LobbyRanking value,string state)
        {
            ranking=value;rankingState=state;
            for(int i=0;i<3;i++){
                var row=state=="ready"&&value!=null&&i<value.rows.Length?value.rows[i]:null;
                SetLabel("RankNumber"+i,row==null?"":ShortNumber(row.rank));SetLabel("RankName"+i,row==null?"":row.name);SetLabel("RankScore"+i,row==null?"":ShortNumber(row.score));
            }
            string status=state=="loading"?"正在加载排行…":state!="ready"||value==null?"排行不可用，点击重试":value.rows.Length==0?"还没有排行记录":value.self==null?"暂未上榜":"我的排名 "+ShortNumber(value.self.rank);
            SetLabel("MyRank",status);SetLabel("MyScore",state=="ready"&&value!=null&&value.self!=null?ShortNumber(value.self.score):"");
            if(modalState=="ranking")ShowRanking();
        }
        private void ShowRanking()
        {
            bool available=rankingState=="ready"&&ranking!=null;
            var copy=new Dictionary<string,string>{{"GrowthTitle","综合排行 · 大厅预览"},{"GrowthSubtitle",rankingState=="loading"?"正在读取排行…":!available?"排行暂不可用，请点击下方重试":ranking.rows.Length==0?"还没有排行记录":"全服前三与我的排名"},{"ContributionRule",rankingState=="loading"?"正在刷新…":"点击刷新排行 · 私人训练不计分"}};
            for(int i=0;i<4;i++){
                var row=!available?null:i==3?ranking.self:i<ranking.rows.Length?ranking.rows[i]:null;
                copy["EraNumber"+i]=i==3?"我":row==null?"":ShortNumber(row.rank);
                copy["EraTitle"+i]=row!=null?row.name:i==3&&available&&ranking.rows.Length>0?"暂未上榜":available?"暂无记录":"—";
                copy["EraSubtitle"+i]=row!=null?"积分 "+row.score.ToString("N0"):"";
                copy["EraState"+i]=row!=null&&i==3?"第"+ShortNumber(row.rank)+"名":"";
            }
            Show("growth",copy);modalState="ranking";
            var touch=RectNode("Rank refresh",modal.transform,new float[]{610,780,700,56});var image=touch.gameObject.AddComponent<Image>();image.color=Color.clear;image.raycastTarget=true;
            var button=touch.gameObject.AddComponent<Button>();button.interactable=rankingState!="loading"&&online;button.onClick.AddListener(()=>dispatch("RankingRetryRequested"));
        }
        public void ConfigureNotices(string scope,Func<string,bool> read,Action<string> remember){roleScope=scope;noticeRead=read;noticeRemember=remember;}
        public void TryReleaseNotice()
        {
            if(!ready||!online||campaignStale||HasModal||campaign==null||noticeRead==null||noticeRemember==null)return;
            string key=campaign.NoticeKey(roleScope);if(key==null||noticeRead(key))return;
            Show("unlocked",new Dictionary<string,string>{{"ModalBody1",campaign.next_zone_name},{"ModalBody2","全服目标已达成；进入仍需资源与准入检查。"}});noticeRemember(key);
        }
        public void CampaignFailed(string message)
        {
            campaignError=message;campaignStale=campaign!=null;
            if(campaign==null){SetCampaign(null,message);return;}
            SetLabel("NextZone","进度待刷新 · "+campaign.next_zone_name);
            SetLabel("GlobalContributionCount","旧数据 · 点击长卷重试");
            if(modalState=="growth")ShowGrowth();
        }
        public void SetConnection(bool connected,string lastSync,bool showDialog)
        {
            online=connected;if(!connected)checking=false;
            var match=parent.Find("MatchStart touch");if(match)match.GetComponent<Button>().interactable=connected&&ready;
            SetLabel("MatchStartLabel",connected?"开始匹配":"离线，无法匹配");
            SetLabel("RandomRuleCaption",connected?"私人训练不计排行与全服进度":"离线 · 上次同步 "+lastSync+" · 点击重连");
            var retry=parent.Find("Offline reconnect");
            if(!connected&&!retry){var r=RectNode("Offline reconnect",parent,new float[]{1200,995,600,72});var image=r.gameObject.AddComponent<Image>();image.color=Color.clear;image.raycastTarget=true;r.gameObject.AddComponent<Button>().onClick.AddListener(()=>dispatch("ReconnectRequested"));retry=r;}
            if(retry){retry.gameObject.SetActive(!connected);if(modal)retry.SetSiblingIndex(modal.transform.GetSiblingIndex());}
            if(!connected&&showDialog)Show("offline",new Dictionary<string,string>{{"ModalBody1","上次同步："+lastSync},{"ModalBody2","资料仅供查看，重连后才能匹配或训练。"}});
            if(!connected&&!showDialog&&modalState=="match_check")CloseModal();
        }

        public void AdmissionFailed(string message)
        {
            checking=false;Show("match_failed",new Dictionary<string,string>{{"ModalTitle","暂时无法匹配"},{"ModalBody1",message},{"ModalBody2","尚未加入队列，可返回大厅或重试。"},{"ModalPrimaryLabel","重试检查"}});
            var primary=modal.transform.Find("ModalPrimary touch").GetComponent<Button>();primary.onClick.RemoveAllListeners();primary.onClick.AddListener(()=>Handle("MatchPrepareRequested"));
        }
        private static void DestroyOwned(UnityEngine.Object value){if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){CloseModal();if(compactRoot)DestroyOwned(compactRoot.gameObject);foreach(var sprite in sprites.Values)if(sprite)DestroyOwned(sprite);}
    }
}
