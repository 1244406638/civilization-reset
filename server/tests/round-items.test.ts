import test from 'node:test';
import assert from 'node:assert/strict';
import { RoundItems,dropPosition } from '../room/round-items.ts';
import { Gameplay } from '../room/gameplay.ts';
import { Patrols } from '../room/patrol.ts';
import { Movement,walkable } from '../room/movement.ts';
class NoPatrol extends Patrols {advance(){} }
const interact=(g:Gameplay,id:string,seq:number,time:number,target=g.context(id)?.id??'')=>g.action(id,{type:'action.interact',seq,payload:{target_id:target,phase:'begin'}},time);
function game(ids=['a'],points=ids.map(()=>({x:9000,y:9000})),inventory={}){return new Gameplay(ids,'items',new Movement(ids,points),inventory,new NoPatrol());}
test('initial and timed supplies are exact, unique, reachable, balanced and cover twelve rooms per box wave',()=>{
    const r=new RoundItems('seed',['a']);const drops:any[]=[];const add=(v:any)=>drops.push(v);
    r.advance(0,add);assert.equal(drops.filter(i=>i.kind==='memory').length,24);assert.equal(drops.filter(i=>i.kind==='story'&&i.variant==='C001').length,2);
    r.advance(19999,add);assert.equal(drops.length,26);r.advance(20000,add);
    for(const variant of ['RV01','RV02','RV03'])assert.equal(drops.filter(i=>i.variant===variant).length,8);
    for(const time of [30000,105000,180000]){const before=drops.length;r.advance(time,add);const wave=drops.slice(before);assert.equal(wave.length,20);assert.ok(new Set(wave.map(i=>Math.floor(i.x/18000)+','+Math.floor(i.y/18000))).size>=8);}
    r.advance(299999,add);assert.equal(drops.length,110);assert.equal(new Set(drops.map(i=>i.id)).size,110);assert.ok(drops.every(i=>walkable(i.x,i.y)));
    const frozen=new RoundItems('seed',['a']);frozen.advance(300000,()=>assert.fail('freeze must precede spawning'));
});
test('human reserved count uses frozen roster, refuses bots before60, then releases',()=>{
    for(const count of [1,10,11,50]){const humans=Array.from({length:count},(_,i)=>'h'+i),r=new RoundItems('s',humans);
        const reserved=r.nodes.filter(n=>!r.allowed(n.id,'bot',59999));assert.equal(reserved.length,Math.min(10,Math.max(2,Math.ceil(count/5))));
        assert.equal(r.complete(reserved[0].id,'bot',59999),false);assert.equal(r.allowed(reserved[0].id,humans[0],0),true);assert.equal(r.complete(reserved[0].id,'bot',60000),true);}
});
test('public race awards exactly once ordered by due then actor ID, cancelling all other participants',()=>{
    for(const tie of [true,false]){const g=game(['b','a']);g.advance(0);assert.equal(interact(g,'b',1,0),'OK');assert.equal(interact(g,'a',1,tie?0:100),'OK');
        g.advance(2100);const winner=tie?'a':'b',loser=tie?'b':'a';assert.equal(g.view(winner).gameplay.self.memory,4);assert.equal(g.view(loser).gameplay.self.memory,0);
        assert.equal(g.view(loser).gameplay.self.interaction_kind,null);assert.ok(g.view(loser).gameplay.events.some(e=>e.type==='public.already_completed'));
        assert.equal(g.view(winner).gameplay.public_progress,10);assert.equal(interact(g,winner,2,2100,'Q001'),'TARGET_CHANGED');g.advance(3000);assert.equal(g.itemAudit().carried_memory,4);}
});
test('movement/disconnect/cancel/freeze interrupt public completion without a reward',()=>{
    for(const reason of ['move','disconnect','cancel','freeze']){const g=game();g.advance(0);interact(g,'a',1,0);
        if(reason==='move')g.input('a',{type:'move',seq:1,x:1,y:0},100);
        if(reason==='disconnect')g.disconnect('a',100);
        if(reason==='cancel')g.action('a',{type:'action.interact',seq:2,payload:{target_id:'Q001',phase:'cancel'}},100);
        g.advance(reason==='freeze'?300000:2000);assert.equal(g.view('a').gameplay.public_progress,0);assert.equal(g.view('a').gameplay.self.memory,0);}
});
test('memory pickup consumes exactly one instance and replay does not mint more',()=>{
    const g=game(['a'],[{x:4500,y:9000}]);g.advance(0);const id=g.context('a')!.id;assert.equal(g.context('a')!.kind,'memory');
    assert.equal(interact(g,'a',1,0),'OK');g.advance(499);assert.equal(g.view('a').gameplay.self.memory,0);g.advance(500);assert.equal(g.view('a').gameplay.self.memory,2);
    assert.equal(interact(g,'a',1,500,id),'ACTION_ALREADY_PROCESSED');assert.equal(interact(g,'a',2,500,id),'TARGET_CHANGED');
    const audit=g.itemAudit();assert.equal(audit.ground.filter(i=>i.kind==='memory').reduce((n,i)=>n+i.amount,0)+audit.carried_memory,48);
    assert.equal(audit.instances.find(i=>i.id===id)!.state,'consumed');
});
test('capacity, owner-lock and repeated drop/pickup preserve one box instance and reject invented ownership',()=>{
    const g=game(['a'],[{x:4500,y:4500}],{a:{memory:0,items:[{id:'one',kind:'box'},{id:'two',kind:'box'},{id:'three',kind:'box'}]}});g.advance(30000);
    assert.equal(g.context('a'),null);
    const drop=(seq:number,id:string,time:number)=>g.action('a',{type:'action.drop',seq,payload:{instance_id:id}},time);
    assert.equal(drop(1,'other-player-item',30000),'ITEM_NOT_HELD');assert.equal(drop(2,'one',30000),'OK');assert.equal(drop(2,'one',30000),'ACTION_ALREADY_PROCESSED');
    assert.notEqual(g.context('a')?.id,'one');const newId=g.context('a')!.id;assert.equal(interact(g,'a',3,30000),'OK');assert.equal(g.view('a').gameplay.self.items.length,3);
    g.advance(34000);assert.equal(drop(4,newId,34000),'OK');assert.equal(g.context('a')!.id,'one');assert.equal(interact(g,'a',5,34000),'OK');
    assert.equal(g.view('a').gameplay.self.items.filter(i=>i.id==='one').length,1);assert.equal(g.view('a').gameplay.self.items.length,3);
});
test('relic and story variants survive drop transfer; private inventory is not in visible actor data',()=>{
    const g=game(['a','b'],[{x:6000,y:6000},{x:6100,y:6000}],{a:{memory:0,items:[{id:'relic',kind:'relic',variant:'RV02'},{id:'story',kind:'story',variant:'C001'}]}});g.advance(0);
    assert.equal(g.action('a',{type:'action.drop',seq:1,payload:{instance_id:'relic'}},0),'OK');assert.equal(interact(g,'b',1,0),'OK');
    assert.equal(g.view('b').gameplay.self.items[0].variant,'RV02');assert.ok(!JSON.stringify(g.view('b').gameplay.visible).includes('story'));
    assert.equal(g.action('a',{type:'action.drop',seq:2,payload:{instance_id:'story',amount:3}},0),'INVALID_ACTION');
    assert.equal(g.action('a',{type:'action.drop',seq:3,payload:{instance_id:'story'}},0),'OK');assert.equal(interact(g,'b',2,0),'OK');assert.equal(g.view('b').gameplay.self.items.find(i=>i.kind==='story')!.variant,'C001');
});
test('all ten nodes plus ground fragments yield exactly88 memory; no duplicate node reward',()=>{
    const nodes=new RoundItems('n',[]).nodes,ids=nodes.map(n=>n.id),g=game(ids,nodes);g.advance(0);
    for(const id of ids)assert.equal(interact(g,id,1,0,id),'OK');g.advance(2000);
    const audit=g.itemAudit();assert.equal(audit.public_progress,100);assert.equal(audit.carried_memory,40);assert.equal(audit.ground.filter(i=>i.kind==='memory').reduce((n,i)=>n+i.amount,0)+audit.carried_memory,88);
    for(const id of ids)assert.equal(interact(g,id,2,2100,id),'TARGET_CHANGED');g.advance(2200);assert.equal(g.itemAudit().carried_memory,40);
});
test('player damage at public completion deadline cancels reward before node settlement',()=>{
    for(const lead of [0,50]){
    const ids=['a','b'],g=game(ids);g.advance(22000);const attacker=ids.find(id=>g.view(id).gameplay.self.role==='pursuer')!,victim=ids.find(id=>id!==attacker)!;
    assert.equal(interact(g,victim,1,22000,'Q001'),'OK');g.advance(23700-lead);
    assert.equal(g.action(attacker,{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:1000,aim_y:0}},23700-lead),'OK');g.advance(24000-lead);g.advance(24000);
    assert.equal(g.view(victim).gameplay.self.health,2);assert.equal(g.view(victim).gameplay.self.memory,0);assert.equal(g.view(victim).gameplay.public_progress,0);}
});
test('story and relic capacity reject a second item without consuming the ground instance',()=>{
    for(const [kind,point,variant,time] of [['story',{x:40500,y:4500},'C001',0],['relic',{x:4500,y:12000},'RV01',20000]] as const){
        const g=game(['a'],[point],{a:{memory:0,items:[{id:'held',kind,variant}]}});g.advance(time);
        const ground=g.itemAudit().ground.filter(i=>i.kind===kind);assert.ok(ground.length>0);assert.notEqual(g.context('a')?.kind,kind);
        assert.equal(interact(g,'a',1,time,ground[0].id),'TARGET_CHANGED');assert.equal(g.itemAudit().ground.filter(i=>i.kind===kind).length,ground.length);
    }
});


test('memory appears only in visible snapshot and disappears after authoritative pickup',()=>{
    const g=game(['a','far'],[{x:4500,y:9000},{x:67000,y:49000}]);g.advance(0);
    const id=g.context('a')!.id;
    assert.ok(g.view('a').gameplay.items.some(i=>i.id===id&&i.kind==='memory'&&i.amount===2));
    assert.ok(!g.view('far').gameplay.items.some(i=>i.id===id));
    assert.equal(interact(g,'a',1,0,id),'OK');g.advance(499);
    assert.ok(g.view('a').gameplay.items.some(i=>i.id===id));
    g.advance(500);assert.ok(!g.view('a').gameplay.items.some(i=>i.id===id));
    assert.equal(g.view('a').gameplay.self.memory,2);assert.equal(g.view('far').gameplay.self.memory,0);
});


test('invalid ground falls back to a deterministic legal anchor; valid drop position is unchanged',()=>{
 const legal={x:6000,y:6000};assert.deepEqual(dropPosition(legal),legal);
 for(const point of [{x:-100,y:6000},{x:18000,y:6000},{x:NaN,y:Infinity}]){
  const result=dropPosition(point);assert.ok(walkable(result.x,result.y));assert.deepEqual(dropPosition(point),result);
 }
});

test('death with a corrupt position relocates remaining inventory without duplicating amounts or IDs',()=>{
 const g=game(['a'],[{x:6000,y:6000}],{a:{memory:7,items:[{id:'kept-story',kind:'story',variant:'C001'}]}});
 g.advance(0);
 // Trusted fault injection, not a client-supplied coordinate.
 const internals=g as any,original=internals.movement.position.bind(internals.movement);
 internals.movement.position=(id:string)=>({...original(id),x:18000,y:6000});
 internals.npcEliminate('a','boss:B001',1000);internals.npcEliminate('a','boss:B001',1000);
 const drops=g.itemAudit().ground.filter(i=>i.owner==='a');
 assert.ok(drops.every(i=>walkable(i.x,i.y)));
 assert.equal(drops.filter(i=>i.kind==='memory').reduce((n,i)=>n+i.amount,0),7);
 assert.equal(drops.filter(i=>i.id==='kept-story').length,1);assert.equal(drops.filter(i=>i.kind==='health').length,0);
 assert.equal(g.itemAudit().carried_memory,0);
});
