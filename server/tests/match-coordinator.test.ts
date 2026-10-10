import test from 'node:test';
import assert from 'node:assert/strict';
import { MatchCoordinator } from '../room/match-coordinator.ts';
import type { Pool } from '../room/match-coordinator.ts';
import { RoundTimeline } from '../room/round-timeline.ts';
const pool: Pool={worldId:'world',mapId:'M001',clientCompatibility:'client-1',protocolVersion:'round-1',rulesVersion:'fd1-baseline-1',contentVersion:'content-1'};
test('published content change cannot replace a running pool through authoritative 300 second freeze',()=>{
 const x=setup(),oldPool={...pool,contentVersion:'release-old'},newPool={...pool,contentVersion:'release-new'};
 const old=x.create('old-player',oldPool);x.at(5000);const oldRoom=x.service.read('old-player',old.id).matchId!;
 x.service.markLoading('old-player',old.id);x.service.ready('old-player',old.id,oldPool);
 let elapsed=0;const timeline=new RoundTimeline(()=>elapsed);
 const next=x.create('new-player',newPool);x.at(10000);const newRoom=x.service.read('new-player',next.id).matchId!;
 assert.notEqual(newRoom,oldRoom);assert.equal(x.service.room('new-player',newRoom).pool.contentVersion,'release-new');
 assert.equal(x.service.room('old-player',oldRoom).pool.contentVersion,'release-old');
 elapsed=300000;assert.equal(timeline.advance().phase,'frozen');x.at(305000);x.service.finish(oldRoom);
 const finished=x.service.room('old-player',oldRoom);assert.equal(finished.status,'finished');assert.equal(finished.pool.contentVersion,'release-old');assert.equal(finished.pool.rulesVersion,oldPool.rulesVersion);
});
function setup(){let now=100;const service=new MatchCoordinator(()=>now,()=> 'server-seed');return {service,at(ms:number){now=100+ms;service.tick();},set(ms:number){now=ms;},create(id:string,p:Pool=pool){return service.create({playerId:id,pool:p,appearance:{outfit_id:'initial'}});}};}
test('five second boundary and one human plus 49 explicitly marked bots',()=>{
 const x=setup(),t=x.create('a');x.at(4999);assert.equal(x.service.read('a',t.id).status,'waiting');
 x.at(5000);const assigned=x.service.read('a',t.id);assert.equal(assigned.status,'assigned');assert.equal(assigned.deadlineAt,25100);
 assert.equal(x.service.markLoading('a',t.id).status,'loading');assert.equal(x.service.ready('a',t.id,pool).status,'started');
 const room=x.service.room('a',assigned.matchId!);assert.equal(room.seats.length,50);assert.equal(room.seats.filter(s=>s.isBot).length,49);assert.equal(room.seed,'server-seed');assert.equal(room.startedAt,5100);
});
test('duplicate create is single seat and conflicting pool rejected',()=>{
 const x=setup(),t=x.create('a');for(let i=0;i<100;i++)assert.equal(x.create('a').id,t.id);
 assert.throws(()=>x.create('a',{...pool,mapId:'M002'}),/ACTIVE_MATCH_EXISTS/);
 x.at(5000);x.service.ready('a',t.id,pool);assert.equal(x.service.room('a',x.service.read('a',t.id).matchId!).seats.filter(s=>!s.isBot).length,1);
});
test('50 human ceiling and overflow allocated separately',()=>{
 const x=setup();const tickets=Array.from({length:51},(_,i)=>x.create('p'+i));x.at(5000);
 const first=x.service.read('p0',tickets[0].id).matchId!,last=x.service.read('p50',tickets[50].id).matchId!;assert.notEqual(first,last);
 for(let i=0;i<50;i++)x.service.ready('p'+i,tickets[i].id,pool);
 assert.equal(x.service.room('p0',first).seats.filter(s=>!s.isBot).length,50);assert.equal(x.service.room('p50',last).status,'loading');
});
test('every compatibility dimension isolates a pool',()=>{
 for(const field of Object.keys(pool) as (keyof Pool)[]){const x=setup(),a=x.create('a'),b=x.create('b',{...pool,[field]:'different'});x.at(5000);assert.notEqual(x.service.read('a',a.id).matchId,x.service.read('b',b.id).matchId);}
});
test('twenty second deadline expires unready humans and fills bots',()=>{
 const x=setup(),a=x.create('a'),b=x.create('b');x.at(5000);x.service.ready('a',a.id,pool);
 x.at(24999);assert.equal(x.service.read('a',a.id).status,'ready');x.at(25000);
 assert.equal(x.service.read('b',b.id).status,'expired');const room=x.service.room('a',x.service.read('a',a.id).matchId!);assert.equal(room.status,'started');assert.equal(room.seats.filter(s=>s.isBot).length,49);
 assert.throws(()=>x.service.ready('b',b.id,pool),/MATCH_NOT_ACTIVE/);assert.notEqual(x.create('b').id,b.id);
});
test('zero ready humans cancel room and late readiness cannot revive it',()=>{
 const x=setup(),a=x.create('a');x.at(5000);const room=x.service.read('a',a.id).matchId!;x.at(25000);
 assert.equal(x.service.room('a',room).status,'cancelled');assert.equal(x.service.room('a',room).seats.length,0);assert.throws(()=>x.service.ready('a',a.id,pool),/MATCH_NOT_ACTIVE/);
});
test('waiting cancellation is idempotent; assignment boundary requires leave',()=>{
 const x=setup(),a=x.create('a');assert.equal(x.service.cancel('a',a.id).status,'cancelled');assert.equal(x.service.cancel('a',a.id).status,'cancelled');
 const b=x.create('a');x.at(5000);assert.throws(()=>x.service.cancel('a',b.id),/MATCH_ALREADY_ASSIGNED/);
 const room=x.service.read('a',b.id).matchId!;assert.equal(x.service.leave('a',b.id).status,'cancelled');assert.equal(x.service.room('a',room).status,'cancelled');
});
test('leaving one loading participant can start all remaining ready humans',()=>{
 const x=setup(),a=x.create('a'),b=x.create('b');x.at(5000);x.service.ready('a',a.id,pool);x.service.leave('b',b.id);
 assert.equal(x.service.read('a',a.id).status,'started');assert.equal(x.service.read('b',b.id).status,'cancelled');
});
test('wrong loaded versions and foreign ownership never ready a seat',()=>{
 const x=setup(),a=x.create('a');x.at(5000);
 for(const f of ['mapId','protocolVersion','rulesVersion','contentVersion'])assert.throws(()=>x.service.ready('a',a.id,{...pool,[f]:'wrong'}),/LOADED_VERSION_MISMATCH/);
 assert.throws(()=>x.service.read('other',a.id),/TICKET_NOT_FOUND/);assert.throws(()=>x.service.cancel('other',a.id),/TICKET_NOT_FOUND/);
 assert.throws(()=>x.service.room('other',x.service.read('a',a.id).matchId!),/ROOM_NOT_FOUND/);assert.equal(x.service.read('a',a.id).status,'assigned');
});
test('disconnect/abandon keep frozen seats; abandon releases only its active ticket',()=>{
 const x=setup(),a=x.create('a');x.at(5000);x.service.ready('a',a.id,pool);const id=x.service.read('a',a.id).matchId!;const frozen=x.service.room('a',id);
 x.service.disconnect('a',a.id);x.service.leave('a',a.id);x.service.leave('a',a.id);assert.deepEqual(x.service.room('a',id).seats,frozen.seats);assert.deepEqual(x.service.room('a',id).abandoned,['a']);const next=x.create('a');assert.notEqual(next.id,a.id);
 const b=x.create('b');assert.equal(b.matchId,null);x.service.finish(id);x.service.finish(id);assert.equal(x.create('a').id,next.id);
});
test('returned tickets, input appearance and room snapshots cannot mutate authority',()=>{
 const x=setup();const input={playerId:'a',pool:{...pool},appearance:{outfit_id:'original'}};const ticket=x.service.create(input);input.appearance.outfit_id='changed';ticket.appearance.outfit_id='forged';ticket.pool.mapId='wrong';
 x.at(5000);x.service.ready('a',ticket.id,pool);const id=x.service.read('a',ticket.id).matchId!;const room=x.service.room('a',id);room.seats[0].appearance.outfit_id='bad';room.seats.length=0;room.pool.mapId='changed';
 const actual=x.service.room('a',id);assert.equal(actual.seats.length,50);assert.equal(actual.seats[0].appearance.outfit_id,'original');assert.equal(actual.pool.mapId,'M001');
});
test('bad clock and malformed applicants are rejected before allocation',()=>{
 assert.throws(()=>new MatchCoordinator(()=>NaN),/INVALID_SERVER_CLOCK/);const x=setup();x.set(99);assert.throws(()=>x.service.tick(),/INVALID_SERVER_CLOCK/);
 const y=setup();assert.throws(()=>y.create(''),/INVALID_APPLICANT/);assert.throws(()=>y.create('a',{...pool,mapId:''}),/INVALID_APPLICANT/);
});

test('late arrival joins the current collection window but not an assigned room',()=>{
 const x=setup(),a=x.create('a');x.at(4999);const b=x.create('b');assert.equal(b.deadlineAt,a.deadlineAt);x.at(5000);
 assert.equal(x.service.read('a',a.id).matchId,x.service.read('b',b.id).matchId);const c=x.create('c');assert.equal(c.status,'waiting');assert.equal(c.deadlineAt,10100);
});
test('seed failure leaves applicants recoverable and finish cannot release loading slots',()=>{
 let now=0,valid=false;const c=new MatchCoordinator(()=>now,()=>valid?'seed':'');const a=c.create({playerId:'a',pool,appearance:{}});now=5000;
 assert.throws(()=>c.tick(),/INVALID_SERVER_SEED/);valid=true;const t=c.read('a',a.id);assert.equal(t.status,'assigned');assert.throws(()=>c.finish(t.matchId!),/ROOM_NOT_STARTED/);assert.equal(c.create({playerId:'a',pool,appearance:{}}).id,a.id);
});

test('candidate summary follows real membership and allocation without exposing identities',()=>{
 const x=setup(),a=x.create('a');const initial=x.service.summary('a',a.id)!;
 assert.equal(initial.human_slots,1);assert.equal(initial.bot_slots,0);assert.equal(initial.phase,'queued');
 assert.equal(x.service.summary('a',a.id)!.revision,initial.revision);
 const b=x.create('b');const next=x.service.summary('a',a.id)!;assert.equal(next.human_slots,2);assert.ok(next.revision>initial.revision);
 x.service.cancel('b',b.id);assert.equal(x.service.summary('b',b.id),null);assert.equal(x.service.summary('a',a.id)!.human_slots,1);
 x.at(5000);const locked=x.service.summary('a',a.id)!;assert.equal(locked.phase,'allocated');assert.equal(locked.human_slots,1);assert.equal(locked.bot_slots,49);assert.equal(locked.can_cancel,false);
 const seats=x.service.room('a',x.service.read('a',a.id).matchId!).seats;
 assert.ok(seats.filter(s=>s.isBot).every(s=>['appearance_male_01','appearance_female_01'].includes(s.appearance.base_avatar_id)));
});


test('loading departures update roster and summary immediately without starting unready humans',()=>{
 const x=setup(),a=x.create('a'),b=x.create('b'),c=x.create('c');x.at(5000);
 const id=x.service.read('a',a.id).matchId!;
 x.service.ready('a',a.id,pool);const before=x.service.summary('a',a.id)!;
 x.service.leave('b',b.id);
 const loading=x.service.room('a',id),summary=x.service.summary('a',a.id)!;
 assert.equal(loading.status,'loading');assert.equal(loading.seats.length,50);
 assert.deepEqual(loading.seats.filter(s=>!s.isBot).map(s=>s.actorId),['a','c']);
 assert.equal(summary.human_slots,2);assert.equal(summary.bot_slots,48);assert.ok(summary.revision>before.revision);
 assert.equal(x.service.current('b'),null);assert.equal(x.service.read('c',c.id).status,'assigned');
 assert.equal(loading.deadlineAt,25100);
 x.service.ready('c',c.id,pool);const frozen=x.service.room('a',id);
 x.service.disconnect('a',a.id);x.service.disconnect('c',c.id);x.at(10000);
 assert.deepEqual(x.service.room('a',id),frozen);
 assert.equal(x.create('a').id,a.id);assert.equal(x.service.current('c')!.id,c.id);
 const late=x.create('late');assert.equal(late.status,'waiting');assert.equal(late.matchId,null);
});

test('all loading departures cancel room and remove every provisional bot',()=>{
 const x=setup(),a=x.create('a'),b=x.create('b');x.at(5000);const id=x.service.read('a',a.id).matchId!;
 x.service.leave('a',a.id);assert.equal(x.service.room('b',id).seats.filter(s=>!s.isBot).length,1);
 x.service.leave('b',b.id);const room=x.service.room('b',id);
 assert.equal(room.status,'cancelled');assert.deepEqual(room.seats,[]);assert.equal(room.startedAt,null);
 assert.equal(x.service.current('a'),null);assert.equal(x.service.current('b'),null);
});
