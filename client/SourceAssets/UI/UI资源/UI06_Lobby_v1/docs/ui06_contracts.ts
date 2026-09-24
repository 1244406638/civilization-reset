/** UI06 业务接口契约。未绑定URL、SDK或引擎实现；凭据不进入ViewModel。 */
export type ISODate = string;
export type RequestScope = {account_scope:string;server_id:string;role_id:string;page_instance_id:string;request_id:string};
export type LobbyEntry = {entry_handle:string;role_id:string;destination:'lobby';navigation_id:string};
export type ActiveSession = {kind:'none'} | {kind:'queue';ticket_id:string} | {kind:'match';match_id:string};
export type LobbySnapshot = {
 role_id:string;server_id:string;server_name:string;role_name:string;level:number;
 appearance_id:string;outfit_id:string;onboarding_completion_kind:'finished'|'skipped'|null;
 mode_id:string;map_id:string;map_title:string;zone_id:string;zone_title:string;
 capacity:50;bot_fill:true;can_prepare_match:boolean;block_reason:string|null;
 active_session:ActiveSession;content_version:string;as_of:ISODate;revision:number;
};
export type ReleaseState = 'locked'|'collecting'|'preparing'|'published';
export type CivilizationStage = {zone_id:string;title:string;state:ReleaseState;category:'fiction'|'myth'|'history'};
export type GlobalCampaign = {
 campaign_id:string;scope:'global';revision:number;current:number;target:number;
 next_zone_id:string;next_zone_name:string;release_state:ReleaseState;
 required_content_version:string;published_revision:number|null;as_of:ISODate;stages:CivilizationStage[];
};
export type RankedRole = {role_id:string;name:string;rank:number;score:number};
export type RankingPreview = {rank_board_id:string;season_id:string;scope:'global';revision:number;as_of:ISODate;rows:RankedRole[];self:RankedRole|null};
export type MatchPrepareInput = {scope:RequestScope;mode_id:string;map_id:string;client_content_version:string};
export type MatchPrepareResult =
 {kind:'ready';entry_handle:string;navigation_id:string;expires_at:ISODate} |
 {kind:'active_queue';ticket_id:string} | {kind:'active_match';match_id:string} |
 {kind:'blocked';code:'MAINTENANCE'|'VERSION_REQUIRED'|'ROLE_UNAVAILABLE'|'MODE_LOCKED';message:string};
export type NavigationEntry = {entry_handle:string;navigation_id:string;expires_at:ISODate};
export type ResumeResult = {kind:'ready';entry:NavigationEntry} | {kind:'ended'} | {kind:'unavailable';message:string};
export type TrainingResult = {kind:'ready';entry:NavigationEntry;mode:'practice_replay'} | {kind:'blocked';active_session:ActiveSession};
export type ModuleRoute = 'character_outfit'|'inventory'|'civilization_codex'|'global_composite_rank'|'notice'|'settings';
export interface LobbyAdapter {
 /** 消费入口/建本页业务会话；重复navigation_id不得重复路由。 */
 open(entry:LobbyEntry,scope:RequestScope):Promise<LobbySnapshot>;
 refreshCore(scope:RequestScope):Promise<LobbySnapshot>;
 getGlobalCampaign(scope:RequestScope):Promise<GlobalCampaign>;
 getRankingPreview(scope:RequestScope,boardId:string,seasonId?:string):Promise<RankingPreview>;
 /** 只读准入检查并提供短期入口。绝对不能在此创建匹配队列。 */
 prepareMatch(input:MatchPrepareInput):Promise<MatchPrepareResult>;
 resumeMatch(scope:RequestScope,matchId:string):Promise<ResumeResult>;
 prepareTraining(scope:RequestScope):Promise<TrainingResult>;
}
export type LobbyNavigation =
 {event:'MatchFlowRequested';entry:NavigationEntry} |
 {event:'ExistingQueueRequested';ticket_id:string} |
 {event:'GameResumeRequested';entry:NavigationEntry} |
 {event:'TutorialRequested';entry:NavigationEntry;mode:'practice_replay'} |
 {event:'ModuleRequested';module:ModuleRoute;role_id:string;map_id?:string;rank_board_id?:string;season_id?:string} |
 {event:'CharacterSelectionRequested';server_id:string};
export type AsyncStatus<T> = {state:'loading'}|{state:'ready';value:T}|{state:'stale';value:T}|{state:'failed';message:string};
export type LobbyViewModel = {online:boolean;core:AsyncStatus<LobbySnapshot>;progress:AsyncStatus<GlobalCampaign>;rank:AsyncStatus<RankingPreview>;prepare_pending:boolean;modal:string|null};
