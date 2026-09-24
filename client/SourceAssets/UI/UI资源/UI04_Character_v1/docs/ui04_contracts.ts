/** UI04 visual/business-adaptor contract. Types only, not a platform or game-server implementation. */
export type AppearanceId = 'appearance_male_01' | 'appearance_female_01';
export type OnboardingState = 'not_started' | 'in_progress' | 'completed';
export interface Admission { reservation_handle: string; server_id: string; expires_at: string; }
export interface Ui03CharacterFlowRequested {
  page_id: 'CR_UI04_CHARACTER'; server_id: string; initial_mode: 'create' | 'select';
  role_list: Array<{role_id: string; display_name: string; level: number}>;
  admission: Admission; navigation_id: string;
}
export interface CharacterSummary {
  role_id: string; server_id: string; display_name: string; level: number;
  appearance_id: AppearanceId; outfit_id: string;
  onboarding_state: OnboardingState; onboarding_checkpoint: string | null;
  last_used_at: string | null;
}
export interface CharacterLease {
  session_handle: string; // opaque, private in business layer
  server_id: string; expires_at: string; refresh_after_ms: number;
}
export interface CharacterContext {
  context_version: string; server_now: string; lease: CharacterLease;
  role_capacity: number; can_create: boolean; roles: CharacterSummary[];
  allowed_appearances: AppearanceId[];
  defaults: { appearance_id: AppearanceId; min_name_length: 2; max_name_length: 12 };
}
export interface PageRequest {
  account_scope: string; page_instance_id: string; request_id: string;
}
export interface CreateCharacterRequest extends PageRequest {
  mutation_id: string; session_handle: string; server_id: string;
  context_version: string; appearance_id: AppearanceId; normalized_name: string;
}
export interface EnterCharacterRequest extends PageRequest {
  mutation_id: string; session_handle: string; server_id: string; role_id: string;
}
export interface GameEntry {
  entry_handle: string; // opaque, private; no token in view model/logs
  server_id: string; role_id: string;
  destination: 'tutorial' | 'lobby'; checkpoint_id: string | null;
  navigation_id: string;
}
export interface Ui04Error {
  code: 'NAME_EMPTY' | 'NAME_LENGTH' | 'NAME_CHARACTERS' | 'NAME_TAKEN' | 'NAME_REJECTED'
    | 'ROLE_LIMIT' | 'ROLE_NOT_FOUND' | 'APPEARANCE_UNAVAILABLE' | 'SESSION_EXPIRED'
    | 'AUTH_EXPIRED' | 'NETWORK' | 'TIMEOUT' | 'ASSET_FAILED' | 'REQUIRED_UPDATE' | 'UNKNOWN';
  retryable: boolean; outcome_unknown: boolean;
}
export type CreateCommittedResult = {kind:'created'; role:CharacterSummary; context_version:string};
export type EnterCommittedResult = {kind:'entered'; entry:GameEntry};
export type CreateResult = CreateCommittedResult | {kind:'rejected'; error:Ui04Error};
export type EnterResult = EnterCommittedResult | {kind:'rejected'; error:Ui04Error};
export type MutationStatus<T> = {kind:'pending'; retry_after_ms:number}
  | {kind:'committed'; result:T} | {kind:'rejected'; error:Ui04Error} | {kind:'not_received'};
export interface Ui04Adapter {
  /** Consume/upgrade UI03 admission exactly once. This lease is not a seat in a 50-player match. */
  openContext(admission:Admission, request:PageRequest):Promise<CharacterContext>;
  refreshContext(lease:CharacterLease, request:PageRequest):Promise<CharacterContext>;
  renewLease(lease:CharacterLease, request:PageRequest):Promise<CharacterLease>;
  createCharacter(request:CreateCharacterRequest):Promise<CreateResult>;
  getCreateStatus(account_scope:string, server_id:string, mutation_id:string):Promise<MutationStatus<CreateCommittedResult>>;
  enterCharacter(request:EnterCharacterRequest):Promise<EnterResult>;
  getEnterStatus(account_scope:string, server_id:string, mutation_id:string):Promise<MutationStatus<EnterCommittedResult>>;
  closeContext(lease:CharacterLease, request_id:string):Promise<void>;
}
/**
 * Server performs normalized-name uniqueness + role quota + ownership + creation in one transaction.
 * A repeated mutation_id with the same immutable payload returns the same outcome.
 * Local timeout or cancel does not prove that create/enter was cancelled server-side.
 * Persist the mutation journal before sending; resolve unknown outcomes before a new create.
 * Never infer appearance from name/level: openContext provides the canonical appearance/outfit.
 * The app router resolves destination=tutorial/lobby; UI04 does not hardcode a new UI page number.
 */
