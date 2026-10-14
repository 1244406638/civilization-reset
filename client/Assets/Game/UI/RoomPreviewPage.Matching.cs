using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationReset
{
    public sealed partial class RoomPreviewPage
    {
        private MatchView matchingView;
        private GameObject matchOverlay;
        private string matchRoleName,matchAppearance;
        private bool enteringMatch,connectingMatch,enteredWorld,cancelMatchIntent,cancelMatchBusy;
        private float matchConnectAt;
        private MatchCancelJournal cancelJournal;
        private bool cancelRecoveryReady;
        private void InitializeCancelRecovery()
        {
            cancelRecoveryReady=false;
            var scope=owner.MatchRecoveryScope;if(string.IsNullOrEmpty(scope))return;
            cancelJournal=new MatchCancelJournal(Application.persistentDataPath,scope);
            string original;if(!cancelJournal.Read(out original))return;
            cancelRecoveryReady=true;cancelMatchIntent=original!=null;
            if(original!=null){observedMatch=true;ticket=new Ticket{ticket_id=original,status="waiting"};}
        }
        private bool ConfirmCancelResolved()
        {
            if(cancelJournal==null||!cancelJournal.Clear()){message="取消结果已确认，但恢复记录清理失败，请重试。";return false;}
            if(!ClearJoin())return false;cancelMatchIntent=false;return true;
        }
        private void CreateMatchingView()
        {
            matchOverlay=new GameObject("UI07 actual matching",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=matchOverlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31000;
            var scaler=matchOverlay.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            matchingView=new MatchView(matchOverlay.transform,matchRoleName,matchAppearance,MatchingEvent);
            matchingView.SetTransport("正在查询匹配","先恢复已有票据，再确认是否入队。","none");
        }
        private void DisposeMatchingView(){matchingView?.Dispose();matchingView=null;if(matchOverlay)Destroy(matchOverlay);matchOverlay=null;}
        private void MatchingEvent(string action)
        {
            if(action=="CancelConfirmed"&&!cancelMatchBusy){
                if(ticket==null)return;
                cancelMatchIntent=true;StopAllCoroutines();active?.Abort();busy=false;enteringMatch=false;StartCoroutine(CancelWaitingMatch());}
            else if(action=="RetryRequested"&&!busy&&!cancelMatchBusy){StopAllCoroutines();enteringMatch=false;StartCoroutine(cancelMatchIntent?CancelWaitingMatch():Enter());}
            else if(action=="LobbyRequested"&&ticket!=null&&TerminalMatch(ticket.status)){if(!ClearJoin())return;if(!CivilizationReset.Content.ContentRuntime.Instance.ReleaseMatch(owner.MatchRecoveryScope)){message="资源解锁失败，请重试。";return;}owner.TrainingReturn(true);Destroy(gameObject);}
        }
        private static bool TerminalMatch(string status){return status=="inactive"||status=="cancelled"||status=="expired"||status=="failed"||status=="abandoned"||status=="finished";}
        private IEnumerator CancelWaitingMatch()
        {
            if(ticket==null||cancelMatchBusy)yield break;
            if(cancelJournal==null||!cancelJournal.Save(ticket.ticket_id)){message="无法保存取消记录，尚未发送取消，请检查存储后重试。";yield break;}
            cancelMatchBusy=true;message="正在确认取消结果…";
            long status=0;Envelope response=null;string original=ticket.ticket_id;
            yield return Request("/v1/match/tickets/"+original,"GET",null,(s,r)=>{status=s;response=r;});
            if(status==404){
                yield return Request("/v1/match/current","GET",null,(s,r)=>{status=s;response=r;});
                if(status==200&&response!=null&&(response.data==null||string.IsNullOrEmpty(response.data.ticket_id))){ticket.status="expired";cancelMatchBusy=false;if(ConfirmCancelResolved())message="服务器确认已无活动匹配，可返回大厅。";yield break;}
                if(status==200&&response?.data!=null&&response.data.ticket_id!=original){cancelMatchBusy=false;if(ConfirmCancelResolved())yield return Enter();yield break;}
            }
            if(status==200&&response?.data!=null){
                ticket=response.data;
                if(ticket.status=="waiting")yield return Request("/v1/match/tickets/"+original,"DELETE",null,(s,r)=>{status=s;response=r;});
                else if(!TerminalMatch(ticket.status)){cancelMatchBusy=false;if(ConfirmCancelResolved())yield return Enter();yield break;}
                if(status==200&&response?.data!=null&&TerminalMatch(response.data.status)){ticket=response.data;cancelMatchBusy=false;if(!ConfirmCancelResolved())yield break;CloseSocket();if(!CivilizationReset.Content.ContentRuntime.Instance.ReleaseMatch(owner.MatchRecoveryScope)){message="资源解锁失败，请重试。";yield break;}owner.TrainingReturn(true);Destroy(gameObject);yield break;}
            }
            cancelMatchBusy=false;
            if(response!=null&&response.code=="MATCH_ALREADY_ASSIGNED"){if(ConfirmCancelResolved())yield return Enter();yield break;}
            message="取消结果未确认，请重试查询原票据。";
        }
        private void UpdateMatchingView()
        {
            if(enteredWorld||matchingView==null)return;
            if(resultPreview!=null||(snapshot!=null&&snapshot.room.status=="started"&&mapView.State!=null&&mapView.Gameplay!=null)){
                if(!ClearJoin())return;enteredWorld=true;DisposeMatchingView();return;
            }
            if(connectingMatch&&!connected&&!enteringMatch&&Time.realtimeSinceStartup-matchConnectAt>8){CloseSocket();message="房间连接超时，请重试查询原票据。";}
            var scale=matchOverlay.GetComponent<Canvas>().scaleFactor;
            var safe=Screen.safeArea;float density=MobileLayout.Density;
            matchingView.SetViewport(safe.height/density<540,safe.width/density,safe.height/density,new Vector2(safe.x, -(Screen.height-safe.yMax))/Mathf.Max(.01f,scale),density/Mathf.Max(.01f,scale));
            if(ticket?.queue!=null){var q=ticket.queue;matchingView.Apply(new MatchSeats(ticket.ticket_id,q.candidate_id,q.revision,q.phase,q.capacity,q.human_slots,q.bot_slots,q.can_cancel));}
            matchingView.SetStage(connected?"syncing":connectingMatch?"loading":ticket!=null&&ticket.status=="assigned"?"locked":null);
            string action="none",title="正在准备入场";
            if(cancelMatchIntent){title="取消结果待确认";action=cancelMatchBusy?"none":"retry";}
            else if(ticket!=null&&TerminalMatch(ticket.status)){title="匹配已结束";action="return";}
            else if(ticket!=null&&ticket.status=="waiting"&&enteringMatch){title="正在寻找玩家";action="cancel";}
            else if(!enteringMatch&&!connectingMatch&&!connected){title="匹配状态待恢复";action="retry";}
            else if(enteringMatch&&ticket==null)title="正在确认入队";
            else if(connected)title="等待场景同步";
            else if(connectingMatch)title="加载副本";
            else if(ticket!=null&&ticket.status=="assigned")title="阵容已锁定";
            matchingView.SetTransport(title,message,action);
        }
    }
}
