"use strict";
// Pure UI guards only; backend revalidates ownership, sessions and admission.
function progressRatio(c){
 if(!c || !Number.isSafeInteger(c.current)||!Number.isSafeInteger(c.target)||c.current<0||c.target<=0)return null;
 return Math.max(0,Math.min(1,c.current/c.target));
}
function canShowPublished(c){return !!c && c.release_state==='published' && Number.isInteger(c.published_revision) && c.published_revision>=0;}
function canPrepare(core,online,pending){return !!core && online===true && !pending && core.can_prepare_match===true && core.active_session?.kind==='none';}
function acceptReply(active,incoming){return ['account_scope','server_id','role_id','page_instance_id','request_id'].every(k=>active[k]===incoming[k]);}
function acceptCampaign(current,next){return !!next && (!current || (next.campaign_id===current.campaign_id && next.revision>current.revision));}
function acceptNavigation(seen,id){if(!id||seen.has(id))return false;seen.add(id);return true;}
module.exports={progressRatio,canShowPublished,canPrepare,acceptReply,acceptCampaign,acceptNavigation};
