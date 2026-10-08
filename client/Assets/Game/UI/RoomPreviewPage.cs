using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_EDITOR
using System.Net.WebSockets;
#endif

namespace CivilizationReset
{
    // Explicit editor room integration, not a playable map or a client-authoritative match.
    public sealed class RoomPreviewPage : MonoBehaviour
    {
        [Serializable] private sealed class Ticket { public string ticket_id,status,match_id,room_ticket,room_endpoint; }
        [Serializable] private sealed class Envelope { public Ticket data;public string code; }
        [Serializable] private sealed class Seat {public string actorId;public bool isBot;}
        [Serializable] private sealed class Room {public string id,status;public Seat[] seats;}
        [Serializable] private sealed class Timeline {public float remaining_ms;public string phase;}
        [Serializable] private sealed class Snapshot {public string type;public Room room;public Timeline timeline;}
        private TutorialEntryPage owner;private string token,message="正在查询匹配…";private Ticket ticket;
        private Snapshot snapshot;private bool busy,connected,readySent;private float received;
        private Font font;private UnityWebRequest active;private CancellationTokenSource cancellation;
        private struct Incoming {public int generation;public string text;}
        private int socketGeneration;
        private readonly ConcurrentQueue<Incoming> incoming=new ConcurrentQueue<Incoming>();
#if UNITY_EDITOR
        private ClientWebSocket socket;
#endif
        public static void Open(TutorialEntryPage owner,string token)
        {
            var page=new GameObject("Development room connection").AddComponent<RoomPreviewPage>();
            page.owner=owner;page.token=token;page.font=Resources.Load<Font>("GameUI/PrototypeChinese");
            owner.gameObject.SetActive(false);page.StartCoroutine(page.Enter());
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
                    done(r.responseCode,reply);
                }finally{if(active==r)active=null;}
            }
        }
        private const string Versions="\"map_id\":\"M001\",\"protocol_version\":\"local-test-v0\",\"content_version\":\"local-bundled-v1\"";
        private IEnumerator Enter()
        {
            if(busy)yield break;busy=true;CloseSocket();ticket=null;snapshot=null;readySent=false;
            long status=0;Envelope reply=null;
            yield return Request("/v1/match/current","GET",null,(s,r)=>{status=s;reply=r;});
            if(status==200&&reply!=null&&(reply.data==null||string.IsNullOrEmpty(reply.data.ticket_id)))
                yield return Request("/v1/match/tickets","POST","{"+Versions+"}",(s,r)=>{status=s;reply=r;});
            busy=false;
            if(status!=200||reply==null||reply.data==null){message="匹配查询失败："+(reply==null?"连接不可用":reply.code)+"。可重试查询原申请。";yield break;}
            ticket=reply.data;
            while(ticket.status=="waiting"){
                message="正在收集匹配玩家（服务端5秒窗口）…";yield return new WaitForSecondsRealtime(.5f);
                if(busy)yield break;
                yield return Request("/v1/match/tickets/"+ticket.ticket_id,"GET",null,(s,r)=>{status=s;reply=r;});
                if(status!=200||reply==null||reply.data==null){message="匹配状态未知，请重试查询。";yield break;}
                ticket=reply.data;
            }
            if(ticket.status=="abandoned"||ticket.status=="finished"||ticket.status=="expired"||ticket.status=="cancelled"){
                message="房间状态："+ticket.status+"。可返回大厅。";yield break;
            }
            string endpoint;
            if(ticket.room_endpoint!="/room"||string.IsNullOrEmpty(ticket.room_ticket)||!ServiceEndpoint.TryUrl("/room",out endpoint)){
                message="房间连接资料不完整，请重试查询。";yield break;
            }
            var uri=new UriBuilder(endpoint);uri.Scheme=uri.Scheme=="https"?"wss":"ws";
            message="正在建立房间连接…";cancellation=new CancellationTokenSource();
#if UNITY_EDITOR
            socket=new ClientWebSocket();_ = Receive(socket,uri.Uri,ticket.room_ticket,cancellation.Token,socketGeneration);
#else
            message="当前平台房间传输尚未接入。";
#endif
        }
#if UNITY_EDITOR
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
            Incoming receivedMessage;while(incoming.TryDequeue(out receivedMessage)){
                if(receivedMessage.generation!=socketGeneration)continue;string raw=receivedMessage.text;
                if(raw=="disconnected"){connected=false;message="房间连接已断开，显示已停止。重试连接将查询原席位。";continue;}
                Snapshot next=null;try{next=JsonUtility.FromJson<Snapshot>(raw);}catch{}
                if(next==null||next.type!="snapshot"||next.room==null||ticket==null||next.room.id!=ticket.match_id){CloseSocket();message="房间数据校验失败。";return;}
                snapshot=next;connected=true;received=Time.realtimeSinceStartup;
                message=next.room.status=="finished"?"服务端300秒已冻结；本轮联调无胜负、奖励结算。":"房间已连接，状态："+next.room.status;
                if(next.room.status=="loading"&&!readySent){readySent=true;StartCoroutine(Ready());}
            }
            if(connected&&Time.realtimeSinceStartup-received>5){CloseSocket();message="5秒未收到服务器快照，已停止显示推进。请重试连接。";}
        }
        private IEnumerator Ready()
        {
            yield return Request("/v1/matches/"+ticket.match_id+"/ready","POST","{"+Versions+",\"rules_version\":\"fd1-baseline-1\"}",(status,reply)=>{
                if(status!=200){CloseSocket();message="就绪失败："+(reply==null?"连接不可用":reply.code)+"。请重新查询。";}
            });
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
                    yield return Request("/v1/matches/"+ticket.match_id+"/leave","POST","{\"reason\":\"editor_exit\"}",(s,r)=>status=s);
            }
            busy=false;
            if(status!=200&&status!=404){message="退出结果未确认，请重试。";yield break;}
            CloseSocket();owner.TrainingReturn(true);Destroy(gameObject);
        }
        private void OnGUI()
        {
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=22,wordWrap=true};
            var button=new GUIStyle(GUI.skin.button){font=font,fontSize=22};
            float width=Mathf.Min(800,Screen.width-40);GUILayout.BeginArea(new Rect((Screen.width-width)/2,40,width,Screen.height-80),GUI.skin.box);
            GUILayout.Label("FD09 房间联调（不计奖励）",style);GUILayout.Space(12);
            GUILayout.Label("此入口验证匹配、连接与服务端时间轴。地图、战斗、机器人行为和结算仍待接入。",style);
            GUILayout.Space(18);GUILayout.Label(message,style);
            if(snapshot!=null){int humans=0,bots=0;foreach(var seat in snapshot.room.seats??new Seat[0]){if(seat.isBot)bots++;else humans++;}
                GUILayout.Label("真人 "+humans+" / 机器人席位 "+bots,style);
                if(snapshot.timeline!=null)GUILayout.Label("服务器剩余 "+Mathf.CeilToInt(snapshot.timeline.remaining_ms/1000)+" 秒 · "+snapshot.timeline.phase,style);
            }
            GUILayout.Space(20);GUI.enabled=!busy;
            if(!connected&&GUILayout.Button("重试查询 / 连接",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Enter());}
            if(GUILayout.Button("取消 / 离开并返回大厅",button,GUILayout.Height(55))){StopAllCoroutines();StartCoroutine(Leave());}
            GUI.enabled=true;GUILayout.EndArea();
        }
        private void CloseSocket(){socketGeneration++;connected=false;if(cancellation!=null){cancellation.Cancel();cancellation.Dispose();cancellation=null;}
#if UNITY_EDITOR
            if(socket!=null){socket.Abort();socket.Dispose();socket=null;}
#endif
            Incoming ignored;while(incoming.TryDequeue(out ignored)){}
        }
        private void OnDestroy(){if(active!=null)active.Abort();CloseSocket();}
    }
}
