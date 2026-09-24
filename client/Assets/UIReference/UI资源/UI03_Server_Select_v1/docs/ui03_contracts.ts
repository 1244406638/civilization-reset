/** UI03 presentation/adaptor contract v1.0. Types only; no SDK, transport or server implementation. */
export type ServerStatus = 'open' | 'busy' | 'queue' | 'maintenance' | 'not_open' | 'offline';
export type Tab = 'recommended' | 'recent' | 'all';
export interface RolePreview { display_name: string; level: number; }
export interface ServerSummary {
  server_id: string;
  number: number; // 1..9999, UI pads to at least 3 digits
  name: string;
  region_id: string;
  status: ServerStatus;
  recommend_rank: number | null;
  last_entered_at: string | null; // ISO 8601 UTC, account scoped
  role_count: number | null; // null = unknown, 0 = definitely no role
  role_preview: RolePreview | null;
  latency_ms: number | null; // estimated recent RTT, never 0 for unknown
  latency_sampled_at: string | null;
  available_at: string | null; // ISO 8601 UTC, advisory; status still controls admission
  status_message: string | null;
}
export interface ServerList {
  list_version: string;
  server_now: string;
  expires_at: string;
  world_progress_scope: 'global';
  servers: ServerSummary[];
}
export interface RequestContext {
  account_scope: string; // local opaque identifier, not a credential
  page_instance_id: string;
  request_id: string;
}
export interface JoinRequest extends RequestContext {
  server_id: string;
  list_version: string;
  client_build: string;
}
export interface Admission {
  reservation_handle: string; // opaque, business layer only
  server_id: string;
  expires_at: string;
}
export interface QueueSnapshot {
  ticket_handle: string; // opaque, business layer only
  server_id: string;
  seq: number;
  status: 'waiting' | 'admitted' | 'expired' | 'cancelled';
  ahead_count: number | null; // count before player, not absolute ticket number
  eta_seconds: number | null;
  server_now: string;
  expires_at: string;
  poll_after_ms: number;
  admission: Admission | null; // required when admitted
}
export type JoinResult =
  | { kind: 'admitted'; admission: Admission }
  | { kind: 'queued'; queue: QueueSnapshot }
  | { kind: 'rejected'; error: Ui03Error };
export type JoinStatus = JoinResult
  | { kind: 'pending'; retry_after_ms: number }
  | { kind: 'not_received' }; // authoritative result; permits a new request ID
export interface RoleSummary { role_id: string; display_name: string; level: number; }
export interface RoleList { server_id: string; roles: RoleSummary[]; }
export interface Ui03Error {
  code: 'NETWORK' | 'TIMEOUT' | 'MAINTENANCE' | 'NOT_OPEN' | 'OFFLINE'
    | 'QUEUE_EXPIRED' | 'AUTH_EXPIRED' | 'REQUIRED_UPDATE' | 'ROLE_LOAD_FAILED' | 'UNKNOWN';
  retryable: boolean;
  outcome_unknown: boolean; // transport timeout may leave join accepted server-side
}
export type QueueCancelResult =
  | { kind: 'cancelled' | 'expired' }
  | { kind: 'already_admitted'; admission: Admission };
export interface Ui03Adapter {
  listServers(context: RequestContext, signal?: AbortSignal): Promise<ServerList>;
  joinServer(request: JoinRequest, signal?: AbortSignal): Promise<JoinResult>;
  getJoinStatus(original: RequestContext, signal?: AbortSignal): Promise<JoinStatus>;
  getQueueSnapshot(ticket_handle: string, signal?: AbortSignal): Promise<QueueSnapshot>;
  cancelQueue(ticket_handle: string, cancellation_request_id: string): Promise<QueueCancelResult>;
  releaseAdmission(reservation_handle: string, release_request_id: string): Promise<void>;
  getRoles(admission: Admission, signal?: AbortSignal): Promise<RoleList>;
}
export interface CharacterFlowRequested {
  page_id: 'CR_UI04_CHARACTER';
  server_id: string;
  initial_mode: 'create' | 'select';
  role_list: RoleSummary[];
  admission: Admission;
  navigation_id: string; // deduplicate in app router
}
/**
 * Transport failures reject with Ui03Error (business adaptor normalizes SDK errors).
 * Aborting the local HTTP/SDK request never implies server-side cancellation.
 * joinServer must be idempotent for account + request_id; status/cancel/release are recoverable.
 * Validate all incoming responses before view-model mapping; unknown status maps to offline.
 * Sample credentials in adjacent fixture files are inert demo strings, never production tokens.
 */
