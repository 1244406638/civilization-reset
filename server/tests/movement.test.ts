import test from 'node:test';
import assert from 'node:assert/strict';
import { Movement,walkable,lineOfSight } from '../room/movement.ts';
import { RoomMap as map } from '../shared/map-generated.ts';

test('all 50 spawns and 48 hiding points are valid and connected through 17 doors',()=>{
    assert.equal(map.links.length,17);assert.equal(map.spawns.length,50);assert.equal(map.hiding.length,48);
    assert.equal(new Set(map.spawns.map(p=>p.x+','+p.y)).size,50);
    const visited=new Set<string>(),queue=[[6,6]];
    while(queue.length){const [x,y]=queue.pop()!;const key=x+','+y;if(visited.has(key)||!walkable(x*1000,y*1000))continue;visited.add(key);
        for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]])queue.push([x+dx,y+dy]);}
    for(const p of [...map.spawns,...map.hiding])assert.ok(visited.has(p.x/1000+','+p.y/1000));
    for(const door of map.links){assert.ok(walkable(door.x,door.y));}
});
test('straight and diagonal travel both equal 3.6 grids in one second',()=>{
    for(const [x,y] of [[1,0],[1,1]]){const game=new Movement(['a']);
        for(let seq=1;seq<=20;seq++){game.input('a',{type:'move',seq,x,y},seq*50);game.advance(seq*50);}
        const p=game.view('a').self;assert.ok(Math.abs(Math.hypot(p.x-6000,p.y-6000)-3600)<1);
    }
});
test('wall collisions, boundary, and feet radius block tunneling',()=>{
    const game=new Movement(['a']);for(let seq=1;seq<=200;seq++){game.input('a',{type:'move',seq,x:1,y:0},seq*50);game.advance(seq*50);}
    const p=game.view('a').self;assert.ok(p.x<=18000-250-280&&p.x>17000);assert.ok(walkable(p.x,p.y));
    assert.equal(walkable(-1,6000),false);assert.equal(walkable(500,6000),false);assert.equal(walkable(NaN,0),false);
});
test('invalid, repeated and forged position inputs do not change authoritative state',()=>{
    const game=new Movement(['a']);const valid={type:'move',seq:1,x:1,y:0};assert.ok(game.input('a',valid,0));
    for(const bad of [valid,{...valid,seq:2,x:Infinity},{...valid,seq:2,x:2},{...valid,seq:2,position:999},{...valid,seq:NaN}])assert.equal(game.input('a',bad,0),false);
    assert.equal(game.input('unknown',{...valid,seq:2},0),false);assert.equal(game.view('a').self.x,6000);
});
test('timeout, disconnect and permanent freeze stop movement',()=>{
    const game=new Movement(['a']);game.input('a',{type:'move',seq:1,x:1,y:0},0);game.advance(300);assert.equal(game.view('a').self.x,6000);
    game.input('a',{type:'move',seq:2,x:1,y:0},400);game.stop('a');game.advance(450);assert.equal(game.view('a').self.x,6000);
    game.input('a',{type:'move',seq:3,x:1,y:0},500);game.advance(500,true);game.advance(550);assert.equal(game.view('a').self.x,6000);
    assert.equal(game.input('a',{type:'move',seq:4,x:1,y:0},600),false);
});
test('visible entities require both 8-grid distance and wall line of sight',()=>{
    const game=new Movement(Array.from({length:50},(_,i)=>String(i)));assert.ok(game.view('0').visible.length<49);
    assert.equal(lineOfSight(17000,6000,19000,6000),false);assert.equal(lineOfSight(17000,9000,19000,9000),true);
    assert.equal(lineOfSight(6000,6000,12000,6000),true);
});
test('players do not block each other and public positions are detached',()=>{
    const game=new Movement(['a','b']);for(let seq=1;seq<=40;seq++){game.input('a',{type:'move',seq,x:1,y:0},seq*50);game.advance(seq*50);}
    assert.ok(game.view('a').self.x>12000);const view=game.view('a');view.self.x=999999;assert.ok(game.view('a').self.x<18000);
});


test('fifty overlapping players cross the three-grid door without a player wall',()=>{
 const ids=Array.from({length:50},(_,i)=>'crowd-'+i);
 const game=new Movement(ids,ids.map(()=>({x:16000,y:9000})));
 for(let seq=1;seq<=30;seq++){for(const id of ids)game.input(id,{type:'move',seq,x:1,y:0},seq*50);game.advance(seq*50);}
 for(const id of ids){const p=game.position(id);assert.equal(p.x,21400);assert.equal(p.y,9000);assert.ok(walkable(p.x,p.y));}
});
