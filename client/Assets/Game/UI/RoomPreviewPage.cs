using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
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
        [Serializable] private sealed class Appearance {public string base_avatar_id;}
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
        private RoomGameplay.ResultPreview resultPreview;private bool queryingResult;private bool developmentCommitted;private float nextResultPoll;private string settledCoins;
        private Texture2D huntPortrait;private string huntAppearance;
        private bool details;
        private Font font;private UnityWebRequest active;private CancellationTokenSource cancellation;
        private struct Incoming {public int generation;public string text;}
        private int socketGeneration;
        private readonly ConcurrentQueue<Incoming> incoming=new ConcurrentQueue<Incoming>();
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
        private ClientWebSocket socket;
#endif
        public static void Open(TutorialEntryPage owner,string token,string roleName="",string appearance="")
        {
            if(owner.GetComponentInChildren<RoomPreviewPage>(true)!=null||UnityEngine.Object.FindObjectOfType<RoomPreviewPage>()!=null)return;
            var root=new GameObject("Development room connection",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(Image));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=30000;
            root.GetComponent<Image>().color=Color.clear;
            var page=root.AddComponent<RoomPreviewPage>();
            page.mapView=new RoomMapView();page.spectatorMap=new RoomMapView{Spectating=true};page.owner=owner;page.token=token;page.font=Resources.Load<Font>("GameUI/PrototypeChinese");
            owner.BeginChildFlow();page.InitializeCancelRecovery();page.InitializeJoinRecovery();page.matchRoleName=roleName;page.matchAppearance=appearance;page.CreateMatchingView();owner.gameObject.SetActive(false);page.StartCoroutine(page.Enter());
        }
        private IEnumerator Request(string path,string method,string body,Action<long,Envelope> done)
        {
            string url;if(!ServiceEndpoint.TryUrl(path,out url)){done(0,null);yield break;}
            using(var r=new UnityWebRequest(url,method)){
                active=r;r.downloadHandler=new DownloadHandlerBuffer();r.timeout=8;
                if(body!=null){r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));r.SetRequestHeader("Content-Type","application/json");}
                try{
                    yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);
                    yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);
                    Envelope reply=null;try{reply=JsonUtility.FromJson<Envelope>(r.downloadHandler.text);}catch{}
                    if(reply!=null&&(path.StartsWith("/v1/match/operations/")||body!=null&&body.Contains("\"operation_id\""))){try{reply.operation=JsonUtility.FromJson<JoinEnvelope>(r.downloadHandler.text)?.data;}catch{}}
                    done(r.responseCode,reply);
                }finally{if(active==r)active=null;}
            }
        }
        private const string Versions="\"map_id\":\"M001\",\"protocol_version\":\"local-test-v0\",\"content_version\":\"local-bundled-v1\"";
        private IEnumerator Enter(){
            if(!cancelRecoveryReady){message="匹配恢复记录不可读，请检查本机存储后重试。";InitializeCancelRecovery();if(!cancelRecoveryReady)yield break;}
            if(cancelMatchIntent){yield return CancelWaitingMatch();yield break;}
            if(!joinRecoveryReady){InitializeJoinRecovery();if(!joinRecoveryReady){message="入队恢复记录不可读，请检查存储后重试。";yield break;}}
            enteringMatch=true;try{yield return EnterCore();}finally{enteringMatch=false;}
        }
        private bool observedMatch;
        private IEnumerator EnterCore()
        {
            if(resultPreview!=null&&ticket!=null){yield return QueryResult();yield break;}
            if(busy)yield break;busy=true;CloseSocket();ticket=null;snapshot=null;mapView.State=null;mapView.Gameplay=null;readySent=false;
            long status=0;Envelope reply=null;
            if(joinRecord!=null){yield return ResolveJoin(value=>ticket=value);busy=false;if(ticket==null)yield break;}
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
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            socket=new ClientWebSocket();_ = Receive(socket,uri.Uri,ticket.room_ticket,cancellation.Token,socketGeneration);
#else
            message="当前平台房间传输尚未接入。";
#endif
        }
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
        private async Task Receive(ClientWebSocket client,Uri uri,string grant,CancellationToken cancel,int generation)
        {
            try{
                await client.ConnectAsync(uri,cancel);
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
            }catch{if(!cancel.IsCancellationRequested)incoming.Enqueue(new Incoming{generation=generation,text="disconnected"});}
        }
#endif
        private void Update()
        {
            if(resultPreview!=null&&!developmentCommitted&&!queryingResult&&Time.realtimeSinceStartup>=nextResultPoll){nextResultPoll=Time.realtimeSinceStartup+3;StartCoroutine(QueryResult());}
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
                    foreach(var ev in next.gameplay.events??new RoomGameplay.Event[0])if(ev.seq>lastEvent){lastEvent=ev.seq;var notice=RoomGameplay.Notice(ev.type);if(notice!=null)actionMessage=notice;}
                }
                snapshot=next;
                mapView.Appearances.Clear();spectatorMap.Appearances.Clear();mapView.Bots.Clear();spectatorMap.Bots.Clear();
                foreach(var seat in next.room.seats??new Seat[0])if(!string.IsNullOrEmpty(seat.actorId)&&seat.appearance!=null){if(seat.isBot){mapView.Bots.Add(seat.actorId);spectatorMap.Bots.Add(seat.actorId);}
                    mapView.Appearances[seat.actorId]=seat.appearance.base_avatar_id;spectatorMap.Appearances[seat.actorId]=seat.appearance.base_avatar_id;}
                var watch=next.spectator;
                if(watch!=null&&watch.motion!=null&&watch.motion.self!=null&&watch.world!=null&&watch.world.target!=null&&watch.motion.self.actor_id==watch.target_actor_id){
                    var world=watch.world;spectatorMap.State=watch.motion;
                    spectatorMap.Gameplay=new RoomGameplay.State{boss_phase=world.boss_phase,decorative_doors=world.decorative_doors,self=new RoomGameplay.Self{health=world.target.health,alive=world.target.alive,stone_remaining_ms=world.target.stone?1:0,pending_attack=world.target.pending_attack},visible=world.visible,items=world.items,nodes=world.nodes,npcs=world.npcs,submit_points=world.submit_points,public_progress=world.public_progress,rule_id=world.rule_id,closed_hides=world.closed_hides,frozen=world.frozen};
                }else{spectatorMap.State=null;spectatorMap.Gameplay=null;}connected=true;received=Time.realtimeSinceStartup;
                message=next.room.status=="finished"?"服务端300秒已冻结，请查看下方权威结算结果。":"房间已连接，状态："+next.room.status;
                if(next.room.status=="loading"&&!readySent){readySent=true;StartCoroutine(Ready());}
            }
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            if(connected&&!sending&&queuedAction!=null){var command=queuedAction;queuedAction=null;_ = SendAction(command,socketGeneration);}
            if(connected&&snapshot!=null&&snapshot.room.status=="started"&&mapView.State!=null&&mapView.Gameplay!=null&&mapView.Gameplay.self.alive&&!sending&&Time.realtimeSinceStartup>=nextInput){
                nextInput=Time.realtimeSinceStartup+.05f;var direction=mapView.Direction(Application.isFocused&&!details&&!confirmLeave);if(direction.sqrMagnitude>.01f)aim=direction.normalized;mapView.Aim=aim;_ = SendMove(direction,socketGeneration);
            }
#endif
            if(Application.isFocused&&connected&&!details&&!confirmLeave){if(Input.GetKeyDown(KeyCode.E))QueueInteract();if(Input.GetKeyDown(KeyCode.Space))QueueAttack();}
            if(connected&&Time.realtimeSinceStartup-received>5){CloseSocket();message="5秒未收到服务器快照，已停止显示推进。请重试连接。";}
        }
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
        [Serializable] private sealed class MoveInput {public string type="move";public long seq;public float x,y;}
        private async Task SendMove(Vector2 direction,int generation){
            sending=true;
            try{var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new MoveInput{seq=++inputSeq,x=direction.x,y=direction.y}));
                await socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,cancellation.Token);
            }catch{incoming.Enqueue(new Incoming{generation=generation,text="disconnected"});}
            finally{if(generation==socketGeneration)sending=false;}
        }
#endif
        private bool CanAct(){return connected&&!busy&&!awaitingAction&&queuedAction==null&&mapView.Gameplay!=null&&mapView.Gameplay.self!=null&&mapView.Gameplay.self.alive&&!mapView.Gameplay.frozen;}
        [Serializable] private sealed class SpectateInput {public string type="spectate",target_actor_id;}
        private void QueueSpectate(string target){
            if(!connected||busy||awaitingAction||queuedAction!=null||mapView.Gameplay==null||mapView.Gameplay.self.alive||mapView.Gameplay.frozen)return;
            queuedAction=JsonUtility.ToJson(new SpectateInput{target_actor_id=target});awaitingAction=true;
        }
        private void CycleSpectate(int direction){
            var watch=snapshot==null?null:snapshot.spectator;var options=watch==null?null:watch.candidates;if(options==null||options.Length==0)return;
            int index=Array.FindIndex(options,c=>c.actor_id==watch.target_actor_id);QueueSpectate(options[index<0?0:(index+direction+options.Length)%options.Length].actor_id);
        }
        private void QueueInteract(){
            if(!CanAct())return;var self=mapView.Gameplay.self;
            bool cancel=self.hide_state!="none"||self.interaction_remaining_ms>0;string target=cancel?(string.IsNullOrEmpty(self.hide_id)?self.interaction_target:self.hide_id):self.context==null?null:self.context.id;if(string.IsNullOrEmpty(target))return;
            queuedAction=JsonUtility.ToJson(new InteractAction{seq=++actionSeq,payload=new InteractPayload{target_id=target,phase=cancel?"cancel":"begin"}});awaitingAction=true;
        }
        private void QueueDrop(string id){
            if(!CanAct())return;
            queuedAction=JsonUtility.ToJson(new DropAction{seq=++actionSeq,payload=new DropPayload{instance_id=id}});awaitingAction=true;
        }
        private void QueueAttack(){
            if(!CanAct())return;var self=mapView.Gameplay.self;if(self.role!="pursuer")return;
            queuedAction=JsonUtility.ToJson(new AttackAction{seq=++actionSeq,payload=new AttackPayload{role_epoch=self.role_epoch,aim_x=aim.x*1000,aim_y=aim.y*1000}});awaitingAction=true;
        }
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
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
        [Serializable] private sealed class SettledResult {public string match_id,digest,collection_coin_delta;}
        [Serializable] private sealed class ResultStatus {public string state,phase,scope;public RoomGameplay.ResultPreview preview;public SettledResult result;}
        [Serializable] private sealed class ResultEnvelope {public ResultStatus data;public string code;}
        private IEnumerator QueryResult(){
            if(queryingResult||ticket==null||string.IsNullOrEmpty(ticket.match_id))yield break;
            string url;if(!ServiceEndpoint.TryUrl("/v1/matches/"+ticket.match_id+"/result",out url))yield break;queryingResult=true;
            using(var r=UnityWebRequest.Get(url)){r.timeout=8;try{
                yield return DevelopmentSession.Ready(token);DevelopmentSession.Authorize(r,token);yield return r.SendWebRequest();DevelopmentSession.Observe(r,token);
                ResultEnvelope reply=null;try{reply=JsonUtility.FromJson<ResultEnvelope>(r.downloadHandler.text);}catch{}
                if(r.responseCode==200&&reply!=null&&reply.data!=null){resultPreview=reply.data.preview!=null&&!string.IsNullOrEmpty(reply.data.preview.digest)&&reply.data.preview.match_id==ticket.match_id?reply.data.preview:null;developmentCommitted=resultPreview!=null&&reply.data.state=="committed"&&reply.data.scope=="development"&&reply.data.result!=null&&reply.data.result.match_id==ticket.match_id&&reply.data.result.digest==resultPreview.digest;settledCoins=developmentCommitted?reply.data.result.collection_coin_delta:null;message=resultPreview==null?"对局尚未结束。":developmentCommitted?"开发对局结算完成，测试奖励已到账。":"结算处理中，奖励尚未到账。";}
                else message="结果暂不可用，可重试查询；不会本地补算奖励。";
            }finally{queryingResult=false;}}
        }
        private IEnumerator Leave()
        {
            if(busy)yield break;busy=true;long status=200;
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
            if(status!=200&&status!=404){message="退出结果未确认，请重试。";yield break;}
            CloseSocket();owner.TrainingReturn(true);Destroy(gameObject);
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
            float scale=Mathf.Max(1,Mathf.Min(Screen.width/1280f,Screen.height/720f));
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
            try{DrawPage(Screen.width/scale,Screen.height/scale);}finally{GUI.matrix=matrix;}
        }
        private void DrawPage(float viewWidth,float viewHeight)
        {
            var oldColor=GUI.color;GUI.color=new Color(.035f,.06f,.1f);GUI.DrawTexture(new Rect(0,0,viewWidth,viewHeight),Texture2D.whiteTexture);GUI.color=oldColor;
            int size=Mathf.RoundToInt(Mathf.Clamp(viewHeight/30,14,22));
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true};
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=size,wordWrap=true};
            bool showMap=mapView!=null&&mapView.State!=null;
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
            scroll=GUILayout.BeginScrollView(scroll);GUILayout.Label("对局与有限观战联调",style);GUILayout.Space(12);
            if(details&&GUILayout.Button("收起详情，返回对局",button,GUILayout.Height(44)))details=false;
            GUILayout.Label("开发对局 · 测试账本\nBoss临时外观 · 正式结算待接。",style);
            GUILayout.Space(18);GUILayout.Label(message,style);
            if(snapshot!=null){int humans=0,bots=0;foreach(var seat in snapshot.room.seats??new Seat[0]){if(seat.isBot)bots++;else humans++;}
                GUILayout.Label("真人 "+humans+" / 机器人席位 "+bots,style);
                if(snapshot.timeline!=null)GUILayout.Label("服务器剩余 "+Mathf.CeilToInt(snapshot.timeline.remaining_ms/1000)+" 秒 · "+snapshot.timeline.phase,style);
            }
            if(mapView!=null&&mapView.Gameplay!=null&&mapView.Gameplay.self!=null){
                var game=mapView.Gameplay;var self=game.self;
                GUILayout.Label("生命 "+self.health+" / 3 · "+(self.alive?(self.role=="pursuer"?"追击者":"求生者"):"已淘汰"),style);
                GUILayout.Label(RoomGameplay.ObjectiveText(self.objective),style);
                if(self.objective!=null&&self.objective.type=="O001"){
                    var targetObjective=self.objective;
                    if(huntAppearance!=targetObjective.target_appearance){huntAppearance=targetObjective.target_appearance;huntPortrait=string.IsNullOrEmpty(huntAppearance)?null:Resources.Load<Texture2D>("UI04/portrait_"+(huntAppearance.Contains("female")?"female":"male"));}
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
                GUI.enabled=CanAct()&&self.stone_remaining_ms<=0;
                string target=self.hide_state!="none"?"离开 / 取消藏匿":self.interaction_remaining_ms>0?"取消交互":self.context==null||string.IsNullOrEmpty(self.context.id)?"靠近可交互目标":RoomGameplay.Target(self.context.kind);
                if(GUILayout.Button(target,button,GUILayout.Height(48)))QueueInteract();
                if(self.role=="pursuer"){
                    GUI.enabled=CanAct()&&self.stone_remaining_ms<=0&&self.hide_state=="none"&&!self.pending_attack&&self.cooldown_remaining_ms<=0&&snapshot.timeline!=null&&(300000-snapshot.timeline.remaining_ms)/50>=self.attack_enabled_tick;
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
                GUILayout.Label(developmentCommitted?"开发结算完成 · 测试奖励已到账":"结算处理中 · 奖励未到账",style);
                GUILayout.Label(developmentCommitted?"本局测试收藏币："+settledCoins:"待事务处理收藏币："+resultPreview.proposed_collection_coin_delta,style);
            }
            if(ticket!=null&&!string.IsNullOrEmpty(ticket.match_id)&&(resultPreview!=null||ticket.status=="finished"||(mapView.Gameplay!=null&&mapView.Gameplay.frozen))){
                GUI.enabled=!queryingResult&&!busy;if(GUILayout.Button("重新查询权威结果",button,GUILayout.Height(42)))StartCoroutine(QueryResult());GUI.enabled=true;
            }
            if(snapshot!=null&&snapshot.spectator!=null){
                var watch=snapshot.spectator;var candidates=watch.candidates??new RoomGameplay.SpectatorCandidate[0];
                GUILayout.Label(string.IsNullOrEmpty(watch.target_actor_id)?"未在观战 · 可选角色 "+candidates.Length:"正在有限观战 · 对象 "+(Array.FindIndex(candidates,c=>c.actor_id==watch.target_actor_id)+1),style);
                GUILayout.Label("不显示他人身份、目标、背包和藏匿位置。",style);
                GUI.enabled=connected&&!busy&&!awaitingAction&&candidates.Length>0&&!mapView.Gameplay.frozen;
                GUILayout.BeginHorizontal();if(GUILayout.Button("上一个",button,GUILayout.Height(45)))CycleSpectate(-1);if(GUILayout.Button("下一个 / 开始",button,GUILayout.Height(45)))CycleSpectate(1);GUILayout.EndHorizontal();
                GUI.enabled=connected&&!busy&&!awaitingAction&&!string.IsNullOrEmpty(watch.target_actor_id)&&!mapView.Gameplay.frozen;
                if(GUILayout.Button("停止观战",button,GUILayout.Height(40)))QueueSpectate("");
            }
            GUILayout.Space(12);GUI.enabled=!busy;
            if(!connected&&GUILayout.Button("重试查询 / 连接",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Enter());}
            if(confirmLeave){
                GUILayout.Label("确认放弃本局？角色将立即淘汰并掉落随身物品，不能重连复活。",style);
                if(GUILayout.Button("确认放弃并返回大厅",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Leave());}
                if(GUILayout.Button("继续本局",button,GUILayout.Height(45)))confirmLeave=false;
            }else if(GUILayout.Button("取消 / 离开并返回大厅",button,GUILayout.Height(55))){
                if(snapshot!=null&&snapshot.room.status=="started"&&mapView.Gameplay!=null&&mapView.Gameplay.self.alive&&!mapView.Gameplay.frozen)confirmLeave=true;
                else{StopAllCoroutines();StartCoroutine(Leave());}
            }
            GUI.enabled=true;GUILayout.EndScrollView();GUILayout.EndArea();
        }
        private static Rect ActionRect(Rect rect,float width){return SettingsRuntime.LeftHanded?ControlLayout.Mirror(rect,width):rect;}
        private void DrawHud(float width,float viewHeight,GUIStyle label,GUIStyle button,bool observing)
        {
            if(width<180||mapView.Gameplay==null||mapView.Gameplay.self==null)return;
            var self=mapView.Gameplay.self;
            GUI.Box(new Rect(8,8,width-16,64),GUIContent.none);
            GUI.Label(new Rect(20,14,Mathf.Max(90,width-190),28),observing?"已淘汰 · 有限观战":self.role=="pursuer"?"追击者":"求生者",label);
            for(int i=0;i<3;i++){var heart=mapView.Art(i<self.health?"health_full":"health_empty");if(heart)GUI.DrawTexture(new Rect(20+i*26,43,22,22),heart,ScaleMode.ScaleToFit);}
            int seconds=snapshot!=null&&snapshot.timeline!=null?Mathf.Max(0,Mathf.CeilToInt(snapshot.timeline.remaining_ms/1000)):0;
            GUI.Label(new Rect(width-178,14,85,30),(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),label);
            if(GUI.Button(new Rect(width-92,17,72,44),details?"收起":"详情",button))details=!details;
            if(observing||mapView.FullMap)return;
            bool compact=viewHeight<500;
            float cardWidth=Mathf.Min(compact?300:360,width-24),cardY=compact?118:140,cardHeight=compact?64:100;
            GUI.Box(new Rect(12,cardY,cardWidth,cardHeight),GUIContent.none);
            GUI.Label(new Rect(24,cardY+6,cardWidth-24,cardHeight-8),RoomGameplay.ObjectiveText(self.objective)+"\n记忆 "+self.memory+" · 公共进度 "+mapView.Gameplay.public_progress+" / 100",label);
            string status=!connected?"连接中断，操作已暂停":mapView.Gameplay.frozen?"对局结束，等待权威结算":self.stone_remaining_ms>0?"石化 "+(self.stone_remaining_ms/1000).ToString("0.0")+" 秒":self.hide_state=="hidden"?"正在藏匿":self.pending_attack?"攻击前摇":self.interaction_remaining_ms>0?"交互中 "+(self.interaction_remaining_ms/1000).ToString("0.0")+" 秒":actionMessage;
            if(mapView.Gameplay.warning!=null&&mapView.Gameplay.warning.effective_tick>0)status+=" · 身份即将轮换";
            var statusRect=new Rect(150,viewHeight-(compact?116:142),Mathf.Max(20,width-166),compact?32:56);if(SettingsRuntime.LeftHanded)statusRect=ControlLayout.Mirror(statusRect,width);var statusColor=GUI.color;GUI.color=new Color(.03f,.07f,.12f,.85f);GUI.DrawTexture(statusRect,Texture2D.whiteTexture);GUI.color=statusColor;
            GUI.Label(statusRect,status,label);
            bool wasEnabled=GUI.enabled;
            GUI.enabled=CanAct()&&self.stone_remaining_ms<=0;
            string target=self.hide_state!="none"?"离开藏匿":self.interaction_remaining_ms>0?"取消交互":self.context==null||string.IsNullOrEmpty(self.context.id)?"靠近目标交互":RoomGameplay.Target(self.context.kind);
            float actionWidth=Mathf.Min(200,(width-160)/2);
            if(GUI.Button(ActionRect(new Rect(width-actionWidth-14,viewHeight-80,actionWidth,62),width),target,button))QueueInteract();
            GUI.enabled=CanAct()&&self.role=="pursuer"&&self.stone_remaining_ms<=0&&self.hide_state=="none"&&!self.pending_attack&&self.cooldown_remaining_ms<=0&&snapshot.timeline!=null&&(300000-snapshot.timeline.remaining_ms)/50>=self.attack_enabled_tick;
            if(GUI.Button(ActionRect(new Rect(width-actionWidth*2-24,viewHeight-80,actionWidth,62),width),self.role!="pursuer"?"求生者不可攻击":self.cooldown_remaining_ms>0?"冷却 "+(self.cooldown_remaining_ms/1000).ToString("0.0"):"攻击 · 空格",button))QueueAttack();
            GUI.enabled=wasEnabled;
        }
        private void CloseSocket(){connectingMatch=false;socketGeneration++;connected=false;sending=false;queuedAction=null;awaitingAction=false;if(cancellation!=null){cancellation.Cancel();cancellation.Dispose();cancellation=null;}
#if UNITY_EDITOR || (UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && CR_DESKTOP_LOCAL_TEST)
            if(socket!=null){socket.Abort();socket.Dispose();socket=null;}
#endif
            Incoming ignored;while(incoming.TryDequeue(out ignored)){}
        }
        private void OnDestroy(){DisposeMatchingView();if(active!=null)active.Abort();CloseSocket();}
    }
}
