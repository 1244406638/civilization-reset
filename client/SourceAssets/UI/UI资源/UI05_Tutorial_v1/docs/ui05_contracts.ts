/** UI05 adapter types only. Not a deployed service, Unity component, or animation rig. */
export type AppearanceId = 'appearance_female_01' | 'appearance_male_01';
export type StepId = 'TU01_MOVE'|'TU02_INTERACT'|'TU03_WARNING'|'TU04_COMBAT'|'TU05_PATROL'|'TU06_FINAL';
export type CompletionKind = 'finished'|'skipped'|null;
export interface PageRequest { account_scope:string; server_id:string; role_id:string; page_instance_id:string; request_id:string; }
export interface TutorialSession {
  session_id:string; role_id:string; appearance_id:AppearanceId; tutorial_version:string;
  mode:'private_training'|'practice_replay'; can_skip:boolean; checkpoint_id:string;
  progress_revision:number; learned_step_ids:StepId[]; completion_kind:CompletionKind;
}
export interface RuntimeSnapshot {
  session_id:string; runtime_revision:number; step_id:StepId; phase_id:string;
  alive:boolean; health:0|1|2|3; identity:'defender'|'attacker'; task_count:0|1;
  simulation_time_ms:number; final_remaining_ms:number|null; stone_remaining_ms:number;
  warning:{warning_id:string;from:'defender'|'attacker';to:'defender'|'attacker';effective_at_sim_ms:number}|null;
  paused:boolean;
}
export interface SaveProgressRequest extends PageRequest {
  mutation_id:string; session_id:string; tutorial_version:string; expected_revision:number;
  kind:'checkpoint'|'finished'|'skipped'; learned_step_ids:StepId[]; next_checkpoint_id:string|null;
}
export interface ProgressReceipt {
  progress_revision:number; onboarding_state:'not_started'|'in_progress'|'completed';
  completion_kind:CompletionKind; learned_step_ids:StepId[];
}
export interface TutorialError {
  code:'AUTH_EXPIRED'|'ENTRY_EXPIRED'|'ROLE_NOT_FOUND'|'VERSION_CHANGED'|'REVISION_CONFLICT'|'NETWORK'|'TIMEOUT'|'REQUIRED_UPDATE'|'UNKNOWN';
  retryable:boolean; outcome_unknown:boolean;
}
export type MutationResult = {kind:'committed';progress:ProgressReceipt}|{kind:'pending';retry_after_ms:number}
  |{kind:'not_received'}|{kind:'rejected';error:TutorialError};
export interface LobbyEntry { entry_handle:string; role_id:string; destination:'lobby'; navigation_id:string; }
export interface TutorialStoreAdapter {
  open(entry_handle:string,request:PageRequest):Promise<TutorialSession>;
  restore(request:PageRequest,tutorial_version:string):Promise<TutorialSession>;
  saveProgress(request:SaveProgressRequest):Promise<MutationResult>;
  getSaveStatus(request:PageRequest,mutation_id:string):Promise<MutationResult>;
  enterLobby(request:PageRequest,mutation_id:string):Promise<LobbyEntry>;
  getLobbyEntryStatus(request:PageRequest,mutation_id:string):Promise<{kind:'entered';entry:LobbyEntry}|{kind:'pending'}|{kind:'not_received'}>;
}
export interface TutorialRuntime {
  load(session:TutorialSession):Promise<void>;
  setMoveVector(x:number,y:number):void;
  requestInteract(target_instance_id:string):void;
  requestAttack(target_entity_id:string):void;
  setPaused(paused:boolean):void;
  retryCheckpoint(checkpoint_id:string):void;
  snapshot():RuntimeSnapshot;
  dispose():void;
}
/**
 * UI subscribes to runtime results, never fabricates movement/hits/completion.
 * Training is private: no match seat, no leaderboard score, no global-unlock contribution.
 * Runtime and storage are separate. Pause private simulation during unresolved writes.
 * Persist immutable mutation payload before sending. Query unknown results before resending.
 * A finished completion cannot be overwritten by skipped/in_progress. Replay cannot reset progress.
 * UI04 compatibility: optional onboarding_completion_kind controls '已完成' vs '已跳过'.
 */
