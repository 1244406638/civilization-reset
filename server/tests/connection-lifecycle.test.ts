import test from 'node:test';
import assert from 'node:assert/strict';
import { Gameplay } from '../room/gameplay.ts';
import { Patrols } from '../room/patrol.ts';
import { Movement } from '../room/movement.ts';
class NoPatrol extends Patrols {advance(){} }
function game(){const ids=['a','b'];return new Gameplay(ids,'network',new Movement(ids,[{x:6000,y:6000},{x:6500,y:6000}]),{a:{memory:7,items:[{id:'relic',kind:'relic',variant:'RV01'}]}},new NoPatrol());}
test('disconnect stops input; repeats do not renew grace; exact deadline eliminates once without player credit',()=>{
 const g=game();g.advance(0);g.disconnect('a',100);g.disconnect('a',1000);g.advance(15099);assert.ok(g.isAlive('a'));
 g.advance(15100);assert.equal(g.isAlive('a'),false);assert.equal(g.view('a').gameplay.self.elimination_reason,'disconnect_timeout');
 const audit=g.itemAudit();assert.equal(audit.instances.filter(i=>i.id==='relic'&&i.state==='dropped').length,1);g.disconnect('a',16000);g.advance(18000);assert.deepEqual(g.itemAudit().instances,audit.instances);
 const events=g.view('a').gameplay.events.filter(e=>e.type==='actor.eliminated');assert.equal(events.length,1);assert.equal(events[0].data.attacker_id,'');
});
test('reconnect before deadline retains same actor and inventory; at deadline cannot revive',()=>{
 for(const delay of [14999,15000]){const g=game();g.advance(100);g.disconnect('a',100);g.reconnect('a',100+delay);g.advance(100+delay);
 assert.equal(g.view('a').motion.self.actor_id,'a');assert.equal(g.isAlive('a'),delay<15000);if(delay<15000)assert.equal(g.view('a').gameplay.self.memory,7);}
});
test('stone, protection, cooldown and objective survive disconnect/reconnect without time reset',()=>{
 const g=game();g.advance(22000);const p=['a','b'].find(id=>g.view(id).gameplay.self.role==='pursuer')!,v=p==='a'?'b':'a';
 assert.equal(g.action(p,{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:p==='a'?1000:-1000,aim_y:0}},22000),'OK');g.advance(22300);
 const before=g.view(v).gameplay.self;g.disconnect(v,22400);g.reconnect(v,22500);g.disconnect(p,22400);g.reconnect(p,22500);g.advance(22500);
 const after=g.view(v).gameplay.self;assert.equal(after.stone_remaining_ms,before.stone_remaining_ms-200);assert.equal(after.protection_remaining_ms,before.protection_remaining_ms-200);assert.equal(after.objective!.objective_id,before.objective!.objective_id);assert.ok(g.view(p).gameplay.self.cooldown_remaining_ms>0);
});
test('offline at freeze loses even inside grace; late reconnect cannot undo the frozen decision',()=>{
 const g=game();g.advance(299900);g.disconnect('a',299900);g.reconnect('a',300000);
 assert.equal(g.view('a').gameplay.frozen,true);assert.equal(g.view('a').gameplay.self.elimination_reason,'offline_at_freeze');assert.equal(g.isAlive('a'),false);assert.equal(g.isAlive('b'),true);g.reconnect('a',301000);assert.equal(g.isAlive('a'),false);
});
test('abandon drops all remaining items once and prevents movement/action/revival',()=>{
 const g=game();g.advance(0);const position=g.view('a').motion.self;g.eliminate('a','abandoned',100);g.eliminate('a','abandoned',200);g.reconnect('a',300);g.input('a',{type:'move',seq:1,x:1,y:0},300);g.advance(500);
 assert.equal(g.view('a').motion.self.x,position.x);assert.equal(g.view('a').gameplay.self.items.length,0);assert.equal(g.view('a').gameplay.self.memory,0);assert.equal(g.isAlive('a'),false);assert.equal(g.view('a').gameplay.events.filter(e=>e.type==='actor.eliminated').length,1);
});


test('disconnected actor remains attackable and reconnect preserves the resulting stone state',()=>{
 const g=game();g.advance(22000);const p=['a','b'].find(id=>g.view(id).gameplay.self.role==='pursuer')!,v=p==='a'?'b':'a';
 g.disconnect(v,22000);
 assert.equal(g.action(p,{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:p==='a'?1000:-1000,aim_y:0}},22000),'OK');
 g.advance(22300);assert.equal(g.view(v).gameplay.self.health,2);
 assert.equal(g.view(v).gameplay.self.connection_state,'disconnected');
 g.reconnect(v,22400);g.advance(22400);
 assert.equal(g.view(v).motion.self.actor_id,v);assert.equal(g.view(v).gameplay.self.health,2);
 assert.equal(g.view(v).gameplay.self.stone_remaining_ms,2400);
 assert.equal(g.view(v).gameplay.self.protection_remaining_ms,2900);
});

test('reconnect does not restart anti-idle warning or objective identity',()=>{
 const g=game();g.advance(20000);const objective=g.view('a').gameplay.self.objective!.objective_id;
 g.advance(50000);assert.equal(g.view('a').gameplay.self.idle_warning,5000);
 g.disconnect('a',51000);g.advance(52000);g.reconnect('a',53000);g.advance(54950);
 assert.equal(g.view('a').gameplay.self.idle_warning,50);
 assert.equal(g.view('a').gameplay.self.objective!.objective_id,objective);
 assert.equal(g.view('a').gameplay.self.connection_state,'online');
});
