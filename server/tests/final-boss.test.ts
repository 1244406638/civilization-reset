import test from 'node:test';
import assert from 'node:assert/strict';
import { FinalBoss } from '../room/final-boss.ts';
import { Gameplay } from '../room/gameplay.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
import { clearPath,route } from '../room/patrol.ts';
import { walkable } from '../room/movement.ts';
const locate=(b:FinalBoss)=>map.spawns.flatMap(p=>b.view(p,1e9))[0];
const roomCounts=[{room:'A',count:1}];
const noop=()=>{};
test('development Gameplay uses approved doors, selects B003 and preserves destroyed snapshot state',()=>{
 const doors=map.decorative_doors.map(d=>({...d,kind:'decoration' as const}));
 const seed=Array.from({length:100},(_,i)=>'decoration-room-'+i).find(s=>new FinalBoss(s,doors).candidate==='B003')!;assert.ok(seed);
 const g=new Gameplay(['human'],seed);g.advance(240000);assert.equal(g.view('human').gameplay.boss_phase.candidate_id,'B003');
 assert.equal(g.view('human').gameplay.decorative_doors.length,12);g.advance(242000);g.advance(242950);assert.ok(g.view('human').gameplay.decorative_doors.every(d=>!d.destroyed));
 g.advance(243000);const snapshot=g.view('human').gameplay.decorative_doors;assert.equal(snapshot.filter(d=>d.destroyed).length,1);
 snapshot.forEach(d=>d.destroyed=false);assert.equal(g.view('human').gameplay.decorative_doors.filter(d=>d.destroyed).length,1);
 g.advance(300000);assert.equal(g.view('human').gameplay.decorative_doors.filter(d=>d.destroyed).length,1);
});
function enter(kind='B001'){const b=new FinalBoss('boss-test',[],kind);b.advance(240000,[],[],roomCounts,noop,noop);return b;}
function ray(p:{x:number;y:number},length=4500){return [{x:1,y:0},{x:-1,y:0},{x:0,y:1},{x:0,y:-1}].find(d=>clearPath(p,{x:p.x+d.x*length,y:p.y+d.y*length}))!;}
test('entry uses legal farthest spawn, 2s grace, room-only warnings and freeze',()=>{
 const b=new FinalBoss('seed');assert.equal(b.publicPhase().candidate_id,'');b.advance(239950,[],[],[],noop,noop);assert.equal(locate(b),undefined);
 const avoid=[map.spawns[0]];b.advance(240000,[],avoid,[],noop,noop);const p=locate(b);assert.ok(walkable(p.x,p.y));assert.equal(p.state,'enter');
 const max=Math.max(...[...map.spawns,...map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2})),...map.hiding].map(s=>Math.hypot(s.x-avoid[0].x,s.y-avoid[0].y)));assert.equal(Math.hypot(p.x-avoid[0].x,p.y-avoid[0].y),max);
 let kills=0;for(let n=240050;n<242000;n+=50)b.advance(n,[{id:'a',x:p.x,y:p.y}],[],[],()=>kills++,noop);assert.equal(kills,0);
 b.advance(248000,[],[],roomCounts,noop,noop);assert.equal(b.publicPhase().scan_warning_ms,2000);assert.ok(!JSON.stringify(b.publicPhase()).includes('count'));
 b.advance(250000,[],[],roomCounts,noop,noop);assert.equal(b.publicPhase().scan_warning_ms,0);
 b.advance(300000,[],[],[],()=>kills++,noop);assert.equal(locate(b),undefined);assert.equal(kills,0);
});
test('charge is locked, at most one hit, 1s tell and collision-safe travel',()=>{
 const b=enter(),p=locate(b),d=ray(p);assert.ok(d);const actors=[1,2].map((n)=>({id:'p'+n,x:p.x+d.x*n*1800,y:p.y+d.y*n*1800}));const hits:string[]=[];
 for(let n=240050;n<=244000;n+=50){b.advance(n,actors,[],[],id=>hits.push(id),noop);const v=locate(b);if(v)assert.ok(walkable(v.x,v.y));if(n<243000)assert.equal(hits.length,0);}
 assert.deepEqual(hits,['p1']);
});
test('moving out of charge corridor avoids hit; dedicated ability never attacks during search',()=>{
 const b=enter(),p=locate(b),d=ray(p);const a={id:'a',x:p.x+d.x*2000,y:p.y+d.y*2000};let hits=0;
 for(let n=240050;n<=245000;n+=50){if(n===242950){a.x=p.x-d.y*3000;a.y=p.y+d.x*3000;}b.advance(n,[a],[],[],()=>hits++,noop);}assert.equal(hits,0);
 const search=enter('B002'),s=locate(search),opened:string[]=[];let searchHits=0;
 for(let n=240050;n<=243950;n+=50)search.advance(n,[{id:'hidden-neighbour',x:s.x,y:s.y}],[],[],()=>searchHits++,id=>opened.push(id));
 assert.equal(opened.length,1);assert.equal(searchHits,0);assert.ok(map.hiding.some(h=>h.id===opened[0]));
});
test('search choice independent of occupancy; specials separated by 12s; chase cap retarget does not attack',()=>{
 const a=enter('B002'),b=enter('B002'),openedA:string[]=[],openedB:string[]=[],at:number[]=[];const pos=locate(a);
 for(let n=240050;n<=269000;n+=50){a.advance(n,[],[],[],noop,id=>{openedA.push(id);at.push(n);});b.advance(n,[],[],[],noop,id=>openedB.push(id));}
 assert.deepEqual(openedA,openedB);for(let i=1;i<at.length;i++)assert.ok(at[i]-at[i-1]>=12000);
 const c=enter('B002'),start=locate(c),d=ray(start);let saw=false;
 for(let n=240050;n<=255000;n+=50){const p=locate(c);const target={id:'a',x:p.x+d.x*3000,y:p.y+d.y*3000};c.advance(n,[target],[],[],noop,noop);if(c.publicPhase().state==='retarget')saw=true;}
 assert.ok(saw);
});
test('B003 requires explicit noncollision decoration whitelist and destroys only selected decoration',()=>{
 assert.throws(()=>new FinalBoss('a',[],'B003'),/UNAVAILABLE_BOSS/);assert.throws(()=>new FinalBoss('a',[{id:'wall',kind:'wall' as any,x:9000,y:8000}]),/INVALID/);
 const doors=map.decorative_doors.map(d=>({...d,kind:'decoration' as const}));const b=new FinalBoss('boss-test',doors,'B003');let kills=0;
 for(let n=240000;n<=243000;n+=50){b.advance(n,[],[],[],()=>kills++,noop);if(n<243000)assert.equal(b.decorativeDoors().filter(d=>d.destroyed).length,0);}
 assert.equal(b.decorativeDoors().filter(d=>d.destroyed).length,1);assert.equal(kills,0);assert.ok(b.decorativeDoors().every(d=>walkable(d.x,d.y)));
 const frozen=JSON.stringify(b.decorativeDoors());b.advance(300000,[],[],[],noop,noop);assert.equal(JSON.stringify(b.decorativeDoors()),frozen);
 assert.throws(()=>new FinalBoss('a',[{id:'task',kind:'decoration',x:9000,y:9000}]),/INVALID/);
 assert.throws(()=>new FinalBoss('a',[{id:'spawn',kind:'decoration',...map.spawns[0]}]),/INVALID/);
 const candidates=new Set(Array.from({length:100},(_,i)=>new FinalBoss('candidate'+i,doors).candidate));assert.deepEqual([...candidates].sort(),['B001','B002','B003']);
});
test('all candidate navigation uses connected collision-safe map routes',()=>{
 for(const room of map.rooms){const from=map.spawns[0],to={x:room.x+room.w/2,y:room.y+room.h/2};const points=route(from,to);assert.ok(points.length);let last=from;for(const p of points){assert.ok(clearPath(last,p));last=p as any;}}
});
test('ordinary cone locks its origin and aim and can be evaded during approved windup',()=>{
 for(const evade of [false,true]){const b=enter('B002'),p=locate(b),d=ray(p);const a={id:'a',x:p.x+d.x*600,y:p.y+d.y*600};let hits=0,told=false;
  for(let n=240050;n<=245000;n+=50){b.advance(n,[a],[],[],()=>hits++,noop);const v=locate(b);if(v?.state==='telegraph'&&!told){told=true;if(evade){a.x=p.x-d.x*600;a.y=p.y-d.y*600;}}}
  assert.ok(told);assert.equal(hits,evade?0:1);
 }
});


test('each candidate actually traverses every ordered room pair without crossing walls or exceeding speed',()=>{
 const doors=map.decorative_doors.map(d=>({...d,kind:'decoration' as const}));
 for(const candidate of ['B001','B002','B003'])for(const source of map.rooms)for(const target of map.rooms){
  const b=new FinalBoss('navigation-contract',doors,candidate);
  // Trusted navigation fixture: exercise actual movement independently of combat decisions.
  const nav=b as unknown as {position:{x:number;y:number};move(to:{x:number;y:number},dt:number):void};
  nav.position={x:source.x+source.w/2,y:source.y+source.h/2};
  const to={x:target.x+target.w/2,y:target.y+target.h/2};
  let steps=0;
  while(Math.hypot(nav.position.x-to.x,nav.position.y-to.y)>.01&&steps++<2000){
   const before={...nav.position};nav.move(to,50);
   assert.ok(clearPath(before,nav.position),candidate+' wall crossing');
   assert.ok(Math.hypot(nav.position.x-before.x,nav.position.y-before.y)<=300.000001,candidate+' speed');
  }
  assert.ok(Math.hypot(nav.position.x-to.x,nav.position.y-to.y)<=.01,candidate+' '+source.id+' -> '+target.id);
 }
});

test('all five scans warn exactly two seconds ahead and expose no room counts',()=>{
 const b=enter('B002');
 for(const second of [250,260,270,280,290]){
  for(const lead of [2001,2000,50,0]){
   b.advance(second*1000-lead,[],[],[{room:'A',count:17}],noop,noop);
   assert.equal(b.publicPhase().scan_warning_ms,lead<=2000?lead:0);
   assert.deepEqual(Object.keys(b.publicPhase()).sort(),['candidate_id','scan_warning_ms','state']);
  }
 }
});


test('anti-idle clues drive a room-center investigation and expire without exposing a player',()=>{
 const b=enter('B001'),p=locate(b);
 const room=map.rooms.find(r=>Math.hypot(r.x+r.w/2-p.x,r.y+r.h/2-p.y)>20000)!;
 b.advance(242000,[],[],[],noop,noop,false,[{room:room.id}]);
 const internals=b as unknown as {idleRoom:string;destination:{x:number;y:number}};
 assert.equal(internals.idleRoom,room.id);
 assert.deepEqual(internals.destination,{x:room.x+room.w/2,y:room.y+room.h/2});
 assert.equal('idleRoom' in b.publicPhase(),false);assert.equal('idleClues' in locate(b),false);
 b.advance(246000,[],[],[],noop,noop,false,[]);assert.equal(internals.idleRoom,'');
});

test('Gameplay forwards only currently valid room clues to final Boss',()=>{
 const g=new Gameplay(['human'],'idle-clue-integration');g.advance(240000);
 const boss=(g as any).boss as FinalBoss,original=boss.advance.bind(boss);let received:any[]=[];
 boss.advance=(...args:Parameters<FinalBoss['advance']>)=>{received=[...(args[7]??[])];original(...args);};
 g.advance(240050);assert.ok(received.length>0);
 for(const clue of received)assert.deepEqual(Object.keys(clue),['room']);
 g.advance(244000);assert.deepEqual(received,[]);
});
