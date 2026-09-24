/** 建议业务适配接口；未绑定后端URL/SDK。UI07唯一持有票据，凭据仅在业务层。 */
export type ISODate=string;
export type Scope={account_scope:string;server_id:string;role_id:string;page_instance_id:string;request_id:string};
export type MatchEntry={entry_handle:string;navigation_id:string;expires_at:ISODate};
export type MatchSource={event:'MatchFlowRequested';entry:MatchEntry}|{event:'ExistingQueueRequested';ticket_id:string};
export type Allocation={allocation_id:string;match_id:string;roster_revision:number;manifest_id:string;rules_version:string;entry_open_at:ISODate;entry_deadline_at:ISODate;allow_abandon:boolean};
export type QueueSnapshot={ticket_id:string;revision:number;phase:'queued'|'filling'|'allocated'|'cancelled'|'expired'|'rejected'|'abandoned';candidate_id:string;capacity:50;human_slots:number;bot_slots:number;can_cancel:boolean;queued_at:ISODate;server_now:ISODate;allocation:Allocation|null;reason:string|null};
export type JoinRequest={scope:Scope;operation_id:string;source_navigation_id:string;entry_handle:string;mode_id:string;map_id:string};
export type TicketOperation={scope:Scope;operation_id:string;ticket_id:string};
export type AbandonRequest=TicketOperation&{allocation_id:string};
export type JoinResult={kind:'committed';snapshot:QueueSnapshot}|{kind:'rejected';code:string;message:string};
export type CancelResult={kind:'cancelled';snapshot:QueueSnapshot}|{kind:'too_late';snapshot:QueueSnapshot}|{kind:'rejected';code:string;message:string};
export type AbandonResult={kind:'abandoned';snapshot:QueueSnapshot}|{kind:'too_late';snapshot:QueueSnapshot}|{kind:'rejected';code:string;message:string};
export type OperationResultMap={join:JoinResult;cancel:CancelResult;abandon:AbandonResult};
export type OperationStatus<K extends keyof OperationResultMap>={kind:'pending';retry_after_ms:number}|{kind:'not_received'}|{kind:'resolved';result:OperationResultMap[K]};
export type ActiveSession={kind:'none'}|{kind:'queue';snapshot:QueueSnapshot}|{kind:'allocation';snapshot:QueueSnapshot}|{kind:'game';entry:GameEntry}|{kind:'finished';result_id:string};
export type AssetState={phase:'download';manifest_id:string;completed_bytes:number;total_bytes:number|null}|{phase:'verify'|'mount';manifest_id:string}|{phase:'ready';manifest_id:string;verified:true;mounted:true}|{phase:'failed';manifest_id:string;code:string};
export type GameEntry={match_id:string;allocation_id:string;manifest_id:string;rules_version:string;navigation_id:string;entry_handle:string;expires_at:ISODate;scene_connected:boolean;local_snapshot_received:boolean;start_granted:boolean;permission:'enter'|'reconnect'|'spectate'};
export interface MatchAdapter{
 joinQueue(request:JoinRequest):Promise<JoinResult>;
 getOperation<K extends keyof OperationResultMap>(scope:Scope,kind:K,operationId:string):Promise<OperationStatus<K>>;
 getTicket(scope:Scope,ticketId:string):Promise<QueueSnapshot>;
 subscribeTicket(scope:Scope,ticketId:string,onSnapshot:(v:QueueSnapshot)=>void,onLost:()=>void):()=>void;
 /** 与分配锁定在服务端原子裁决，不由本地倒计时决定。 */
 cancelQueue(request:TicketOperation):Promise<CancelResult>;
 recoverActive(scope:Scope):Promise<ActiveSession>;
 prepareGameEntry(scope:Scope,ticketId:string,allocationId:string):Promise<GameEntry>;
 abandonEntry(request:AbandonRequest):Promise<AbandonResult>;
 reportClientReady(scope:Scope,allocationId:string,manifestId:string,rulesVersion:string):Promise<void>;
}
export interface SceneLoader{
 load(manifestId:string,onState:(s:AssetState)=>void):Promise<void>;
 retry(manifestId:string):Promise<void>;
 cancelLocalWork():void; // 仅停止资源工作，不能当作退出匹配。
}
export type MatchNavigation={event:'GameEnterRequested';entry:GameEntry}|{event:'LobbyReturnRequested';role_id:string;navigation_id:string}|{event:'ResultRequested';result_id:string};
export type Journal={kind:'join'|'cancel'|'abandon';operation_id:string;account_scope:string;server_id:string;role_id:string;payload_hash:string;public_payload:Record<string,unknown>;created_at:ISODate;cancel_intent:boolean;result_state:'pending'|'resolved'};
