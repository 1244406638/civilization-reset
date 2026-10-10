import test from 'node:test';
import assert from 'node:assert/strict';
import {Gameplay} from '../room/gameplay.ts';
import {FinalBoss} from '../room/final-boss.ts';
import {Movement} from '../room/movement.ts';
import {RoomMap as map} from '../shared/map-generated.ts';
const noop=()=>{};
function tracked(){for(let i=0;i<100;i++){const g=new Gameplay(['a','b'],String(i),new Movement(['a','b'],[{x:3000,y:3000},{x:21000,y:3000}]),{a:{memory:0,items:[{id:'story-a',kind:'story'}]}}, {advance:noop,view:()=>[]} as any);g.advance(20000);if(g.view('a').gameplay.rule_id==='R004')return g;}throw Error('No R004 seed');}
// Internal assertions inspect the server-only queue; no debug endpoint is added.
test('R004 samples at 12s, includes hidden carriers, excludes offline and never leaks queues',()=>{
 const g=tracked(),boss=(g as any).boss;
 g.advance(31999);assert.deepEqual(boss.memoryRooms,[]);
 (g as any).actors.get('a').hidden=true;
 g.advance(32000);assert.deepEqual(boss.memoryRooms,['A']);
 const snapshot=JSON.stringify(g.view('b'));assert.ok(!snapshot.includes('memoryRooms'));assert.ok(!snapshot.includes('story-a'));
 g.disconnect('a',33000);g.advance(44000);assert.deepEqual(boss.memoryRooms,[]);
});
test('R004 replaces sampled rooms, ignores dropped stories, stops on final rule and freeze',()=>{
 const g=tracked(),boss=(g as any).boss;
 g.advance(32000);assert.deepEqual(boss.memoryRooms,['A']);
 (g as any).actors.get('a').inventory.items=[];
 g.advance(44000);assert.deepEqual(boss.memoryRooms,[]);
 (g as any).actors.get('b').inventory.items=[{id:'story-b',kind:'story'}];
 g.advance(56000);assert.deepEqual(boss.memoryRooms,['B']);
 g.advance(240000);assert.equal(g.view('a').gameplay.rule_id,'R000');assert.deepEqual(boss.memoryRooms,['B']);
 g.advance(300000);assert.deepEqual(boss.memoryRooms,['B']);
});
test('Boss investigates only latest valid room once after entry; late updates ignored',()=>{
 const b=new FinalBoss('memory-demo',[],'B001');
 b.rememberRooms(['A']);b.rememberRooms(['B','B','invalid']);
 b.advance(240000,[],[],[],noop,noop);b.rememberRooms(['C']);
 b.advance(242000,[],[],[],noop,noop);
 const room=map.rooms.find(r=>r.id==='B')!;
 assert.deepEqual((b as any).destination,{x:room.x+room.w/2,y:room.y+room.h/2});
 assert.deepEqual((b as any).memoryRooms,[]);
 const before={...(b as any).position};b.advance(300000,[],[],[],noop,noop,true);assert.deepEqual((b as any).position,before);
});
