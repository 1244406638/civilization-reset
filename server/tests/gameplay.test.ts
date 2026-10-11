import test from 'node:test';
import assert from 'node:assert/strict';
import { Gameplay } from '../room/gameplay.ts';
import { Movement } from '../room/movement.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
import { roomOf } from '../room/objectives.ts';

const ids=['a','b'];
test('base appearance changes neither movement/collision nor attack reach',()=>{
    function fixture(appearance:string,distance:number){
        const movement=new Movement(ids,[{x:6000,y:6000},{x:6000+distance,y:6000}]);
        const identities=Object.fromEntries(ids.map(id=>[id,{name:id,appearance,isBot:false}]));
        return {movement,game:new Gameplay(ids,'appearance-parity',movement,{},undefined,ids,undefined,identities)};
    }
    for(const distance of [500,1100,1200,1300,2000]){
        const male=fixture('appearance_male_01',distance),female=fixture('appearance_female_01',distance);
        for(const item of [male,female]){
            item.game.advance(22000);const who=pursuer(item.game);
            assert.equal(attack(item.game,who,1,22000,who==='a'?1000:-1000),'OK');item.game.advance(22300);
        }
        for(const id of ids){
            const a=male.game.view(id).gameplay.self,b=female.game.view(id).gameplay.self;
            for(const key of ['health','alive','role','role_epoch','cooldown_remaining_ms','stone_remaining_ms','protection_remaining_ms','pending_attack'] as const)assert.deepEqual(a[key],b[key]);
        }
    }
    const male=fixture('appearance_male_01',500),female=fixture('appearance_female_01',500);
    for(let step=0;step<150;step++)for(const item of [male,female]){
        item.game.input('a',{type:'move',seq:step+1,x:-1,y:0},step*50);item.game.advance(step*50);
    }
    assert.deepEqual(male.movement.position('a'),female.movement.position('a'));
    assert.ok(male.movement.position('a').x<6000);
    assert.ok(male.movement.position('a').x>=map.radius);
});
function game(seed='seed',points=[{x:6000,y:6000},{x:6500,y:6000}],inventory={}){return new Gameplay(ids,seed,new Movement(ids,points),inventory);}
function interact(g:Gameplay,id:string,target:string,seq:number,now:number,phase='begin'){return g.action(id,{type:'action.interact',seq,payload:{target_id:target,phase}},now);}
function attack(g:Gameplay,id:string,seq:number,now:number,x=1000,y=0){return g.action(id,{type:'action.attack',seq,payload:{role_epoch:g.view(id).gameplay.self.role_epoch,aim_x:x,aim_y:y}},now);}
function pursuer(g:Gameplay){return ids.find(id=>g.view(id).gameplay.self.role==='pursuer')!;}
function hit(g:Gameplay,seq:number,time:number){g.advance(time);const p=pursuer(g);assert.equal(attack(g,p,seq,time,p==='a'?1000:-1000),'OK');g.advance(time+300);return p==='a'?'b':'a';}
function seedFor(rule:string){for(let i=0;i<100;i++){const g=game(String(i));g.advance(20000);if(g.view('a').gameplay.rule_id===rule)return String(i);}throw Error('seed search');}

test('hiding reservation is exclusive; enter boundary, privacy, final warning, timeout and same-point cooldown',()=>{
    const g=game('seed',[{x:3000,y:3000},{x:3100,y:3000}]);g.advance(0);
    assert.equal(interact(g,'a','A-1',1,0),'OK');assert.equal(interact(g,'b','A-1',1,0),'TARGET_CHANGED');
    g.advance(399);assert.equal(g.view('a').gameplay.self.hide_state,'entering');assert.equal(g.view('b').motion.visible.length,1);
    g.advance(400);assert.equal(g.view('a').gameplay.self.hide_state,'hidden');assert.equal(g.view('b').motion.visible.length,0);assert.equal(g.view('b').gameplay.visible.length,0);
    g.advance(9400);assert.equal(g.view('a').gameplay.self.hide_warning,true);
    g.advance(12400);assert.equal(g.view('a').gameplay.self.hide_state,'none');assert.equal(g.context('a'),null);
    g.advance(17400);assert.equal(g.context('a')?.id,'A-1');
});
test('movement, cancellation and disconnect abort entry without completing it',()=>{
    const g=game('seed',[{x:3000,y:3000},{x:3100,y:3000}]);g.advance(0);
    interact(g,'a','A-1',1,0);g.input('a',{type:'move',seq:1,x:1,y:0},100);g.advance(400);assert.equal(g.view('a').gameplay.self.hide_state,'none');
    assert.equal(interact(g,'a','A-1',2,450),'OK');g.disconnect('a',500);g.advance(900);assert.equal(g.view('a').gameplay.self.hide_state,'none');
    assert.equal(interact(g,'a','A-1',3,925),'DISCONNECTED');g.reconnect('a',930);
    assert.equal(interact(g,'a','A-1',4,950),'OK');assert.equal(interact(g,'a','A-1',5,960,'cancel'),'OK');assert.equal(g.view('a').gameplay.self.hide_state,'none');
});
test('out-of-range interaction and stale/forged actions cannot complete interactions',()=>{
    const g=game();g.advance(0);assert.equal(interact(g,'a','A-1',1,0),'TARGET_CHANGED');
    assert.equal(interact(g,'a','A-1',1,0),'ACTION_ALREADY_PROCESSED');
    assert.equal(g.action('a',{type:'action.interact',seq:2,payload:{target_id:'A-1',phase:'complete'}},0),'INVALID_ACTION');
    assert.equal(g.view('a').gameplay.self.hide_state,'none');
});
test('50 actors include bots in 8/6 allocation; deterministic selection prefers prior survivors',()=>{
    const actors=Array.from({length:50},(_,i)=>'actor'+i);const g=new Gameplay(actors,'stable');const same=new Gameplay(actors,'stable');
    g.advance(5000);assert.ok(g.view('actor0').gameplay.warning);assert.equal(JSON.stringify(g.view('actor0').gameplay.warning).includes('role'),false);
    g.advance(20000);same.advance(20000);const before=actors.filter(id=>g.view(id).gameplay.self.role==='pursuer');assert.equal(before.length,8);
    assert.deepEqual(before,actors.filter(id=>same.view(id).gameplay.self.role==='pursuer'));
    assert.equal(g.view(before[0]).gameplay.self.attack_enabled_tick,440);
    g.advance(80000);const after=actors.filter(id=>g.view(id).gameplay.self.role==='pursuer');assert.equal(after.length,8);assert.ok(after.every(id=>!before.includes(id)));
    g.advance(240000);assert.equal(actors.filter(id=>g.view(id).gameplay.self.role==='pursuer').length,6);assert.equal(g.view(actors[0]).gameplay.rule_id,'R000');
    const solo=new Gameplay(['alone'],'seed');solo.advance(20000);assert.equal(solo.view('alone').gameplay.self.role,'survivor');
});
test('role switch cancels old windup without refund; safety and 2s activation reject attack',()=>{
    const g=game();g.advance(0);assert.equal(attack(g,'a',1,0),'ATTACK_NOT_ALLOWED');g.advance(20000);const p=pursuer(g);
    assert.equal(attack(g,p,2,21999),'ATTACK_NOT_ALLOWED');g.advance(79800);assert.equal(attack(g,p,3,79800,p==='a'?1000:-1000),'OK');
    g.advance(80000);assert.equal(g.view(p).gameplay.self.pending_attack,false);assert.equal(g.view(p).gameplay.self.cooldown_remaining_ms,7800);
    assert.equal(g.view('a').gameplay.self.health,3);assert.equal(g.view('b').gameplay.self.health,3);
});
test('R003 warning fixes at most two closure points and drives hidden player out with 500ms protection',()=>{
    const seed=seedFor('R003');const probe=game(seed);probe.advance(5000);const plan=probe.view('a').gameplay.warning!;
    assert.equal(plan.closing_hides.length,2);const point=map.hiding.find(p=>p.id===plan.closing_hides[0])!;
    const g=game(seed,[point,{x:point.x+100,y:point.y}]);g.advance(5000);
    assert.deepEqual(g.view('a').gameplay.warning!.closing_hides,plan.closing_hides);
    g.advance(10000);assert.equal(interact(g,'a',point.id,1,10000),'OK');g.advance(10400);g.advance(17000);assert.equal(g.view('a').gameplay.warning!.closing_soon,true);
    g.advance(20000);assert.equal(g.view('a').gameplay.self.hide_state,'none');assert.equal(g.view('a').gameplay.self.protection_remaining_ms,500);
    assert.ok(g.view('a').gameplay.closed_hides.includes(point.id));
});
test('R003 preserves a hiding point in every room across seeds and ordinary rounds',()=>{
    let checked=0;
    for(let seed=0;seed<100;seed++){
        const g=game(String(seed));
        for(const effective of [20000,80000,140000,200000]){
            g.advance(effective-15000);const warning=g.view('a').gameplay.warning!;
            const planned=[...warning.closing_hides];
            g.advance(effective);const state=g.view('a').gameplay;
            assert.deepEqual(state.closed_hides,planned);
            assert.ok(planned.length<=2);
            if(state.rule_id==='R003'){
                checked++;
                for(const room of map.rooms){const points=map.hiding.filter(p=>roomOf(p)===room.id);assert.ok(points.some(p=>!planned.includes(p.id)));}
            }else assert.equal(planned.length,0);
        }
        g.advance(240000);assert.equal(g.view('a').gameplay.rule_id,'R000');assert.deepEqual(g.view('a').gameplay.closed_hides,[]);
    }
    assert.ok(checked>50);
});

test('R003 sparse-map fixture never closes a sole hide or both hides in one room',()=>{
    const original=[...map.hiding];
    try{
        // Keep only two hides in G,
        // and a sole hide in A to exercise a legitimate sparse layout.
        map.hiding.splice(0,map.hiding.length,...original.filter(p=>['G-4','G-3','A-1'].includes(p.id)));
        const seed=seedFor('R003');const g=game(seed);g.advance(5000);
        const planned=g.view('a').gameplay.warning!.closing_hides;
        assert.equal(planned.length,1);assert.ok(['G-4','G-3'].includes(planned[0]));
        g.advance(20000);assert.deepEqual(g.view('a').gameplay.closed_hides,planned);
        map.hiding.splice(0,map.hiding.length,original.find(p=>p.id==='A-1')!);
        const solo=game(seed);solo.advance(20000);assert.deepEqual(solo.view('a').gameplay.closed_hides,[]);
    }finally{map.hiding.splice(0,map.hiding.length,...original);}
});

test('R002 narrows entity visibility; R001 footprints expire and clear on rule change',()=>{
    const g=game(seedFor('R002'),[{x:6000,y:6000},{x:13000,y:6000}]);g.advance(0);assert.equal(g.view('a').motion.visible.length,1);g.advance(20000);assert.equal(g.view('a').motion.visible.length,0);
    const foot=game(seedFor('R001'));foot.advance(20000);foot.input('a',{type:'move',seq:1,x:1,y:0},20199);foot.advance(20200);assert.equal(foot.view('a').gameplay.footprints.length,1);
    foot.advance(23200);assert.equal(foot.view('a').gameplay.footprints.length,0);foot.advance(80000);assert.equal(foot.view('a').gameplay.footprints.length,0);
});
test('windup and cooldown are authoritative; stone lasts 2500ms and protection lasts 3000ms',()=>{
    const g=game();g.advance(22000);const p=pursuer(g),victim=p==='a'?'b':'a';
    assert.equal(attack(g,p,1,22000,p==='a'?1000:-1000),'OK');g.advance(22299);assert.equal(g.view(victim).gameplay.self.health,3);
    g.advance(22300);assert.equal(g.view(victim).gameplay.self.health,2);assert.equal(g.view(victim).gameplay.self.stone_remaining_ms,2500);
    g.input(victim,{type:'move',seq:1,x:1,y:0},22400);const x=g.view(victim).motion.self.x;g.advance(22500);assert.equal(g.view(victim).motion.self.x,x);
    assert.equal(attack(g,p,2,22500),'ATTACK_COOLDOWN');g.advance(24800);assert.equal(g.view(victim).gameplay.self.stone_remaining_ms,0);assert.equal(g.view(victim).gameplay.self.protection_remaining_ms,500);
});
test('fully hidden victim is immune; entering victim can be hit and entry is cancelled before completion',()=>{
    const seed=seedFor('R000');const g=game(seed,[{x:3000,y:3000},{x:3500,y:3000}]);g.advance(22000);const p=pursuer(g),v=p==='a'?'b':'a';
    assert.equal(interact(g,v,'A-1',1,22000),'OK');assert.equal(attack(g,p,1,22050,p==='a'?1000:-1000),'OK');g.advance(22400);
    assert.equal(g.view(v).gameplay.self.health,2);assert.equal(g.view(v).gameplay.self.hide_state,'none');
    g.advance(27000);assert.equal(g.context(v)?.kind,'health');assert.equal(interact(g,v,g.context(v)!.id,2,27000),'OK');
    assert.equal(interact(g,v,'A-1',3,27000),'OK');g.advance(27400);
    g.advance(31000);assert.equal(attack(g,p,2,31000,p==='a'?1000:-1000),'OK');g.advance(31300);assert.equal(g.view(v).gameplay.self.health,3);
});
test('attack cone and walls reject hits but consume cooldown',()=>{
    for(const points of [[{x:6000,y:6000},{x:6500,y:6000}],[{x:17400,y:6000},{x:18600,y:6000}]]){
        const g=game('seed',points);g.advance(22000);const p=pursuer(g);const aim=points[0].x===6000?(p==='a'?-1000:1000):(p==='a'?1000:-1000);
        assert.equal(attack(g,p,1,22000,aim),'OK');g.advance(22300);assert.equal(g.view('a').gameplay.self.health,3);assert.equal(g.view('b').gameplay.self.health,3);assert.equal(g.view(p).gameplay.self.cooldown_remaining_ms,7700);
    }
});
test('same-frame two attackers establish protection before second damage',()=>{
    const actors=['a','b','c','d','e','f','g'];let seed='';let attackers:string[]=[];
    for(let i=0;i<30;i++){const g=new Gameplay(actors,String(i));g.advance(22000);attackers=actors.filter(id=>g.view(id).gameplay.self.role==='pursuer');if(!attackers.includes('a')){seed=String(i);break;}}
    const points=actors.map(id=>id==='a'?{x:6500,y:6050}:attackers.includes(id)?{x:6000,y:id===attackers[0]?6000:6100}:{x:12000,y:12000});
    const g=new Gameplay(actors,seed,new Movement(actors,points));g.advance(22000);
    for(const id of attackers)assert.equal(attack(g,id,1,22000),'OK');g.advance(22300);
    assert.equal(g.view('a').gameplay.self.health,2);assert.equal(g.view('a').gameplay.items.filter(i=>i.kind==='health').length,1);
});
test('health pack original owner delay, full-health rejection and expiry',()=>{
    const g=game();const v=hit(g,1,22000);const pack=g.view(v).gameplay.items.find(i=>i.kind==='health')!;
    g.advance(26299);assert.equal(g.context(v),null);g.advance(26300);assert.equal(g.context(v)?.id,pack.id);
    assert.equal(interact(g,v,pack.id,1,26300),'OK');assert.equal(g.view(v).gameplay.self.health,3);
    assert.equal(g.context(v),null);
    hit(g,2,31000);g.advance(43300);assert.equal(g.view(v).gameplay.items.filter(i=>i.kind==='health').length,0);
});
test('lethal drop preserves all amounts and instances exactly once, dead actors never recover',()=>{
    const inventory={a:{memory:10,items:[{id:'relic-a',kind:'relic' as const},{id:'box-a',kind:'box' as const},{id:'story-a',kind:'story' as const}]},b:{memory:10,items:[{id:'relic-b',kind:'relic' as const},{id:'box-b',kind:'box' as const},{id:'story-b',kind:'story' as const}]}};
    const g=game('seed',undefined,inventory);const v=hit(g,1,22000);assert.equal(g.view(v).gameplay.self.memory,8);assert.ok(g.view(v).gameplay.self.items.some(i=>i.kind==='story'));
    hit(g,2,30000);hit(g,3,38000);assert.equal(g.view(v).gameplay.self.alive,false);assert.equal(g.view(v).gameplay.self.memory,0);assert.equal(g.view(v).gameplay.self.items.length,0);
    const items=g.view(v).gameplay.items;assert.equal(new Set(items.map(i=>i.id)).size,items.length);for(const kind of ['relic','box','story'])assert.equal(items.filter(i=>i.id===kind+'-'+v).length,1);
    g.advance(50000);assert.equal(g.view(v).gameplay.self.alive,false);assert.equal(interact(g,v,'any',1,50000),'ELIMINATED');
});
test('freeze precedes overdue attacks; public state cannot mutate authority',()=>{
    const g=game();g.advance(299800);const p=pursuer(g);assert.equal(attack(g,p,1,299800,p==='a'?1000:-1000),'OK');g.advance(300000);
    assert.equal(g.view('a').gameplay.self.health,3);assert.equal(g.view('b').gameplay.self.health,3);assert.equal(g.view('a').gameplay.frozen,true);
    const view=g.view('a');view.gameplay.self.health=0;assert.equal(g.view('a').gameplay.self.health,3);assert.equal(attack(g,'a',2,300001),'ROUND_FROZEN');
});


test('windup locks position and aim despite movement and a second attack intent',()=>{
    const g=game();g.advance(22000);const p=pursuer(g),v=p==='a'?'b':'a',aim=p==='a'?1000:-1000;
    const before={...g.view(p).motion.self};
    assert.equal(attack(g,p,1,22000,aim),'OK');
    g.input(p,{type:'move',seq:1,x:0,y:1},22050);
    assert.equal(attack(g,p,2,22100,-aim),'ACTOR_BUSY');
    g.advance(22250);
    const state=g.view(p);
    assert.equal(state.motion.self.x,before.x);assert.equal(state.motion.self.y,before.y);
    assert.equal(state.gameplay.self.attack_aim_x,aim/1000);assert.equal(state.gameplay.self.attack_aim_y,0);
    assert.equal(g.view(v).gameplay.self.health,3);
    g.advance(22300);assert.equal(g.view(v).gameplay.self.health,2);
    assert.equal(g.view(p).gameplay.self.cooldown_remaining_ms,7700);
});
