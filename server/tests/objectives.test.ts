import test from 'node:test';
import assert from 'node:assert/strict';
import { Objectives,roomDistance } from '../room/objectives.ts';
import type { ObjectiveActor } from '../room/objectives.ts';
import { Gameplay } from '../room/gameplay.ts';
import { Movement } from '../room/movement.ts';
import { Patrols } from '../room/patrol.ts';
const actors=(count=50):ObjectiveActor[]=>Array.from({length:count},(_,i)=>({id:'a'+i,alive:true,role:i<8?'pursuer':'survivor',x:6000,y:6000,items:[],name:'玩家'+i,appearance:'appearance_male_01',isBot:i>0}));
function system(seed='s',count=50){const a=actors(count),events:any[]=[];const o=new Objectives(seed,(type,now,who,data)=>events.push({type,now,who,data}));o.assign(20000,a);return {o,a,events};}
test('submission points publish exactly at 180 seconds and remain available without leaking early',()=>{
    const {o}=system();assert.deepEqual(o.submitPoints(179999),[]);
    const points=o.submitPoints(180000);assert.equal(points.length,2);
    assert.ok(roomDistance(points[0].room,points[1].room)>=3);
    assert.deepEqual(o.submitPoints(189000),points);
    points[0].room='tampered';assert.notEqual(o.submitPoints(189000)[0].room,'tampered');
});
test('50-seat allocation is4/16/16/14, balanced variants, unique non-self hunt targets, own-private snapshots',()=>{
    const {o,a}=system(),values=a.map(p=>o.view(p.id,20000).objective!);
    assert.deepEqual(['O001','O002','O003','O004'].map(t=>values.filter(v=>v.type===t).length),[4,16,16,14]);
    const hunts=values.filter(v=>v.type==='O001');assert.equal(new Set(hunts.map(v=>v.target_actor_id)).size,4);
    for(const p of a){const v=o.view(p.id,20000).objective!;if(v.type==='O001'){assert.equal(p.role,'pursuer');assert.notEqual(v.target_actor_id,p.id);assert.equal('role' in v,false);assert.equal('x' in v,false);}
        if(v.type==='O004'){assert.ok(!v.survey_room_ids.includes('A'));assert.ok(roomDistance(...v.survey_room_ids as [string,string])>=2);}}
    assert.deepEqual(['RV01','RV02','RV03'].map(v=>values.filter(o=>o.target_variant_id===v).length).sort(),[5,5,6]);
    values[0].state='accepted';assert.notEqual(o.view(a[0].id,20000).objective!.state,'accepted');
});
test('reduced rosters honor capacity formula; role changes never reassign objectives',()=>{
    for(const n of [0,1,2,7,21]){const {o,a}=system('small',n);const before=a.map(p=>o.view(p.id,20000).objective!.objective_id);a.forEach(p=>p.role='survivor');o.assign(80000,a);o.advance(80000,a);
        assert.deepEqual(a.map(p=>o.view(p.id,80000).objective!.objective_id),before);assert.equal(a.filter(p=>o.view(p.id,80000).objective!.type==='O001').length,Math.min(Math.ceil(n*.08),Math.min(8,n),Math.max(0,n-1)));}
});
test('last effective killer completes hunt; one retarget then survey;160 boundary preserves completed kill',()=>{
    for(const credited of [true,false]){const {o,a}=system();const hunter=a.find(p=>o.view(p.id,20000).objective!.type==='O001')!,target=o.view(hunter.id,20000).objective!.target_actor_id;
        a.find(p=>p.id===target)!.alive=false;if(credited)o.recordElimination(target,hunter.id);o.advance(160000,a);
        assert.equal(o.view(hunter.id,160000).objective!.type,credited?'O001':'O004');assert.equal(o.view(hunter.id,160000).objective!.state,credited?'ready':'active');}
    const {o,a}=system(),hunter=a.find(p=>o.view(p.id,20000).objective!.type==='O001')!;
    const first=o.view(hunter.id,20000).objective!.target_actor_id;a.find(p=>p.id===first)!.alive=false;o.advance(40000,a);
    const second=o.view(hunter.id,40000).objective!.target_actor_id;assert.notEqual(first,second);a.find(p=>p.id===second)!.alive=false;o.advance(41000,a);assert.equal(o.view(hunter.id,41000).objective!.type,'O004');
});
test('hunt hint warns only target, exposes room for4s to hunter, never coordinates',()=>{
    const {o,a,events}=system(),hunter=a.find(p=>o.view(p.id,20000).objective!.type==='O001')!,target=o.view(hunter.id,20000).objective!.target_actor_id;
    o.advance(45000,a);assert.equal(o.view(target,45000).hunt_warning,5000);o.advance(50000,a);
    assert.deepEqual(o.view(hunter.id,50000).hunt_hint,{room:'A',expires:54000});assert.equal(o.view(hunter.id,54000).hunt_hint,null);
    const hint=events.find(e=>e.type==='hunt.room_hint'&&e.who.includes(hunter.id));assert.deepEqual(hint.who,[hunter.id]);assert.ok(!JSON.stringify(hint.data).includes('target_actor'));assert.equal(hint.data.x,undefined);
});
test('room hint is invalidated by retarget between warning and hint',()=>{
    const {o,a}=system(),h=a.find(p=>o.view(p.id,20000).objective!.type==='O001')!;o.advance(45000,a);a.find(p=>p.id===o.view(h.id,45000).objective!.target_actor_id)!.alive=false;o.advance(48000,a);o.advance(50000,a);assert.equal(o.view(h.id,50000).hunt_hint,null);
});
test('inventory progress counts simultaneous unique instances and can regress until accepted',()=>{
    const {o,a}=system(),p=a.find(p=>o.view(p.id,20000).objective!.type==='O003')!;
    p.items=[{id:'one',kind:'box'},{id:'one',kind:'box'},{id:'two',kind:'box'}];o.refresh(30000,a);assert.equal(o.view(p.id,30000).objective!.current_count,2);
    p.items=[{id:'one',kind:'box'},{id:'two',kind:'box'},{id:'three',kind:'box'}];o.refresh(30100,a);assert.equal(o.view(p.id,30100).objective!.state,'ready');
    p.items=p.items.slice(1);o.refresh(30200,a);assert.equal(o.view(p.id,30200).objective!.state,'active');
});
test('survey uses separate records, no repeats; submit points remain secret until180 and are3 links apart',()=>{
    const {o,a}=system(),p=a.find(p=>o.view(p.id,20000).objective!.type==='O004')!;const points=o.surveyPoints(p.id);
    assert.equal(o.finishSurvey(p.id,points[0].id,30000),true);assert.equal(o.finishSurvey(p.id,points[0].id,31000),false);assert.equal(o.finishSurvey(p.id,points[1].id,40000),true);
    assert.equal(o.view(p.id,40000).objective!.state,'ready');assert.deepEqual(o.submitPoints(179999),[]);const submits=o.submitPoints(180000);assert.equal(submits.length,2);assert.ok(roomDistance(submits[0].room,submits[1].room)>=3);
    assert.equal(o.accept(p.id,p,179999),null);assert.deepEqual(o.accept(p.id,p,183000),[]);p.alive=false;o.refresh(184000,a);assert.equal(o.view(p.id,184000).objective!.state,'accepted');assert.equal(o.accept(p.id,p,184000),null);
});
test('anti-idle survives2s cross-door, resets only after3s, provides room-only clues and repeated warnings',()=>{
    const {o,a,events}=system('idle',1),p=a[0];o.advance(50000,a);assert.equal(o.view(p.id,50000).idle_warning,5000);
    p.x=24000;o.advance(51000,a);p.x=6000;o.advance(53000,a);o.advance(55000,a);assert.deepEqual(o.aiClues(55000),[{room:'A'}]);assert.deepEqual(o.aiClues(59000),[]);
    o.advance(65000,a);assert.equal(o.view(p.id,65000).idle_warning,5000);assert.equal(events.filter(e=>e.type==='idle.warning').length,2);
    p.x=24000;o.advance(66000,a);o.advance(69000,a);assert.equal(o.view(p.id,69000).idle_warning,0);o.advance(99000,a);assert.equal(o.view(p.id,99000).idle_warning,5000);o.advance(104000,a);assert.deepEqual(o.aiClues(104000),[{room:'B'}]);
});
class NoPatrol extends Patrols {advance(){} }
function submitGame(){
    const ids=Array.from({length:20},(_,i)=>'a'+i),seed='submit';const probe=new Gameplay(ids,seed,undefined,{},new NoPatrol());probe.advance(20000);
    const id=ids.find(id=>probe.view(id).gameplay.self.objective?.type==='O002')!,variant=probe.view(id).gameplay.self.objective!.target_variant_id;
    probe.advance(180000);const point=probe.view(id).gameplay.submit_points[0];
    const g=new Gameplay(ids,seed,new Movement(ids,ids.map(()=>({x:point.x,y:point.y}))),{[id]:{memory:0,items:[{id:'proof',kind:'relic',variant}]}},new NoPatrol());g.advance(20000);g.advance(180000);return {g,id,point};
}
test('real authority submits over3s, consumes exact proof once, retains accepted proof',()=>{
    const {g,id,point}=submitGame();assert.equal(g.context(id)!.kind,'submit');assert.equal(g.action(id,{type:'action.interact',seq:1,payload:{target_id:point.id,phase:'begin'}},180000),'OK');g.advance(182999);assert.equal(g.view(id).gameplay.self.objective!.state,'ready');g.advance(183000);
    assert.equal(g.view(id).gameplay.self.objective!.state,'accepted');assert.equal(g.view(id).gameplay.self.items.length,0);assert.equal(g.itemAudit().instances.find(i=>i.id==='proof')!.state,'consumed');
    assert.equal(g.action(id,{type:'action.interact',seq:2,payload:{target_id:point.id,phase:'begin'}},183000),'TARGET_CHANGED');
});
test('three box instances submit atomically and reconnect never restores consumed boxes',()=>{
    const ids=Array.from({length:20},(_,i)=>'a'+i),seed='box-submit';
    const probe=new Gameplay(ids,seed,undefined,{},new NoPatrol());probe.advance(20000);
    const id=ids.find(id=>probe.view(id).gameplay.self.objective?.type==='O003')!;assert.ok(id);
    probe.advance(180000);const point=probe.view(id).gameplay.submit_points[0];
    const boxes=['proof-1','proof-2','proof-3'].map(id=>({id,kind:'box' as const}));
    const g=new Gameplay(ids,seed,new Movement(ids,ids.map(()=>({x:point.x,y:point.y}))),{[id]:{memory:0,items:boxes}},new NoPatrol());
    g.advance(20000);g.advance(180000);assert.equal(g.view(id).gameplay.self.objective!.state,'ready');
    assert.equal(g.action(id,{type:'action.interact',seq:1,payload:{target_id:point.id,phase:'begin'}},180000),'OK');
    g.advance(182999);assert.equal(g.view(id).gameplay.self.items.length,3);
    g.advance(183000);const accepted=g.view(id).gameplay.self.objective!.accepted_tick;
    assert.equal(g.view(id).gameplay.self.objective!.state,'accepted');assert.equal(g.view(id).gameplay.self.items.length,0);
    for(const box of boxes)assert.equal(g.itemAudit().instances.find(i=>i.id===box.id)!.state,'consumed');
    g.disconnect(id,183050);g.reconnect(id,183100);
    assert.equal(g.view(id).gameplay.self.objective!.accepted_tick,accepted);assert.equal(g.view(id).gameplay.self.items.length,0);
    assert.equal(g.action(id,{type:'action.interact',seq:2,payload:{target_id:point.id,phase:'begin'}},183100),'TARGET_CHANGED');
});
test('movement/disconnect cancels submission and300s exact completion cannot consume proof',()=>{
    for(const reason of ['move','disconnect','freeze']){const {g,id,point}=submitGame();const start=reason==='freeze'?297000:180000;if(start>180000)g.advance(start);
        assert.equal(g.action(id,{type:'action.interact',seq:1,payload:{target_id:point.id,phase:'begin'}},start),'OK');
        if(reason==='move')g.input(id,{type:'move',seq:1,x:1,y:0},start+100);if(reason==='disconnect')g.disconnect(id,start+100);g.advance(start+3000);
        assert.notEqual(g.view(id).gameplay.self.objective!.state,'accepted');assert.equal(g.view(id).gameplay.self.items[0].id,'proof');}
});


test('dropping and picking the same box never accumulates count; accepted survives inventory loss',()=>{
 const {o,a}=system(),p=a.find(p=>o.view(p.id,20000).objective!.type==='O003')!;
 for(let n=0;n<4;n++){
  p.items=[{id:'same',kind:'box'}];o.refresh(30000+n*100,a);assert.equal(o.view(p.id,30000).objective!.current_count,1);
  p.items=[];o.refresh(30050+n*100,a);assert.equal(o.view(p.id,30050).objective!.current_count,0);
 }
 p.items=['same','second','third'].map(id=>({id,kind:'box'}));
 assert.deepEqual(o.accept(p.id,p,183000),['same','second','third']);
 p.items=[];p.alive=false;o.refresh(184000,a);assert.equal(o.view(p.id,184000).objective!.state,'accepted');
});
