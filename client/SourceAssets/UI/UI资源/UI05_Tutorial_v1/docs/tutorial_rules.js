/** Pure tutorial rule reference. Runtime must supply actual simulation facts. */
'use strict';
function remainingMs(startedAt, duration, simulationNow) {
  return Math.max(0, duration-Math.max(0, simulationNow-startedAt));
}
function canFinishFinal(snapshot) {
  return snapshot.alive===true && snapshot.task_count>=1 && snapshot.final_elapsed_ms>=60000;
}
function canAttack(snapshot) {
  return snapshot.alive===true && !snapshot.paused && snapshot.identity==='attacker'
    && snapshot.stone_remaining_ms===0 && snapshot.phase_id==='attack' && snapshot.target_valid===true;
}
function applyConfirmedHit(snapshot, source, stoneMs=2000) {
  if(!snapshot.alive)return {...snapshot};
  if(source==='boss')return {...snapshot,alive:false,health:0,stone_remaining_ms:0};
  if(source!=='player')throw new Error('Unsupported damage source');
  const health=Math.max(0,snapshot.health-1);
  return {...snapshot,health,alive:health>0,stone_remaining_ms:health>0?stoneMs:0};
}
function switchDue(warning,simulationNow) {
  return warning.effective_at_sim_ms-warning.started_at_sim_ms>=15000
    && simulationNow>=warning.effective_at_sim_ms;
}
if(typeof module!=='undefined')module.exports={remainingMs,canFinishFinal,canAttack,applyConfirmedHit,switchDue};
