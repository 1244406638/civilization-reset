import test from 'node:test';
import assert from 'node:assert/strict';
import { RoundResults } from '../room/results.ts';
import { Gameplay } from '../room/gameplay.ts';
import { Patrols } from '../room/patrol.ts';
import { Movement } from '../room/movement.ts';
const fact=(extra={})=>({id:'a',alive:true,online:true,accepted:true,memory:30,stories:['C001','C001'],...extra});
test('five components cap at100; unique public nodes and first escape/real victims deduplicated',()=>{
 const r=new RoundResults('match',['a','human','human2']);for(let i=0;i<8;i++){r.publicTask('a','Q'+i);r.publicTask('a','Q'+i);}r.escape('a');r.escape('a');r.indirectKill('a','human');r.indirectKill('a','human');r.indirectKill('a','human2');r.indirectKill('a','bot');
 r.freeze([fact()]);const p=r.preview('a')!;assert.equal(p.outcome,'victory');assert.equal(p.score,100);assert.deepEqual(p.score_breakdown,{victory:40,objective:20,public_task:20,memory:10,trick:10});assert.equal(p.proposed_collection_coin_delta,'30');assert.deepEqual(p.proposed_codex_unlocks,['C001']);assert.equal(r.result('a').state,'pending');
});
test('alive without accepted is unqualified; offline or dead cannot win or propose rewards',()=>{
 for(const flags of [{accepted:false},{alive:false},{online:false}]){const r=new RoundResults('match',['a']);r.publicTask('a','Q1');r.freeze([fact(flags)]);const p=r.preview('a')!;
 assert.equal(p.outcome,'accepted' in flags?'survived_unqualified':'eliminated');assert.equal(p.score_breakdown.public_task,4);assert.equal(p.score_breakdown.victory,0);assert.equal(p.score_breakdown.memory,0);assert.equal(p.proposed_collection_coin_delta,'0');assert.deepEqual(p.proposed_codex_unlocks,[]);}
});
test('indirect bots/self/duplicate victims give no extra points; escape only once',()=>{
 const r=new RoundResults('match',['a','human']);r.indirectKill('a','bot');r.indirectKill('a','a');r.indirectKill('a','human');r.indirectKill('a','human');r.freeze([fact({accepted:false})]);assert.equal(r.preview('a')!.score_breakdown.trick,5);
});
test('freeze and ten repeated reads are immutable and return detached data; late facts ignored',()=>{
 const r=new RoundResults('match',['a']);assert.equal(r.result('a').phase,'round_active');r.freeze([fact()]);const original=r.preview('a');
 for(let i=0;i<10;i++){r.escape('a');r.publicTask('a','late'+i);r.freeze([fact({alive:false})]);assert.deepEqual(r.preview('a'),original);r.preview('a')!.score=999;}assert.equal(original!.digest.length,64);
});
class NoPatrol extends Patrols {advance(){} }
test('actual public interaction credited once and retained after elimination; result only after freeze',()=>{
 const g=new Gameplay(['a'],'public',new Movement(['a'],[{x:9000,y:9000}]),{},new NoPatrol());g.advance(0);
 assert.equal(g.action('a',{type:'action.interact',seq:1,payload:{target_id:'Q001',phase:'begin'}},0),'OK');g.advance(2000);g.eliminate('a','abandoned',2100);assert.equal(g.result('a').preview,null);g.advance(300000);
 const result=g.result('a').preview!;assert.equal(result.outcome,'eliminated');assert.equal(result.score_breakdown.public_task,4);assert.equal(result.proposed_collection_coin_delta,'0');assert.deepEqual(g.view('a').gameplay.result_preview,result);
});
test('freeze offline loses inside reconnect grace and later reconnect cannot rewrite digest',()=>{
 const g=new Gameplay(['a'],'offline',undefined,{},new NoPatrol());g.advance(299900);g.disconnect('a',299900);g.advance(300000);const before=g.result('a');assert.equal(before.preview!.outcome,'eliminated');g.reconnect('a',300100);g.advance(301000);assert.deepEqual(g.result('a'),before);
});
test('patrol escape requires2s continuous chase then return to patrol, not short chase or retirement',()=>{
 for(const span of [1999,2000]){const p=new Patrols([{x:6000,y:6000}]),escapes:string[]=[];const step=(now:number,seen:boolean)=>p.advance(now,seen?[{id:'a',x:12000,y:6000}]:[],[],()=>{},false,[],id=>escapes.push(id));
 step(20000,true);step(20000+span,true);step(20001+span,false);assert.equal(escapes.length,0);step(24000+span,false);assert.equal(escapes.includes('a'),span===2000);}
 const p=new Patrols([{x:6000,y:6000}]);let escaped=false;p.advance(20000,[{id:'a',x:12000,y:6000}],[],()=>{});p.advance(22000,[{id:'a',x:12000,y:6000}],[],()=>{});p.advance(240000,[],[],()=>{},false,[],()=>escaped=true);assert.equal(escaped,false);
});
test('changing chase target restarts the continuous chase threshold',()=>{
 const p=new Patrols([{x:6000,y:6000}]);const escapes:string[]=[];for(const [now,id] of [[20000,'a'],[21500,'b'],[22500,'b']] as const)p.advance(now,[{id,x:12000,y:6000}],[],()=>{});p.advance(26500,[],[],()=>{},false,[],id=>escapes.push(id));assert.deepEqual(escapes,[]);
});
