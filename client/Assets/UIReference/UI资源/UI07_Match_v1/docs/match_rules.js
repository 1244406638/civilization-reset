"use strict";
function validPopulation(s){return !!s&&s.capacity===50&&Number.isInteger(s.human_slots)&&Number.isInteger(s.bot_slots)&&s.human_slots>=1&&s.bot_slots>=0&&s.human_slots+s.bot_slots<=50&&(s.phase!=='allocated'||s.human_slots+s.bot_slots===50);}
function mayCancel(s){return !!s&&['queued','filling'].includes(s.phase)&&s.can_cancel===true;}
function acceptSnapshot(old,next){return validPopulation(next)&&(!old||(old.ticket_id===next.ticket_id&&next.revision>old.revision));}
function cancelDestination(result){if(!result)return'wait';if(result.kind==='cancelled'&&result.snapshot?.phase==='cancelled')return'lobby';if(result.kind==='too_late'&&result.snapshot?.phase==='allocated')return'entry';return'wait';}
function mayRetrySameOperation(status){return status?.kind==='not_received';}
function downloadRatio(s){if(s?.phase!=='download'||!Number.isFinite(s.total_bytes)||s.total_bytes<=0||!Number.isFinite(s.completed_bytes)||s.completed_bytes<0)return null;return Math.min(1,s.completed_bytes/s.total_bytes);}
function mayEnter(assets,allocation,entry,serverNow){return assets?.phase==='ready'&&assets.verified===true&&assets.mounted===true&&!!allocation&&!!entry&&assets.manifest_id===allocation.manifest_id&&entry.manifest_id===allocation.manifest_id&&entry.match_id===allocation.match_id&&entry.allocation_id===allocation.allocation_id&&entry.rules_version===allocation.rules_version&&entry.scene_connected===true&&entry.local_snapshot_received===true&&entry.start_granted===true&&['enter','reconnect','spectate'].includes(entry.permission)&&Number.isFinite(Date.parse(entry.expires_at))&&Date.parse(entry.expires_at)>serverNow;}
function acceptNavigation(seen,id){if(!id||seen.has(id))return false;seen.add(id);return true;}
module.exports={validPopulation,mayCancel,acceptSnapshot,cancelDestination,mayRetrySameOperation,downloadRatio,mayEnter,acceptNavigation};
