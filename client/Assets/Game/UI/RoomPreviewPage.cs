using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Net.WebSockets;
#endif

namespace CivilizationReset
{
    // Development room presentation; all gameplay outcomes remain server-authoritative.
    public sealed partial class RoomPreviewPage : MonoBehaviour
    {
        [Serializable] private sealed class QueueSummary {public string candidate_id,phase;public long revision;public int capacity,human_slots,bot_slots;public bool can_cancel;}
        [Serializable] private sealed class Ticket { public string ticket_id,status,match_id,room_ticket,room_endpoint;public QueueSummary queue; }
        [Serializable] private sealed class Envelope { public Ticket data;public string code;public JoinReceipt operation; }
        [Serializable] private sealed class Appearance {public string base_avatar_id,outfit_id;}
        [Serializable] private sealed class Seat {public string actorId;public bool isBot;public Appearance appearance;}
        [Serializable] private sealed class Room {public string id,status;public Seat[] seats;}
        [Serializable] private sealed class Timeline {public float remaining_ms;public string phase;}
        [Serializable] private sealed class Snapshot {public string type,map_version,gameplay_version,self_id;public RoomGameplay.State gameplay;public RoomGameplay.Spectator spectator;public Room room;public Timeline timeline;public RoomMapView.Motion motion;}
        private TutorialEntryPage owner;private string token,message="正在查询匹配…";private Ticket ticket;
        [Serializable] private sealed class WireResult {public string type,code;public long seq;}
        [Serializable] private sealed class InteractPayload {public string target_id,phase;}
        [Serializable] private sealed class InteractAction {public string type="action.interact";public long seq;public InteractPayload payload;}
        [Serializable] private sealed class AttackPayload {public int role_epoch;public float aim_x,aim_y;}
        [Serializable] private sealed class AttackAction {public string type="action.attack";public long seq;public AttackPayload payload;}
        [Serializable] private sealed class DropPayload {public string instance_id;}
        [Serializable] private sealed class DropAction {public string type="action.drop";public long seq;public DropPayload payload;}
        private long actionSeq,lastEvent;private string queuedAction,actionMessage="靠近藏匿柜、任务台或掉落物后交互。";private bool awaitingAction,confirmLeave;
        private Vector2 aim=Vector2.right;private Vector2 scroll;
        private RoomMapView mapView;private RoomMapView spectatorMap;private long inputSeq;private float nextInput;private bool sending;
        private Snapshot snapshot;private bool busy,connected,readySent;private float received;
        private RoomGameplay.ResultPreview resultPreview;private bool queryingResult;private bool developmentCommitted,formalCommitted;private float nextResultPoll;private string settledCoins;private int settledContribution;
        private readonly RoomResultView resultView=new RoomResultView();private bool resultPending,resultFailed;private string resultNotice;
        private Texture2D huntPortrait;private string huntAppearance;
        private bool details;
        private Font font;private UnityWebRequest active;private CancellationTokenSource cancellation;
        private struct Incoming {public int generation;public string text;}
        private int socketGeneration;
        private readonly ConcurrentQueue<Incoming> incoming=new ConcurrentQueue<Incoming>();
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
        private WebSocket socket;
#endif
        private string recoveryTicket,recoveryResult;
        public static string RecoveryHint(string scope){return string.IsNullOrEmpty(scope)?null:PlayerPrefs.GetString("cr.entry.match."+scope,"");}
        public static void ClearRecoveryHint(string scope){if(string.IsNullOrEmpty(scope))return;PlayerPrefs.DeleteKey("cr.entry.match."+scope);PlayerPrefs.Save();}
        private void RememberMatch(){if(ticket==null||!Guid.TryParse(ticket.match_id,out _))return;PlayerPrefs.SetString("cr.entry.match."+owner.MatchRecoveryScope,ticket.match_id);PlayerPrefs.Save();}
        public static void Open(TutorialEntryPage owner,string token,string roleName="",string appearance="",string recoveryTicket=null,string recoveryResult=null)
        {
            if(owner.GetComponentInChildren<RoomPreviewPage>(true)!=null||UnityEngine.Object.FindObjectOfType<RoomPreviewPage>()!=null)return;
            var root=new GameObject("Development room connection",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(Image));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=30000;
            root.GetComponent<Image>().color=Color.clear;
            var page=root.AddComponent<RoomPreviewPage>();
            page.owner=owner;page.token=token;page.recoveryTicket=recoveryTicket;page.recoveryResult=recoveryResult;page.font=CivilizationReset.Content.ContentAssets.Load<Font>("GameUI/PrototypeChinese");
            owner.BeginChildFlow();page.InitializeCancelRecovery();page.InitializeJoinRecovery();page.matchRoleName=roleName;page.matchAppearance=appearance;page.CreateMatchingView();owner.gameObject.SetActive(false);page.StartCoroutine(page.Enter());
        }
        private IEnumerator Request(string path,string method,string body,Action<long,Envelope> done)
        {
            string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}
            using(var r=new UnityWebRequest(url,method)){
                active=r;r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;r.redirectLimit=0;
                if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}
                try{
                    yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);
                    yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);
                    Envelope reply=null;try{reply=JsonUtility.FromJson<Envelope>(r.downloadHandler.text);}catch{}
                    if(reply!=null&&(path.StartsWith("/v1/match/operations/")||body!=null&&body.Contains("\"operation_id\""))){try{reply.operation=JsonUtility.FromJson<JoinEnvelope>(r.downloadHandler.text)?.data;}catch{}}
                    done(r.responseCode,reply);
                }finally{if(active==r)active=null;}
            }
        }
        private string Versions=>"\"map_id\":\"M001\",\"protocol_version\":\"local-test-v0\",\"content_version\":\""+CivilizationReset.Content.ContentRuntime.Instance.ContentVersion+"\"";
        private IEnumerator Enter(){if(enteringMatch)yield break;enteringMatch=true;try{yield return PrepareAndEnter();}finally{enteringMatch=false;}}
        private IEnumerator PrepareAndEnter(){
            if(!cancelRecoveryReady){message="匹配恢复记录不可读，请检查本机存储后重试。";InitializeCancelRecovery();if(!cancelRecoveryReady)yield break;}
            if(cancelMatchIntent){yield return CancelWaitingMatch();if(!this||cancelMatchIntent||ticket!=null&&TerminalMatch(ticket.status))yield break;}

            var contentRuntime=CivilizationReset.Content.ContentRuntime.Instance;
            message="正在准备并校验地图资源…";
            yield return contentRuntime.Prepare("map:M001");
            if(!contentRuntime.Success||!contentRuntime.PinMatch(owner.MatchRecoveryScope)){message=contentRuntime.Error;yield break;}
            if(mapView==null){mapView=new RoomMapView();spectatorMap=new RoomMapView{Spectating=true};}

            if(!joinRecoveryReady){InitializeJoinRecovery();if(!joinRecoveryReady){message="入队恢复记录不可读，请检查存储后重试。";yield break;}}
            yield return EnterCore();
        }
        private bool observedMatch;
        private IEnumerator EnterCore()
        {
            if(!string.IsNullOrEmpty(recoveryResult)){ticket=new Ticket{match_id=recoveryResult,status="finished"};yield return QueryResult();yield break;}
            if(resultPreview!=null&&ticket!=null){yield return QueryResult();yield break;}
            if(busy)yield break;busy=true;CloseSocket();ticket=null;snapshot=null;mapView.State=null;mapView.Gameplay=null;readySent=false;
            long status=0;Envelope reply=null;
            if(!string.IsNullOrEmpty(recoveryTicket)){
                yield return Request("/v1/match/tickets/"+recoveryTicket,"GET",null,(s,r)=>{status=s;reply=r;});busy=false;
                if(status!=200||reply?.data==null){if(status==404||status==409)ticket=new Ticket{status="failed"};message="原房间恢复失败，可重试或返回大厅；不会创建新匹配。";yield break;}
                ticket=reply.data;
            }
            else if(joinRecord!=null){yield return ResolveJoin(value=>ticket=value);busy=false;if(ticket==null)yield break;}
            else{
                yield return Request("/v1/match/current","GET",null,(s,r)=>{status=s;reply=r;});
                if(status==200&&reply!=null&&(reply.data==null||string.IsNullOrEmpty(reply.data.ticket_id))){
                    if(observedMatch){busy=false;ticket=new Ticket{status="expired"};message="服务器确认原匹配已结束，请返回大厅。";yield break;}
                    if(!joinJournal.Begin(out joinRecord)){busy=false;message="无法保存入队记录，尚未发送匹配。";yield break;}
                    yield return ResolveJoin(value=>ticket=value);
                }else if(status==200&&reply?.data!=null)ticket=reply.data;
                else message="匹配查询失败，请重试。";
                busy=false;if(ticket==null)yield break;
            }
            observedMatch=true;
            while(ticket.status=="waiting"){
                message="正在寻找玩家，请稍候…";yield return new WaitForSecondsRealtime(.5f);
                if(busy)yield break;
                yield return Request("/v1/match/tickets/"+ticket.ticket_id,"GET",null,(s,r)=>{status=s;reply=r;});
                if(status!=200||reply==null||reply.data==null){message="匹配状态未知，请重试查询。";yield break;}
                ticket=reply.data;
            }
            RememberMatch();
            if(TerminalMatch(ticket.status)){
                message="房间状态："+ticket.status+"。可返回大厅。";if(ticket.status=="finished")yield return QueryResult();yield break;
            }
            if(ticket.status=="started"){
                yield return Request("/v1/matches/"+ticket.match_id+"/reconnect","POST","{}",(s,r)=>{status=s;reply=r;});
                if(status!=200||reply==null||reply.data==null){message="原对局无法重连，请返回大厅。";yield break;}
                ticket=reply.data;
            }
            string endpoint;
            if(ticket.room_endpoint!="/room"||string.IsNullOrEmpty(ticket.room_ticket)||!ServiceEndpoint.TryUrl("/room",out endpoint)){
                message="房间连接资料不完整，请重试查询。";yield break;
            }
            if(ticket.status=="assigned"){message="服务器已锁定本场席位。";UpdateMatchingView();yield return null;}
            var uri=new UriBuilder(endpoint);uri.Scheme=uri.Scheme=="https"?"wss":"ws";
            message="正在建立房间连接…";connectingMatch=true;matchConnectAt=Time.realtimeSinceStartup;cancellation=new CancellationTokenSource();
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
            _ = Receive(uri.Uri,ticket.room_ticket,cancellation.Token,socketGeneration);
#else
#if UNITY_WEBGL
            OpenWechatSocket(uri.Uri.AbsoluteUri,ticket.room_ticket);
#else
            message="当前平台房间传输尚未接入。";
#endif
#endif
        }
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
        private async Task Receive(Uri uri,string grant,CancellationToken cancel,int generation)
        {
            try{
                WebSocket client;if(DesktopTransport.Enabled)client=await DesktopSocket.Connect(uri,cancel);else{var regular=new ClientWebSocket();await regular.ConnectAsync(uri,cancel);client=regular;}if(cancel.IsCancellationRequested){client.Dispose();return;}socket=client;
                byte[] auth=Encoding.UTF8.GetBytes("{\"type\":\"authenticate\",\"room_ticket\":\""+grant+"\"}");
                await client.SendAsync(new ArraySegment<byte>(auth),WebSocketMessageType.Text,true,cancel);
                byte[] buffer=new byte[65536];
                while(!cancel.IsCancellationRequested){
                    int length=0;WebSocketReceiveResult result;
                    do{if(length==buffer.Length)throw new InvalidOperationException();result=await client.ReceiveAsync(new ArraySegment<byte>(buffer,length,buffer.Length-length),cancel);length+=result.Count;
                        if(result.MessageType!=WebSocketMessageType.Text)throw new InvalidOperationException();
                    }while(!result.EndOfMessage);
                    if(!cancel.IsCancellationRequested)incoming.Enqueue(new Incoming{generation=generation,text=Encoding.UTF8.GetString(buffer,0,length)});
                }
            }catch(Exception error){Debug.LogWarning("Room transport failure: "+error.GetType().Name+" / "+error.InnerException?.GetType().Name);
#if CR_DESKTOP_INVITE_QA
                if(error.InnerException is System.Security.Authentication.AuthenticationException)Debug.LogWarning("Room TLS: "+error.InnerException.Message+" / "+error.InnerException.InnerException?.Message);
#endif
                if(!cancel.IsCancellationRequested)incoming.Enqueue(new Incoming{generation=generation,text="disconnected"});}
        }
#endif
        private void Update()
        {
            if(ticket!=null&&!string.IsNullOrEmpty(ticket.match_id)&&(resultPreview!=null||!connected)&&!developmentCommitted&&!formalCommitted&&!queryingResult&&!busy&&Time.realtimeSinceStartup>=nextResultPoll){nextResultPoll=Time.realtimeSinceStartup+3;StartCoroutine(QueryResult());}
            Incoming receivedMessage;while(incoming.TryDequeue(out receivedMessage)){
                if(receivedMessage.generation!=socketGeneration)continue;string raw=receivedMessage.text;
                if(raw=="disconnected"){connected=false;message="连接已断开，操作已停止。服务器保留15秒重连机会，角色仍可能受攻击。";continue;}
                WireResult response=null;try{response=JsonUtility.FromJson<WireResult>(raw);}catch{}
                if(response!=null&&(response.type=="action.result"||response.type=="spectate.result")){awaitingAction=false;actionMessage=RoomGameplay.Result(response.code);continue;}
                Snapshot next=null;try{next=JsonUtility.FromJson<Snapshot>(raw);}catch{}
                if(next==null||next.type!="snapshot"||next.room==null||ticket==null||next.room.id!=ticket.match_id){CloseSocket();message="房间数据校验失败。";return;}
                if(!mapView.Valid(next.map_version)||next.gameplay_version!=RoomGameplay.Version){CloseSocket();message="地图版本不匹配，请更新客户端。";return;}
                if(next.motion!=null&&next.motion.self!=null&&!string.IsNullOrEmpty(next.motion.self.actor_id)){if(next.motion.self.actor_id!=next.self_id){CloseSocket();message="玩家位置归属不匹配。";return;}mapView.State=next.motion;inputSeq=Math.Max(inputSeq,next.motion.self.ack);}
                if(next.gameplay!=null&&next.gameplay.self!=null&&!string.IsNullOrEmpty(next.gameplay.self.role)){
                    if(next.gameplay.result_preview!=null&&(string.IsNullOrEmpty(next.gameplay.result_preview.digest)||next.gameplay.result_preview.match_id!=next.room.id))next.gameplay.result_preview=null;
                    mapView.Gameplay=next.gameplay;if(next.gameplay.result_preview!=null&&!string.IsNullOrEmpty(next.gameplay.result_preview.digest)&&next.gameplay.result_preview.match_id==next.room.id)resultPreview=next.gameplay.result_preview;actionSeq=Math.Max(actionSeq,next.gameplay.self.action_ack);
                    if(snapshot?.gameplay?.self!=null&&snapshot.room.id==next.room.id&&Time.realtimeSinceStartup-received<1){var before=snapshot.gameplay.self;var after=next.gameplay.self;if(after.health<before.health)GameAudio.Cue("hit");else if(after.memory>before.memory)GameAudio.Cue("pickup");else if(after.objective?.state=="accepted"&&before.objective?.state!="accepted")GameAudio.Cue("confirm");}
                    foreach(var ev in next.gameplay.events??new RoomGameplay.Event[0])if(ev.seq>lastEvent){lastEvent=ev.seq;var notice=RoomGameplay.Notice(ev.type);if(notice!=null)actionMessage=notice;}
                }
                snapshot=next;
                mapView.Outfits.Clear();spectatorMap.Outfits.Clear();mapView.Appearances.Clear();spectatorMap.Appearances.Clear();mapView.Bots.Clear();spectatorMap.Bots.Clear();
                foreach(var seat in next.room.seats??new Seat[0])if(!string.IsNullOrEmpty(seat.actorId)&&seat.appearance!=null){if(seat.isBot){mapView.Bots.Add(seat.actorId);spectatorMap.Bots.Add(seat.actorId);}
                    mapView.Outfits[seat.actorId]=seat.appearance.outfit_id;spectatorMap.Outfits[seat.actorId]=seat.appearance.outfit_id;mapView.Appearances[seat.actorId]=seat.appearance.base_avatar_id;spectatorMap.Appearances[seat.actorId]=seat.appearance.base_avatar_id;}
                var watch=next.spectator;
                if(watch!=null&&watch.motion!=null&&watch.motion.self!=null&&watch.world!=null&&watch.world.target!=null&&watch.motion.self.actor_id==watch.target_actor_id){
                    var world=watch.world;spectatorMap.State=watch.motion;
                    spectatorMap.Gameplay=new RoomGameplay.State{boss_phase=world.boss_phase,decorative_doors=world.decorative_doors,self=new RoomGameplay.Self{health=world.target.health,alive=world.target.alive,stone_remaining_ms=world.target.stone?1:0,pending_attack=world.target.pending_attack},visible=world.visible,items=world.items,nodes=world.nodes,npcs=world.npcs,submit_points=world.submit_points,public_progress=world.public_progress,rule_id=world.rule_id,closed_hides=world.closed_hides,frozen=world.frozen};
                }else{spectatorMap.State=null;spectatorMap.Gameplay=null;}connected=true;received=Time.realtimeSinceStartup;
                message=next.room.status=="finished"?"服务端300秒已冻结，请查看下方权威结算结果。":"房间已连接，状态："+next.room.status;
                if(next.room.status=="loading"&&!readySent){readySent=true;StartCoroutine(Ready());}
            }
#if UNITY_EDITOR || UNITY_WEBGL || UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(connected&&!sending&&queuedAction!=null){var command=queuedAction;queuedAction=null;_ = SendAction(command,socketGeneration);}
            if(connected&&snapshot!=null&&snapshot.room.status=="started"&&mapView.State!=null&&mapView.Gameplay!=null&&mapView.Gameplay.self.alive&&!sending&&Time.realtimeSinceStartup>=nextInput){
                nextInput=Time.realtimeSinceStartup+.05f;var direction=mapView.Direction(Application.isFocused&&!details&&!confirmLeave);if(direction.sqrMagnitude>.01f)aim=direction.normalized;mapView.Aim=aim;_ = SendMove(direction,socketGeneration);
            }
#endif
            if(heldTarget!=null&&(!Application.isFocused||details||confirmLeave||mapView.FullMap||heldSource==1&&Input.GetKeyUp(KeyCode.E)||heldSource==2&&Input.GetMouseButtonUp(0)))ReleaseHeldInteraction();
            FlushInteractionRelease();
            if(Application.isFocused&&connected&&!details&&!confirmLeave&&!mapView.FullMap){if(Input.GetKeyDown(KeyCode.E))BeginHeldInteraction(1);if(Input.GetKeyDown(KeyCode.Space))QueueAttack();}
            if(connected&&Time.realtimeSinceStartup-received>5){CloseSocket();message="5秒未收到服务器快照，已停止显示推进。请重试连接。";}
        }
        [Serializable] private sealed class MoveInput {public string type="move";public long seq;public float x,y;}
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
        private async Task SendMove(Vector2 direction,int generation){
            sending=true;
            try{var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new MoveInput{seq=++inputSeq,x=direction.x,y=direction.y}));
                await socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,cancellation.Token);
            }catch{incoming.Enqueue(new Incoming{generation=generation,text="disconnected"});}
            finally{if(generation==socketGeneration)sending=false;}
        }
#endif
        private bool CanAct(){return connected&&!confirmLeave&&!busy&&!awaitingAction&&queuedAction==null&&mapView.Gameplay!=null&&mapView.Gameplay.self!=null&&mapView.Gameplay.self.alive&&!mapView.Gameplay.frozen;}
        [Serializable] private sealed class SpectateInput {public string type="spectate",target_actor_id;}
        private void QueueSpectate(string target){
            if(!connected||busy||awaitingAction||queuedAction!=null||mapView.Gameplay==null||mapView.Gameplay.self.alive||mapView.Gameplay.frozen)return;
            queuedAction=JsonUtility.ToJson(new SpectateInput{target_actor_id=target});awaitingAction=true;
        }
        private void CycleSpectate(int direction){
            var watch=snapshot==null?null:snapshot.spectator;var options=watch==null?null:watch.candidates;if(options==null||options.Length==0)return;
            int index=Array.FindIndex(options,c=>c.actor_id==watch.target_actor_id);QueueSpectate(options[index<0?0:(index+direction+options.Length)%options.Length].actor_id);
        }
        private bool CanQueueInteraction(){
            if(!CanAct())return false;var self=mapView.Gameplay.self;
            if(self.stone_remaining_ms>0)return false;
            if(self.hide_state!="none"||self.interaction_remaining_ms>0)return !string.IsNullOrEmpty(self.hide_id)||!string.IsNullOrEmpty(self.interaction_target);
            return !self.pending_attack&&!string.IsNullOrEmpty(self.context?.id);
        }
        private bool CanQueueAttack(){
            if(!CanAct())return false;var self=mapView.Gameplay.self;
            return self.role=="pursuer"&&self.stone_remaining_ms<=0&&self.hide_state=="none"&&!self.pending_attack&&self.cooldown_remaining_ms<=0&&snapshot?.timeline!=null&&(300000-snapshot.timeline.remaining_ms)/50>=self.attack_enabled_tick;
        }
        private void QueueInteract(){
            if(!CanQueueInteraction())return;var self=mapView.Gameplay.self;
            bool cancel=self.hide_state!="none"||self.interaction_remaining_ms>0;string target=cancel?(string.IsNullOrEmpty(self.hide_id)?self.interaction_target:self.hide_id):self.context==null?null:self.context.id;if(string.IsNullOrEmpty(target))return;
            queuedAction=JsonUtility.ToJson(new InteractAction{seq=++actionSeq,payload=new InteractPayload{target_id=target,phase=cancel?"cancel":"begin"}});awaitingAction=true;
        }
        private void QueueDrop(string id){
            if(!CanAct())return;
            queuedAction=JsonUtility.ToJson(new DropAction{seq=++actionSeq,payload=new DropPayload{instance_id=id}});awaitingAction=true;
        }
        private void QueueAttack(){
            if(!CanQueueAttack())return;var self=mapView.Gameplay.self;
            queuedAction=JsonUtility.ToJson(new AttackAction{seq=++actionSeq,payload=new AttackPayload{role_epoch=self.role_epoch,aim_x=aim.x*1000,aim_y=aim.y*1000}});awaitingAction=true;
        }
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
        private async Task SendAction(string command,int generation){
            sending=true;try{var bytes=Encoding.UTF8.GetBytes(command);await socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,cancellation.Token);}
            catch{incoming.Enqueue(new Incoming{generation=generation,text="disconnected"});}finally{if(generation==socketGeneration)sending=false;}
        }
#endif
        private IEnumerator Ready()
        {
            // Present the validated loading snapshot before acknowledging readiness. No synthetic timer.
            UpdateMatchingView();yield return null;
            yield return Request("/v1/matches/"+ticket.match_id+"/ready","POST","{"+Versions+",\"rules_version\":\"fd1-baseline-1\",\"map_version\":\""+mapView.Map.map_version+"\",\"gameplay_version\":\""+RoomGameplay.Version+"\"}",(status,reply)=>{
                if(status!=200){CloseSocket();message="就绪失败："+(reply==null?"连接不可用":reply.code)+"。请重新查询。";}
            });
        }
        [Serializable] private sealed class SettledResult {public string match_id,digest,collection_coin_delta,outcome;public bool objective_completed;public int score,world_contribution;public string[] codex_unlocked;public RoomGameplay.ScoreBreakdown score_breakdown;}
        [Serializable] private sealed class ResultStatus {public string state,phase,scope;public int next_poll_after_ms;public RoomGameplay.ResultPreview preview;public SettledResult result;}
        [Serializable] private sealed class ResultEnvelope {public ResultStatus data;public string code;}
        private bool ApplyResult(ResultStatus data){
            if(data==null||ticket==null)return false;
            if(developmentCommitted||formalCommitted)return true;
            if(data.state=="committed"){
                var r=data.result;var b=r==null?null:r.score_breakdown;
                if(r==null||r.match_id!=ticket.match_id||string.IsNullOrEmpty(r.digest)||b==null||
                    (data.scope!="formal"&&data.scope!="development")||r.score<0||r.score>100||
                    Array.IndexOf(new[]{"victory","survived_unqualified","eliminated","aborted"},r.outcome)<0||
                    string.IsNullOrEmpty(r.collection_coin_delta)||r.collection_coin_delta.Length>19||
                    Array.Exists(r.collection_coin_delta.ToCharArray(),c=>c<'0'||c>'9')||
                    b.victory<0||b.victory>40||b.objective<0||b.objective>20||b.public_task<0||b.public_task>20||b.memory<0||b.memory>10||b.trick<0||b.trick>10||
                    (long)b.victory+b.objective+b.public_task+b.memory+b.trick!=r.score||r.codex_unlocked==null||r.world_contribution<0)return false;
                if(r.outcome=="victory"&&!r.objective_completed||b.victory!=(r.outcome=="victory"?40:0)||b.objective!=(r.objective_completed?20:0))return false;
                if(r.outcome!="victory"&&(r.collection_coin_delta!="0"||r.codex_unlocked.Length!=0||b.memory!=0))return false;
                if(r.outcome=="aborted"&&(r.score!=0||r.objective_completed||r.world_contribution!=0))return false;
                resultPreview=new RoomGameplay.ResultPreview{match_id=r.match_id,digest=r.digest,outcome=r.outcome,score=r.score,score_breakdown=b,objective_completed=r.objective_completed,proposed_collection_coin_delta=r.collection_coin_delta,proposed_codex_unlocks=r.codex_unlocked};
                developmentCommitted=data.scope=="development";formalCommitted=data.scope=="formal";settledCoins=r.collection_coin_delta;settledContribution=r.world_contribution;
                resultPending=false;resultFailed=false;
                if(r.outcome=="victory")GameAudio.Cue("victory");ticket.status="finished";confirmLeave=false;CloseSocket();
                message=r.outcome=="aborted"?"对局已作废；本局不发放胜利奖励，贡献资格由服务器补偿。":developmentCommitted?"开发对局结算完成，测试奖励已到账。":"结算完成，奖励已由服务器处理。";
                return true;
            }
            if(data.state!="pending")return false;
            // A live round has no settlement yet. Do not replace a disconnect/retry
            // message with a false settlement-in-progress notice from background polling.
            if(data.phase=="round_active"){
                nextResultPoll=Time.realtimeSinceStartup+Mathf.Clamp(data.next_poll_after_ms>0?data.next_poll_after_ms/1000f:1,1,30);
                return true;
            }
            var preview=data.preview;
            resultPending=true;resultFailed=false;
            if(preview!=null&&preview.match_id==ticket.match_id&&!string.IsNullOrEmpty(preview.digest))resultPreview=preview;
            nextResultPoll=Time.realtimeSinceStartup+Mathf.Clamp(data.next_poll_after_ms>0?data.next_poll_after_ms/1000f:1,1,30);
            message="结算处理中，奖励尚未到账，可返回大厅稍后查看。";return true;
        }
        private IEnumerator QueryResult(){
            if(queryingResult||ticket==null||string.IsNullOrEmpty(ticket.match_id))yield break;
            string url;if(!ServiceEndpoint.TryUrl("/v1/matches/"+ticket.match_id+"/result",out url)){resultFailed=true;message="结算服务地址不可用，请稍后重试。";yield break;}queryingResult=true;
            using(var r=UnityWebRequest.Get(url)){r.timeout=8;try{
                yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return DesktopTransport.Send(r);DevelopmentSession.Observe(r,token);
                ResultEnvelope reply=null;try{reply=JsonUtility.FromJson<ResultEnvelope>(r.downloadHandler.text);}catch{}
                if(r.responseCode==200&&ApplyResult(reply?.data)){}
                else {resultFailed=true;message="结果暂不可用，可重试查询；不会本地补算奖励。";}
            }finally{queryingResult=false;}}
        }
        private IEnumerator Leave()
        {
            if(busy)yield break;busy=true;resultNotice=null;long status=200;
            if(ticket!=null){
                if(string.IsNullOrEmpty(ticket.match_id)){
                    Envelope response=null;
                    yield return Request("/v1/match/tickets/"+ticket.ticket_id,"DELETE",null,(s,r)=>{status=s;response=r;});
                    if(response!=null&&response.code=="MATCH_ALREADY_ASSIGNED"){
                        yield return Request("/v1/match/current","GET",null,(s,r)=>{status=s;if(r!=null&&r.data!=null)ticket=r.data;});
                    }
                }
                if(!string.IsNullOrEmpty(ticket.match_id)&&ticket.status!="finished"&&ticket.status!="abandoned")
                    yield return Request("/v1/matches/"+ticket.match_id+"/leave","POST","{\"reason\":\"editor_exit\",\"confirm_abandon\":"+(confirmLeave?"true":"false")+"}",(s,r)=>status=s);
            }
            busy=false;
            if(status!=200&&status!=404){resultNotice=message="退出结果未确认，请重试。";yield break;}
            if(!CivilizationReset.Content.ContentRuntime.Instance.ReleaseMatch(owner.MatchRecoveryScope)){resultNotice=message="资源解锁失败，请重试。";yield break;}CloseSocket();owner.TrainingReturn(true);Destroy(gameObject);
        }
        private void LateUpdate()
        {
            UpdateMatchingView();
            bool active=connected&&Time.realtimeSinceStartup-received<=.35f&&Application.isFocused;
            if(mapView!=null)mapView.SetPresentationActive(active&&mapView.Gameplay!=null&&!mapView.Gameplay.frozen);
            if(spectatorMap!=null)spectatorMap.SetPresentationActive(active&&spectatorMap.Gameplay!=null&&!spectatorMap.Gameplay.frozen);
        }
        private void OnGUI()
        {
            if(matchOverlay!=null&&matchOverlay.activeSelf)return;
            var matrix=GUI.matrix;
            var safe=Screen.safeArea;float scale=Application.isMobilePlatform?MobileLayout.Density:Mathf.Max(1,Mathf.Min(safe.width/1280f,safe.height/720f));
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            try{DrawPage(safe.width/scale,safe.height/scale);}finally{GUI.matrix=matrix;}
        }
        private void DrawPage(float viewWidth,float viewHeight)
        {
            if(resultPreview!=null||resultPending||ticket?.status=="finished"||mapView?.Gameplay?.frozen==true){
                var action=resultView.Draw(viewWidth,viewHeight,font,new RoomResultView.Model{Result=resultPreview,Committed=developmentCommitted||formalCommitted,Development=developmentCommitted,Querying=queryingResult,Busy=busy,Failed=resultFailed,Coins=settledCoins,Contribution=settledContribution,Message=busy?"正在返回大厅…":resultNotice??(resultFailed?message:null)});
                if(action==RoomResultView.Action.Retry)StartCoroutine(QueryResult());
                if(action==RoomResultView.Action.Leave){StopAllCoroutines();StartCoroutine(Leave());}
                return;
            }
            var oldColor=GUI.color;GUI.color=new Color(.035f,.06f,.1f);GUI.DrawTexture(new Rect(0,0,viewWidth,viewHeight),Texture2D.whiteTexture);GUI.color=oldColor;
            int size=Mathf.RoundToInt(Mathf.Clamp(viewHeight/30,16,22));
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true};
            var button=RoomHudButton(Mathf.Max(18,size));
            if(confirmLeave){
                var underlayEnabled=GUI.enabled;GUI.enabled=false;
                if(mapView?.State!=null)mapView.Draw(new Rect(0,0,viewWidth,viewHeight),font,false);
                GUI.enabled=underlayEnabled;
                var color=GUI.color;var enabled=GUI.enabled;GUI.color=new Color(0,0,0,.7f);GUI.DrawTexture(new Rect(0,0,viewWidth,viewHeight),Texture2D.whiteTexture);GUI.color=color;
                float w=Mathf.Min(560,viewWidth-24),h=Mathf.Min(270,viewHeight-24);var modal=new Rect((viewWidth-w)/2,(viewHeight-h)/2,w,h);HudArt(modal,"hud_task");
                var heading=HudText(24,TextAnchor.MiddleCenter);heading.font=Content.ContentAssets.Load<Font>("GameUI/PrototypeChineseBold")??font;
                GUI.Label(new Rect(modal.x+20,modal.y+18,w-40,40),"确认放弃本局？",heading);
                GUI.Label(new Rect(modal.x+24,modal.y+70,w-48,h-140),"确认后角色将立即淘汰并掉落随身物品，不能通过重连复活。",HudText(18));
                float bw=(w-60)/2;GUI.enabled=!busy;
                if(GUI.Button(new Rect(modal.x+24,modal.yMax-62,bw,44),"继续本局",button))confirmLeave=false;
                if(GUI.Button(new Rect(modal.x+36+bw,modal.yMax-62,bw,44),busy?"正在离开…":"确认放弃",button)){StopAllCoroutines();StartCoroutine(Leave());}
                GUI.enabled=enabled;return;
            }
            // Keep result actions near the wing artwork's original 4.5:1 ratio.
            if(resultPreview!=null){button.fixedWidth=Mathf.Min(288,viewWidth-48);button.stretchWidth=false;}
            bool showMap=resultPreview==null&&mapView!=null&&mapView.State!=null;
            bool observing=mapView!=null&&mapView.Gameplay!=null&&!mapView.Gameplay.self.alive;
            bool panel=details||!showMap||(observing&&spectatorMap.State==null)||resultPreview!=null||confirmLeave||!connected;
            float width=showMap?Mathf.Min(viewWidth,Mathf.Max(260,viewWidth*.28f)):Mathf.Min(800,viewWidth-40);
            bool compactPanel=panel&&showMap&&viewWidth<900;
            if(compactPanel)width=viewWidth;
            float sceneWidth=viewWidth-(panel&&viewWidth>=900?width:0);
            if(showMap&&!compactPanel){if(observing){if(connected&&spectatorMap.State!=null)spectatorMap.Draw(new Rect(0,80,sceneWidth,viewHeight-80),font,false);}
                else mapView.Draw(new Rect(0,80,sceneWidth,viewHeight-80),font,connected);
                DrawHud(sceneWidth,viewHeight,style,button,observing);
            }
            if(!panel)return;
            var prior=GUI.color;GUI.color=new Color(.04f,.08f,.13f);GUI.DrawTexture(new Rect(showMap?viewWidth-width:(viewWidth-width)/2,0,width,viewHeight),Texture2D.whiteTexture);GUI.color=prior;
            GUILayout.BeginArea(new Rect(showMap?viewWidth-width:(viewWidth-width)/2,showMap?0:40,width,viewHeight-(showMap?0:80)),GUI.skin.box);
            scroll=GUILayout.BeginScrollView(scroll);GUILayout.Label("对局信息",style);GUILayout.Space(12);
            if(details&&GUILayout.Button("收起详情，返回对局",button,GUILayout.Height(44)))details=false;
            GUILayout.Label(formalCommitted?"正式对局 · 服务端结算记录":"开发对局 · 奖励计入测试账本",style);
            GUILayout.Space(18);GUILayout.Label(message,style);
            if(snapshot!=null){int humans=0,bots=0;foreach(var seat in snapshot.room.seats??new Seat[0]){if(seat.isBot)bots++;else humans++;}
                GUILayout.Label("真人 "+humans+" / 机器人席位 "+bots,style);
                if(snapshot.timeline!=null)GUILayout.Label("服务器剩余 "+Mathf.CeilToInt(snapshot.timeline.remaining_ms/1000)+" 秒 · "+snapshot.timeline.phase,style);
            }
            if(resultPreview==null&&mapView!=null&&mapView.Gameplay!=null&&mapView.Gameplay.self!=null){
                var game=mapView.Gameplay;var self=game.self;
                GUILayout.Label("生命 "+self.health+" / 3 · "+(self.alive?(self.role=="pursuer"?"追击者":"求生者"):"已淘汰"),style);
                GUILayout.Label(RoomGameplay.ObjectiveText(self.objective),style);
                if(self.objective!=null&&self.objective.type=="O001"){
                    var targetObjective=self.objective;
                    if(huntAppearance!=targetObjective.target_appearance){huntAppearance=targetObjective.target_appearance;huntPortrait=string.IsNullOrEmpty(huntAppearance)?null:CivilizationReset.Content.ContentAssets.Load<Texture2D>("UI04/portrait_"+(huntAppearance.Contains("female")?"female":"male"));}
                    GUILayout.BeginHorizontal();if(huntPortrait){var rect=GUILayoutUtility.GetRect(54,54,GUILayout.Width(54));GUI.DrawTexture(rect,huntPortrait,ScaleMode.ScaleToFit);}
                    GUILayout.Label(targetObjective.target_name+(targetObjective.target_is_bot?" [机器人]":""),style);GUILayout.EndHorizontal();
                }
                if(self.hunt_hint!=null&&!string.IsNullOrEmpty(self.hunt_hint.room))GUILayout.Label("目标房间线索："+self.hunt_hint.room,style);
                if(self.hunt_warning>0)GUILayout.Label("注意：即将暴露你的房间线索",style);
                if(self.idle_warning>0)GUILayout.Label("停留过久：即将向守关者提供房间线索",style);
                if(!self.alive)GUILayout.Label("已淘汰："+RoomGameplay.Elimination(self.elimination_reason)+"。可返回大厅开始新局。",style);
                GUILayout.Label("规则："+RoomGameplay.Rule(game.rule_id),style);
                if(game.warning!=null&&game.warning.effective_tick>0){GUILayout.Label("身份将在第 "+(game.warning.effective_tick/20)+" 秒轮换",style);if(game.warning.closing_soon)GUILayout.Label("检修点即将关闭，请离开藏匿点。",style);}
                if(self.stone_remaining_ms>0)GUILayout.Label("石化："+(self.stone_remaining_ms/1000).ToString("F1")+" 秒",style);
                if(self.hide_state!="none")GUILayout.Label((self.hide_state=="hidden"?"正在藏匿：":"进入藏匿：")+(self.hide_remaining_ms/1000).ToString("F1")+" 秒"+(self.hide_warning?" · 即将离开":""),style);
                if(self.pending_attack)GUILayout.Label("攻击前摇中…",style);
                GUI.enabled=CanQueueInteraction();
                string target=self.hide_state!="none"?"离开 / 取消藏匿":self.interaction_remaining_ms>0?"取消交互":self.context==null||string.IsNullOrEmpty(self.context.id)?"靠近可交互目标":RoomGameplay.Target(self.context.kind);
                if(NeedsHold(self.context?.kind)&&self.interaction_remaining_ms<=0&&self.hide_state=="none")GUILayout.Label("关闭详情后长按交互按钮，松开取消。",style);else if(GUILayout.Button(target,button,GUILayout.Height(48)))QueueInteract();
                if(self.role=="pursuer"){
                    GUI.enabled=CanQueueAttack();
                    if(GUILayout.Button(self.cooldown_remaining_ms>0?"攻击冷却 "+(self.cooldown_remaining_ms/1000).ToString("F1")+" 秒":"攻击（空格，朝移动方向）",button,GUILayout.Height(48)))QueueAttack();
                }
                GUI.enabled=true;GUILayout.Label(actionMessage,style);
                GUILayout.Label("本局公共进度 "+mapView.Gameplay.public_progress+" / 100 · 随身记忆 "+self.memory,style);
                if(self.interaction_remaining_ms>0)GUILayout.Label("交互剩余 "+(self.interaction_remaining_ms/1000).ToString("0.0")+" 秒 · 移动会中断",style);
                foreach(var held in self.items??new RoomGameplay.HeldItem[0]){
                    GUI.enabled=CanAct()&&self.interaction_remaining_ms<=0;
                    if(GUILayout.Button(RoomGameplay.ItemName(held.kind,held.variant)+" · 丢弃",button,GUILayout.Height(38)))QueueDrop(held.id);
                }
                GUI.enabled=true;
            }
            if(resultPreview!=null){
                GUILayout.Label(RoomGameplay.Outcome(resultPreview.outcome)+" · "+resultPreview.score+" 分",style);
                var score=resultPreview.score_breakdown;
                if(score!=null)GUILayout.Label("胜利 "+score.victory+" / 目标 "+score.objective+" / 公共任务 "+score.public_task+" / 记忆 "+score.memory+" / 巧妙操作 "+score.trick,style);
                GUILayout.Label(resultPreview.outcome=="aborted"?"对局作废 · 无胜利奖励":formalCommitted?"结算完成 · 服务器已处理":developmentCommitted?"开发结算完成 · 测试奖励已到账":"结算处理中 · 奖励未到账",style);
                GUILayout.Label(formalCommitted?"本局收藏币："+settledCoins:developmentCommitted?"本局测试收藏币："+settledCoins:"待事务处理收藏币："+resultPreview.proposed_collection_coin_delta,style);
                if(formalCommitted||developmentCommitted){
                    GUILayout.Label("本局解锁图鉴："+(resultPreview.proposed_codex_unlocks.Length==0?"无":string.Join("、",resultPreview.proposed_codex_unlocks)),style);
                    GUILayout.Label("全服贡献："+settledContribution,style);
                }
            }
            if(ticket!=null&&!string.IsNullOrEmpty(ticket.match_id)&&(resultPreview!=null||ticket.status=="finished"||(mapView.Gameplay!=null&&mapView.Gameplay.frozen))){
                GUI.enabled=!queryingResult&&!busy;if(GUILayout.Button("重新查询权威结果",button,GUILayout.Height(resultPreview!=null?64:42)))StartCoroutine(QueryResult());GUI.enabled=true;
            }
            if(resultPreview==null&&snapshot!=null&&snapshot.spectator!=null){
                var watch=snapshot.spectator;var candidates=watch.candidates??new RoomGameplay.SpectatorCandidate[0];
                GUILayout.Label(string.IsNullOrEmpty(watch.target_actor_id)?"未在观战 · 可选角色 "+candidates.Length:"正在有限观战 · 对象 "+(Array.FindIndex(candidates,c=>c.actor_id==watch.target_actor_id)+1),style);
                GUILayout.Label("不显示他人身份、目标、背包和藏匿位置。",style);
                GUI.enabled=connected&&!busy&&!awaitingAction&&candidates.Length>0&&!mapView.Gameplay.frozen;
                GUILayout.BeginHorizontal();if(GUILayout.Button("上一个",button,GUILayout.Height(45)))CycleSpectate(-1);if(GUILayout.Button("下一个 / 开始",button,GUILayout.Height(45)))CycleSpectate(1);GUILayout.EndHorizontal();
                GUI.enabled=connected&&!busy&&!awaitingAction&&!string.IsNullOrEmpty(watch.target_actor_id)&&!mapView.Gameplay.frozen;
                if(GUILayout.Button("停止观战",button,GUILayout.Height(40)))QueueSpectate("");
            }
            if(resultPreview!=null){
                GUILayout.EndScrollView();GUI.enabled=!busy;
                if(GUILayout.Button("返回大厅",button,GUILayout.Height(64))){StopAllCoroutines();StartCoroutine(Leave());}
                GUI.enabled=true;GUILayout.EndArea();return;
            }
            GUILayout.Space(12);GUI.enabled=!busy;
            if(confirmLeave){
                GUILayout.Label("确认放弃本局？角色将立即淘汰并掉落随身物品，不能重连复活。",style);
                if(GUILayout.Button("确认放弃并返回大厅",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Leave());}
                if(GUILayout.Button("继续本局",button,GUILayout.Height(45)))confirmLeave=false;
            }else if(GUILayout.Button("取消 / 离开并返回大厅",button,GUILayout.Height(55))){
                if(snapshot!=null&&snapshot.room.status=="started"&&mapView.Gameplay!=null&&mapView.Gameplay.self.alive&&!mapView.Gameplay.frozen)confirmLeave=true;
                else{StopAllCoroutines();StartCoroutine(Leave());}
            }
            GUI.enabled=true;GUILayout.EndScrollView();
            // Recovery is time-sensitive; keep its action visible without scrolling.
            if(!connected){GUI.enabled=!busy&&!enteringMatch;
                if(GUILayout.Button("重试查询 / 连接",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Enter());}
                GUI.enabled=true;
            }
            GUILayout.EndArea();
        }
        private static Rect ActionRect(Rect rect,float width){return SettingsRuntime.LeftHanded?ControlLayout.Mirror(rect,width):rect;}
        private void CloseSocket(){heldTarget=null;heldSource=0;releaseInteraction=false;connectingMatch=false;socketGeneration++;connected=false;sending=false;queuedAction=null;awaitingAction=false;if(cancellation!=null){cancellation.Cancel();cancellation.Dispose();cancellation=null;}
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(socket!=null){socket.Abort();socket.Dispose();socket=null;}
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            CR_RoomClose();
#endif
            Incoming ignored;while(incoming.TryDequeue(out ignored)){}
        }
        private void OnDestroy(){DisposeMatchingView();if(active!=null)active.Abort();CloseSocket();}
    }
}
