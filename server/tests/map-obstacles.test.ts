import test from 'node:test';
import assert from 'node:assert/strict';
import { RoomMap as map } from '../shared/map-generated.ts';
import { walkable,lineOfSight,Movement } from '../room/movement.ts';
import { route,clearPath } from '../room/patrol.ts';
import { RoundItems,dropPosition } from '../room/round-items.ts';

test('development exhibits block movement, sight and drops with the same footprint',()=>{
    assert.equal(map.obstacles.length,24);
    for(const o of map.obstacles){
        const p={x:o.x+o.w/2,y:o.y+o.h/2};assert.equal(walkable(p.x,p.y),false);
        assert.equal(lineOfSight(o.x-500,p.y,o.x+o.w+500,p.y),false);
        const safe=dropPosition(p);assert.ok(walkable(safe.x,safe.y));
        const m=new Movement(['a'],[{x:o.x-500,y:p.y}]);
        for(let seq=1;seq<=20;seq++){m.input('a',{type:'move',seq,x:1,y:0},seq*50);m.advance(seq*50);}
        assert.ok(m.position('a').x<=o.x-map.radius);
    }
});
test('all room centres remain reachable by the actual guardian navigator',()=>{
    const centres=map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2}));
    for(const from of centres)for(const to of centres){
        const points=route(from,to);assert.ok(points.length);
        let last=from;for(const p of points){assert.ok(clearPath(last,p));last=p;}
        assert.deepEqual(last,to);
    }
});
test('all timed supplies and task nodes remain on legal ground',()=>{
    const supplies=new RoundItems('obstacle-map',['human']);const items:any[]=[];
    for(const t of [0,20000,30000,105000,180000])supplies.advance(t,item=>items.push(item));
    assert.equal(items.length,110);
    for(const p of [...items,...supplies.nodes])assert.ok(walkable(p.x,p.y));
});
