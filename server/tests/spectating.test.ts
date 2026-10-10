import test from 'node:test';
import assert from 'node:assert/strict';
import { Gameplay } from '../room/gameplay.ts';
import { Movement } from '../room/movement.ts';
import { Patrols } from '../room/patrol.ts';
class NoPatrol extends Patrols {advance(){} }
const ids=['observer','target','hidden','far'];
function setup(){const g=new Gameplay(ids,'spectating',new Movement(ids,[{x:6000,y:6000},{x:3000,y:3000},{x:3200,y:3000},{x:60000,y:40000}]),{target:{memory:123,items:[{id:'private-relic',kind:'relic',variant:'RV02'}]}},new NoPatrol());g.advance(20000);g.eliminate('observer','abandoned',20001);return g;}
const watch=(g:Gameplay,who='observer',target='target')=>g.spectate(who,{type:'spectate',target_actor_id:target});
test('only eliminated authenticated actor can select same-room eligible target; reject control and malformed fields',()=>{
 const g=setup();assert.equal(watch(g,'target','far'),'SPECTATE_NOT_ALLOWED');assert.equal(watch(g,'observer','foreign-room-actor'),'TARGET_UNAVAILABLE');assert.equal(watch(g,'observer','observer'),'TARGET_UNAVAILABLE');
 assert.equal(g.spectate('observer',{type:'spectate',target_actor_id:'target',actor_id:'target'}),'INVALID_SPECTATE');assert.equal(g.spectate('observer',{type:'spectate',target_actor_id:3}),'INVALID_SPECTATE');assert.equal(watch(g),'OK');
 const before=g.view('target').motion.self;g.input('observer',{type:'move',seq:1,x:1,y:0},20002);g.advance(20100);assert.deepEqual(g.view('target').motion.self,before);
 assert.equal(g.action('observer',{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:1000,aim_y:0}},20100),'ELIMINATED');
});
test('projection contains public scene only, never target objective, identity, inventory, cooldown or input acknowledgements',()=>{
 const g=setup();assert.ok(g.view('target').gameplay.self.objective);watch(g);const s=g.spectatorView('observer')!;
 assert.deepEqual(Object.keys(s.world!).sort(),['boss_phase','decorative_doors','closed_hides','frozen','items','nodes','npcs','public_progress','rule_id','submit_points','target','visible'].sort());
 assert.deepEqual(Object.keys(s.motion!.self).sort(),['actor_id','x','y']);assert.equal(s.motion!.self.actor_id,'target');assert.equal(s.motion!.visible.some(p=>p.actor_id==='far'),false);
 assert.deepEqual(Object.keys(s.world!.boss_phase).sort(),['candidate_id','scan_warning_ms','state']);
 const raw=JSON.stringify(s);for(const key of ['private-relic','objective','role_epoch','cooldown','hunt_hint','survey_points','events','protection','hide_id','action_ack'])assert.ok(!raw.includes(key),key);
 assert.equal(g.view('observer').motion.self.actor_id,'observer');assert.equal(g.spectatorView('target'),null);
});
test('hidden actors are absent from public visible scene and have no candidate coordinates',()=>{
 const g=setup();assert.equal(g.action('hidden',{type:'action.interact',seq:1,payload:{target_id:'A-1',phase:'begin'}},20100),'OK');g.advance(20500);watch(g);
 const s=g.spectatorView('observer')!;assert.equal(s.motion!.visible.some(p=>p.actor_id==='hidden'),false);assert.equal(s.candidates.some(c=>c.actor_id==='hidden'),false);assert.ok(s.candidates.every(c=>Object.keys(c).sort().join() === 'actor_id,is_bot'));
});
test('entering hide, disconnect, death invalidate selected camera immediately; stop leaves no stale position',()=>{
 for(const reason of ['hide','disconnect','death','stop']){const g=setup();watch(g);
 if(reason==='hide')g.action('target',{type:'action.interact',seq:1,payload:{target_id:'A-1',phase:'begin'}},20100);
 if(reason==='disconnect')g.disconnect('target',20100);if(reason==='death')g.eliminate('target','abandoned',20100);if(reason==='stop')assert.equal(watch(g,'observer',''),'OK');
 const s=g.spectatorView('observer')!;assert.equal(s.target_actor_id,'');assert.equal(s.motion,null);assert.equal(s.world,null);}
});
test('switching cameras and reconnect preserve dead observer; frozen room rejects new selection',()=>{
 const g=setup();watch(g);assert.equal(watch(g,'observer','far'),'OK');assert.equal(g.spectatorView('observer')!.motion!.self.actor_id,'far');
 g.disconnect('observer',20100);assert.equal(watch(g),'SPECTATE_NOT_ALLOWED');g.reconnect('observer',20200);assert.equal(g.isAlive('observer'),false);assert.equal(watch(g),'OK');
 g.advance(300000);assert.equal(watch(g),'SPECTATE_NOT_ALLOWED');assert.equal(g.isAlive('observer'),false);
});
test('spectator snapshots cannot mutate authoritative target state',()=>{
 const g=setup();watch(g);const s=g.spectatorView('observer')!;s.motion!.self.x=999;s.world!.target.health=99;s.candidates.length=0;
 assert.notEqual(g.view('target').motion.self.x,999);assert.equal(g.view('target').gameplay.self.health,3);assert.ok(g.spectatorView('observer')!.candidates.length>0);
});
