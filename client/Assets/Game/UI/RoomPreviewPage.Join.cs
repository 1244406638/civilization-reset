using System;
using System.Collections;
using UnityEngine;
namespace CivilizationReset {
 public sealed partial class RoomPreviewPage {
  [Serializable] private sealed class JoinReceipt {public string operation_id,state,code;public Ticket ticket;public int retry_after_ms;}
  [Serializable] private sealed class JoinEnvelope {public JoinReceipt data;}
  private MatchJoinJournal joinJournal;private MatchJoinJournal.Record joinRecord;private bool joinRecoveryReady;
  private void InitializeJoinRecovery(){joinRecoveryReady=false;var scope=owner.MatchRecoveryScope;if(string.IsNullOrEmpty(scope))return;joinJournal=new MatchJoinJournal(Application.persistentDataPath,scope);joinRecoveryReady=joinJournal.Read(out joinRecord);}
  private bool ClearJoin(){if(joinJournal==null||!joinJournal.Clear()){message="入队记录清理失败，请检查存储后重试。";return false;}joinRecord=null;return true;}
  private IEnumerator ResolveJoin(Action<Ticket> done){
   float until=Time.realtimeSinceStartup+30;int sends=0;
   while(Time.realtimeSinceStartup<until){
    long status=0;Envelope reply=null;string id=joinRecord.payload.operation_id;
    yield return Request("/v1/match/operations/"+id,"GET",null,(s,r)=>{status=s;reply=r;});
    var receipt=reply?.operation;
    if(status!=200||receipt==null||receipt.operation_id!=id){message="入队回执尚未确认，请重试原操作；服务须支持操作查询。";yield break;}
    if(receipt.state=="not_received"){
     if(sends++>=3){message="原入队请求尚未确认，请手动重试。";yield break;}
     yield return Request("/v1/match/tickets","POST",JsonUtility.ToJson(joinRecord.payload),(s,r)=>{status=s;reply=r;});
     receipt=reply?.operation;
     if(status!=200||receipt==null||receipt.operation_id!=id){message="入队响应未确认，请重试查询原操作。";yield break;}
    }
    if(receipt.state=="committed"&&receipt.ticket!=null&&!string.IsNullOrEmpty(receipt.ticket.ticket_id)){done(receipt.ticket);yield break;}
    if(receipt.state=="rejected"){message="原入队操作已拒绝："+receipt.code+"。请返回大厅。";done(new Ticket{status="failed"});yield break;}
    if(receipt.state!="pending"){message="入队回执格式不兼容，已停止。";yield break;}
    message="正在查询原入队操作…";yield return new WaitForSecondsRealtime(Mathf.Clamp(receipt.retry_after_ms/1000f,2,10));
   }
   message="30秒内未确认入队，请手动重试原操作。";
  }
 }
}
