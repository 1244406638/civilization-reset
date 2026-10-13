import test from 'node:test';
import assert from 'node:assert/strict';
import { ContributionEvidence,calculateContribution, type ContributionFact } from '../room/contribution.ts';
import { Movement,walkable } from '../room/movement.ts';
import { Gameplay } from '../room/gameplay.ts';
import { RoomMap } from '../shared/map-generated.ts';
import * as R from '../shared/rules-generated.ts';
const fact=(actor_id:string,extra:Partial<ContributionFact>={}):ContributionFact=>({actor_id,active_ms:30000,rooms:['A','B'],public_nodes:[],story_instances:[],victory:true,...extra});
test('no eligible effective winner means zero; failed helper is eligible only with activity',()=>{
 for(const f of [fact('a',{active_ms:29999}),fact('a',{victory:false}),fact('a',{rooms:['A']})])assert.equal(calculateContribution([f],new Set(['a'])).total,0);
 assert.equal(calculateContribution([fact('a')],new Set()).total,0);
 assert.equal(calculateContribution([fact('a',{rooms:['A'],public_nodes:['Q001']})],new Set(['a'])).total,1);
});
test('unique public progress and two different instances of same story reach seven',()=>{
 const a=fact('a',{public_nodes:R.RoundContent.nodes.slice(0,5).map(n=>n.id),story_instances:['story:1']});
 const b=fact('b',{public_nodes:R.RoundContent.nodes.slice(5).map(n=>n.id),story_instances:['story:2']});
 const result=calculateContribution([a,b],new Set(['a','b']));assert.equal(result.total,7);assert.deepEqual(result.allocations,{a:4,b:3});
});
test('failed helper can receive points; exhausted winner cannot trigger or add story',()=>{
 const a=fact('a',{victory:false,public_nodes:R.RoundContent.nodes.slice(0,5).map(n=>n.id)}),b=fact('b',{story_instances:['s1']});
 const r=calculateContribution([b,a],new Set(['a','b']));assert.equal(r.total,4);assert.deepEqual(r.allocations,{b:2,a:2});
 assert.equal(calculateContribution([b,a],new Set(['a'])).total,0);
});
test('conflicting node/story owners rejected and ordering does not change remainder assignment',()=>{
 assert.throws(()=>calculateContribution([fact('a',{public_nodes:['Q001']}),fact('b',{public_nodes:['Q001']})],new Set(['a','b'])));
 assert.throws(()=>calculateContribution([fact('a',{story_instances:['same']}),fact('b',{story_instances:['same']})],new Set(['a','b'])));
 assert.deepEqual(calculateContribution([fact('b'),fact('a')],new Set(['a','b'])).allocations,{b:0,a:1});
});
test('activity caps lag, deduplicates ticks, ignores bots, freezes immutably',()=>{
 const e=new ContributionEvidence(['a']);const room=RoomMap.rooms[0];
 for(let i=1;i<=600;i++){e.activity('a',i*50,50,room.x+2000,room.y+2000);e.activity('a',i*50,50,room.x+2000,room.y+2000);e.activity('bot',i*50,50,0,0);}
 e.publicTask('a','Q001');e.publicTask('a','Q001');let f=e.freeze([{id:'a',victory:true,stories:['s','s']}]);assert.equal(f.length,1);assert.equal(f[0].active_ms,30000);assert.equal(calculateContribution(f,new Set(['a'])).total,2);
 e.activity('a',50000,50000,0,0);f[0].active_ms=0;assert.equal(e.freeze([])[0].active_ms,30000);
 const lag=new ContributionEvidence(['a']);lag.activity('a',10000,10000,0,0);assert.equal(lag.freeze([])[0].active_ms,50);
});
test('gameplay counts actual movement but not zero input/disconnected/blocked movement',()=>{
 const g=new Gameplay(['a'],'activity');g.input('a',{type:'move',seq:1,x:0,y:0},0);
 for(let t=50;t<=1000;t+=50)g.advance(t);
 g.input('a',{type:'move',seq:2,x:1,y:0},1000);for(let t=1050;t<=1200;t+=50)g.advance(t);
 g.disconnect('a',1200);g.advance(1250);g.advance(300000,true);
 const f=g.contributionHandoff();assert.ok(f.facts[0].active_ms>0&&f.facts[0].active_ms<=200);assert.equal(f.calculation.total,0);assert.equal(f.scope,'development');
});

test('accepted direction into collision accrues no effective movement time',()=>{
 let point:{x:number;y:number}|undefined;
 for(let x=RoomMap.radius;x<RoomMap.width-RoomMap.radius;x+=100)if(walkable(x,RoomMap.spawns[0].y)&&!walkable(x+RoomMap.speed*RoomMap.tick_ms/1000,RoomMap.spawns[0].y)){point={x,y:RoomMap.spawns[0].y};break;}
 assert.ok(point);const g=new Gameplay(['a'],'blocked',new Movement(['a'],[point]));g.input('a',{type:'move',seq:1,x:1,y:0},0);g.advance(50);g.advance(300000,true);assert.equal(g.contributionHandoff().facts[0].active_ms,0);
});

test('fractional monotonic activity freezes as bounded integer milliseconds without rounding eligibility up',()=>{
 const e=new ContributionEvidence(['a']);for(let i=0;i<600;i++)e.activity('a',i*50+.25,49.999,1000,1000);
 const facts=e.freeze([{id:'a',victory:true,stories:[]}]);assert.equal(facts[0].active_ms,29999);assert(Number.isSafeInteger(facts[0].active_ms));
 assert.equal(calculateContribution(facts,new Set(['a'])).total,0);assert.deepEqual(e.freeze([]),facts);
 const exact=new ContributionEvidence(['a']);for(let i=0;i<600;i++)exact.activity('a',i*50+.25,50,1000,1000);
 assert.equal(exact.freeze([])[0].active_ms,30000);
});
