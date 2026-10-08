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
            if(action=="CancelConfirmed"&&!cancelMatchBusy){cancelMatchIntent=true;StopAllCoroutines();active?.Abort();busy=false;enteringMatch=false;StartCoroutine(CancelWaitingMatch());}
            else if(action=="RetryRequested"&&!busy&&!cancelMatchBusy){StopAllCoroutines();enteringMatch=false;StartCoroutine(cancelMatchIntent?CancelWaitingMatch():Enter());}
            else if(action=="LobbyRequested"&&ticket!=null&&TerminalMatch(ticket.status)){owner.TrainingReturn(true);Destroy(gameObject);}
        }
        private static bool TerminalMatch(string status){return status=="cancelled"||status=="expired"||status=="failed"||status=="abandoned"||status=="finished";}
        private IEnumerator CancelWaitingMatch()
        {
            if(ticket==null||cancelMatchBusy)yield break;
            cancelMatchBusy=true;message="正在确认取消结果…";
            long status=0;Envelope response=null;string original=ticket.ticket_id;
            yield return Request("/v1/match/tickets/"+original,"GET",null,(s,r)=>{status=s;response=r;});
            if(status==404){
                yield return Request("/v1/match/current","GET",null,(s,r)=>{status=s;response=r;});
                if(status==200&&response!=null&&(response.data==null||string.IsNullOrEmpty(response.data.ticket_id))){ticket.status="expired";cancelMatchBusy=false;cancelMatchIntent=false;message="服务器确认已无活动匹配，可返回大厅。";yield break;}
                if(status==200&&response?.data!=null&&response.data.ticket_id!=original){cancelMatchBusy=false;cancelMatchIntent=false;yield return Enter();yield break;}
            }
            if(status==200&&response?.data!=null){
                ticket=response.data;
                if(ticket.status=="waiting")yield return Request("/v1/match/tickets/"+original,"DELETE",null,(s,r)=>{status=s;response=r;});
                else if(!TerminalMatch(ticket.status)){cancelMatchBusy=false;cancelMatchIntent=false;yield return Enter();yield break;}
                if(status==200&&response?.data!=null&&TerminalMatch(response.data.status)){ticket=response.data;cancelMatchIntent=false;cancelMatchBusy=false;CloseSocket();owner.TrainingReturn(true);Destroy(gameObject);yield break;}
            }
            cancelMatchBusy=false;
            if(response!=null&&response.code=="MATCH_ALREADY_ASSIGNED"){cancelMatchIntent=false;yield return Enter();yield break;}
            message="取消结果未确认，请重试查询原票据。";
        }
        private void UpdateMatchingView()
        {
            if(enteredWorld||matchingView==null)return;
            if(resultPreview!=null||(snapshot!=null&&snapshot.room.status=="started"&&mapView.State!=null&&mapView.Gameplay!=null)){
                enteredWorld=true;DisposeMatchingView();return;
            }
            if(connectingMatch&&!connected&&!enteringMatch&&Time.realtimeSinceStartup-matchConnectAt>8){CloseSocket();message="房间连接超时，请重试查询原票据。";}
            var scale=matchOverlay.GetComponent<Canvas>().scaleFactor;
            matchingView.SetViewport(Screen.height<540,Screen.width,Screen.height,Vector2.zero,1/Mathf.Max(.01f,scale));
            string action="none",title="正在准备入场";
            if(cancelMatchIntent){title="取消结果待确认";action=cancelMatchBusy?"none":"retry";}
            else if(ticket!=null&&TerminalMatch(ticket.status)){title="匹配已结束";action="return";}
            else if(ticket!=null&&ticket.status=="waiting"&&enteringMatch){title="正在寻找玩家";action="cancel";}
            else if(!enteringMatch&&!connectingMatch&&!connected){title="匹配状态待恢复";action="retry";}
            else if(enteringMatch&&ticket==null)title="正在确认入队";
            else if(connected)title="正在同步场景";
            matchingView.SetTransport(title,message,action);
        }
    }
}
