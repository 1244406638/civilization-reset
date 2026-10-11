import test from 'node:test';
import assert from 'node:assert/strict';
import { Patrols,route,clearPath } from '../room/patrol.ts';
import { Gameplay } from '../room/gameplay.ts';
import { Movement } from '../room/movement.ts';
import { RoomMap as map } from '../shared/map-generated.ts';

const origin={x:6000,y:6000};
test('patrols spawn at20s, retire before overdue attack at240s, freeze is permanent',()=>{
    const p=new Patrols([origin]);let hits=0;const target=[{id:'v',x:6500,y:6000}];
    p.advance(19999,target,[],()=>hits++);assert.equal(p.view(origin,10000).length,0);
    p.advance(20000,target,[],()=>hits++);assert.equal(p.view(origin,10000).length,3);
    p.advance(240000,target,[],()=>hits++);assert.equal(hits,0);assert.equal(p.view(origin,10000).length,0);
    const f=new Patrols([origin]);f.advance(20000,target,[],()=>hits++);f.advance(20800,target,[],()=>hits++,true);assert.equal(hits,0);assert.equal(f.view(origin,10000).length,0);
});
test('locked 800ms cone can be evaded, has recovery and never retargets its aim',()=>{
    const p=new Patrols([origin]);let hits=0;
    p.advance(20000,[{id:'v',x:6500,y:6000}],[],()=>hits++);
    assert.equal(p.view(origin,1000)[0].telegraph_remaining_ms,800);
    p.advance(20799,[{id:'v',x:6000,y:6500}],[],()=>hits++);assert.equal(hits,0);assert.equal(p.view(origin,1000)[0].aim_x,1);
    p.advance(20800,[{id:'v',x:6000,y:6500}],[],()=>hits++);assert.equal(hits,0);assert.equal(p.view(origin,1000)[0].state,'recover');
    p.advance(21999,[{id:'v',x:6500,y:6000}],[],()=>hits++);assert.equal(p.view(origin,1000)[0].state,'recover');
    p.advance(22000,[{id:'v',x:6500,y:6000}],[],()=>hits++);assert.equal(p.view(origin,1000)[0].state,'telegraph');
});
test('one victim cannot be eliminated twice by simultaneous patrol attacks; no target data in public view',()=>{
    const p=new Patrols([origin]);const hits:string[]=[];const actors=[{id:'private-player',x:6500,y:6000}];
    p.advance(20000,actors,[],id=>hits.push(id));p.advance(20800,actors,[],id=>hits.push(id));assert.deepEqual(hits,['private-player']);
    const snapshot=p.view(origin,10000);assert.ok(!JSON.stringify(snapshot).includes('private-player'));snapshot[0].x=-100;
    assert.ok(p.view(origin,10000)[0].x>=0);
});
test('7-grid wall-occluded perception and four-second last-point investigation',()=>{
    const wall=new Patrols([{x:17000,y:3000}]);wall.advance(20000,[{id:'v',x:19000,y:3000}],[],()=>assert.fail());
    assert.equal(wall.view({x:17000,y:3000},7000)[0].state,'patrol');assert.equal(wall.view({x:19000,y:3000},7000).length,0);
    const p=new Patrols([origin]);p.advance(20000,[{id:'v',x:10000,y:6000}],[],()=>assert.fail());
    assert.equal(p.view(origin,10000)[0].state,'chase');assert.equal(p.view(origin,10000)[0].x,6205);
    p.advance(20050,[],[],()=>assert.fail());assert.equal(p.view(origin,10000)[0].state,'investigate');
    p.advance(24000,[],[],()=>assert.fail());assert.equal(p.view(origin,10000)[0].state,'patrol');
});
test('static navigation reaches every room via collision-safe segments without teleporting',()=>{
    for(const room of map.rooms){const goal={x:room.x+9000,y:room.y+9000};let prior={x:9000,y:9000};const path=route(prior,goal);assert.ok(path.length>0);
        for(const point of path){assert.ok(clearPath(prior,point),room.id);prior=point;}assert.deepEqual(prior,goal);}
    const p=new Patrols([{x:17000,y:3000},{x:19000,y:3000}]);let previous=p.view(origin,100000)[0];
    for(let t=20000;t<25000;t+=50){p.advance(t,[],[],()=>assert.fail());const current=p.view({x:17000,y:3000},100000)[0];if(current&&previous){assert.ok(Math.hypot(current.x-previous.x,current.y-previous.y)<=127);assert.ok(clearPath(previous,current));}if(current)previous=current;}
});
test('completed hiding is never passed as an AI target; entrance remains vulnerable',()=>{
    const g=new Gameplay(['v'],'seed',new Movement(['v'],[{x:3000,y:3000}]),{},new Patrols([{x:3500,y:3000}]));
    g.advance(19000);assert.equal(g.action('v',{type:'action.interact',seq:1,payload:{target_id:'A-1',phase:'begin'}},19000),'OK');g.advance(19400);
    g.advance(20000);assert.equal(g.view('v').gameplay.self.hide_state,'hidden');assert.ok(g.view('v').gameplay.npcs.every(n=>n.state==='patrol'));
    g.advance(20800);assert.equal(g.view('v').gameplay.self.health,3);
    const entry=new Gameplay(['v'],'seed',new Movement(['v'],[{x:3000,y:3000}]),{},new Patrols([{x:3500,y:3000}]));
    entry.advance(20000);entry.advance(20500);entry.action('v',{type:'action.interact',seq:1,payload:{target_id:'A-1',phase:'begin'}},20500);
    entry.advance(20800);assert.equal(entry.view('v').gameplay.self.alive,false);assert.equal(entry.view('v').gameplay.self.hide_state,'none');
});
test('NPC elimination ignores stone/protection, attributes last hit, drops remaining inventory once without extra health',()=>{
    const ids=['a','b'];const probe=new Gameplay(ids,'seed');probe.advance(20000);const attacker=ids.find(id=>probe.view(id).gameplay.self.role==='pursuer')!,victim=ids.find(id=>id!==attacker)!;
    const g=new Gameplay(ids,'seed',new Movement(ids,ids.map(id=>({x:id===attacker?6000:6700,y:6000}))),{[victim]:{memory:10,items:[{id:'relic-1',kind:'relic'},{id:'story-1',kind:'story'}]}},new Patrols([{x:7100,y:6000}]));
    g.advance(22000);assert.equal(g.action(attacker,{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:1000,aim_y:0}},22000),'OK');g.advance(22300);
    assert.equal(g.view(victim).gameplay.self.health,2);assert.ok(g.view(victim).gameplay.self.protection_remaining_ms>0);
    g.advance(22800);assert.equal(g.view(victim).gameplay.self.alive,false);
    const events=g.view(victim).gameplay.events,death=events.filter(e=>e.type==='actor.eliminated');assert.equal(death.length,1);assert.equal(death[0].data.attacker_id,attacker);assert.equal(death[0].data.reason,'patrol');
    const drops=events.filter(e=>e.type==='item.spawned');assert.equal(drops.filter(e=>e.data.kind==='health').length,1);assert.equal(drops.filter(e=>e.data.kind==='memory').reduce((n,e)=>n+Number(e.data.amount),0),10);
    assert.equal(drops.filter(e=>e.data.instance_id==='relic-1').length,1);assert.equal(drops.filter(e=>e.data.instance_id==='story-1').length,1);
    g.advance(25000);assert.equal(g.view(victim).gameplay.events.filter(e=>e.type==='actor.eliminated').length,1);
});
test('movement at attack deadline is applied before NPC damage and can exit the locked range',()=>{
    const g=new Gameplay(['v'],'seed',new Movement(['v'],[{x:7200,y:6000}]),{},new Patrols([origin]));
    g.advance(20000);assert.equal(g.view('v').gameplay.npcs[0].state,'telegraph');
    g.input('v',{type:'move',seq:1,x:0,y:1},20799);g.advance(20800);
    assert.equal(g.view('v').gameplay.self.alive,true);assert.equal(g.view('v').motion.self.y,6180);
});
test('indirect attribution expires after four seconds and never fabricates credit without player damage',()=>{
    class Scheduled extends Patrols {
        advance(now:number,actors:any,footprints:any,eliminate:(id:string,source:string)=>void){if(now>=this.when)eliminate(this.victim,'patrol-1');}
        private victim:string;private when:number;
        constructor(victim:string,when:number){super();this.victim=victim;this.when=when;}
    }
    // Avoid TS parameter properties: the runtime uses type stripping only.
    for(const age of [4000,4001]){
        const ids=['a','b'],probe=new Gameplay(ids,'seed');probe.advance(20000);const a=ids.find(id=>probe.view(id).gameplay.self.role==='pursuer')!,v=ids.find(id=>id!==a)!;
        const g=new Gameplay(ids,'seed',new Movement(ids,ids.map(id=>({x:id===a?6000:6500,y:6000}))),{},new Scheduled(v,22300+age));
        g.advance(22000);g.action(a,{type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:1000,aim_y:0}},22000);g.advance(22300);g.advance(22300+age);
        const death=g.view(v).gameplay.events.find(e=>e.type==='actor.eliminated')!;assert.equal(death.data.attacker_id,age===4000?a:'');
    }
    const g=new Gameplay(['v'],'seed',undefined,{},new Scheduled('v',20000));g.advance(20000);
    assert.equal(g.view('v').gameplay.events.find(e=>e.type==='actor.eliminated')!.data.attacker_id,'');
    assert.equal(g.view('v').gameplay.events.filter(e=>e.type==='item.spawned').length,0);
});


test('approved Demo attack sounds respect seven-grid boundary and walls',()=>{
 for(const fixture of [
  {guard:{x:6000,y:6000},sound:{x:13000,y:6000},heard:true},
  {guard:{x:6000,y:6000},sound:{x:13001,y:6000},heard:false},
  {guard:{x:17400,y:6000},sound:{x:18600,y:6000},heard:false}
 ]){
  const p=new Patrols([fixture.guard]);p.advance(22000,[],[],()=>{});
  p.hearAttack(fixture.sound,22000);p.advance(22050,[],[],()=>{});
  assert.equal(p.view(fixture.guard,8000)[0].state,fixture.heard?'investigate':'patrol');
 }
});

test('sound copies a location, forgets after four seconds and is ignored after retirement',()=>{
 const origin={x:6000,y:6000},sound={x:6500,y:6000};const p=new Patrols([origin]);
 p.advance(22000,[],[],()=>{});p.hearAttack(sound,22000);sound.x=12000;
 for(let now=22050;now<=25950;now+=50)p.advance(now,[],[],()=>{});
 assert.equal(p.view(origin,8000)[0].x,6500);
 assert.equal(p.view(origin,8000)[0].state,'investigate');
 p.advance(26000,[],[],()=>{});assert.equal(p.view(origin,8000)[0].state,'patrol');
 p.advance(240000,[],[],()=>{});p.hearAttack(sound,240000);assert.deepEqual(p.view(origin,8000),[]);
});

test('only accepted attack intent emits sound; rejected or replayed attacks emit none',()=>{
 class Heard extends Patrols {sounds:{x:number;y:number}[]=[];hearAttack(p:{x:number;y:number},now:number){this.sounds.push({...p});super.hearAttack(p,now);}}
 const p=new Heard(),g=new Gameplay(['a','b'],'seed',undefined,{},p);g.advance(22000);
 const id=['a','b'].find(id=>g.view(id).gameplay.self.role==='pursuer')!;
 const message={type:'action.attack',seq:1,payload:{role_epoch:1,aim_x:1000,aim_y:0}};
 assert.equal(g.action(id,message,22000),'OK');assert.equal(p.sounds.length,1);
 assert.equal(g.action(id,message,22000),'ACTION_ALREADY_PROCESSED');
 assert.equal(g.action(id,{...message,seq:2},22000),'ACTOR_BUSY');assert.equal(p.sounds.length,1);
 assert.deepEqual(p.sounds[0],{x:g.view(id).motion.self.x,y:g.view(id).motion.self.y});
});
