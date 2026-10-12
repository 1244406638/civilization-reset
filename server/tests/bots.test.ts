import test from 'node:test';
import assert from 'node:assert/strict';
import { Gameplay } from '../room/gameplay.ts';
import { Patrols } from '../room/patrol.ts';
import { Bots } from '../room/bots.ts';
import { Movement,walkable } from '../room/movement.ts';

test('bot decisions stagger at 250ms and seeded reaction precedes first movement; freeze emits no input',()=>{
 const g=new Gameplay(['a','b'],'reaction'),bots=new Bots(['a','b'],'reaction');const calls:Record<string,number[]>={a:[],b:[]},moves:Record<string,number[]>={a:[],b:[]};let now=0;
 const port={view(id:string){calls[id].push(now);const v=g.view(id);v.gameplay.self.context=null;v.gameplay.items=[];v.gameplay.nodes=[];return v;},position:(id:string)=>g.movement.position(id),input(id:string,v:any,n:number){if(v.x||v.y)moves[id].push(n);return g.input(id,v,n);},action:(id:string,v:any,n:number)=>g.action(id,v,n)};
 for(now=0;now<=1500;now+=50){bots.advance(now,port);g.advance(now);}
 assert.equal(calls.a[0],0);assert.equal(calls.b[0],50);assert.ok(calls.a.every((t,i)=>i===0||t-calls.a[i-1]===250));assert.ok(moves.a[0]>=300&&moves.a[0]<=800);assert.ok(moves.b[0]>=350&&moves.b[0]<=850);
 const count=moves.a.length;bots.advance(300000,port,true);assert.equal(moves.a.length,count);
});
test('visible enemy intent uses same server role/cooldown attack gate and keeps vertical aim',()=>{
 const movement=new Movement(['a','b'],[{x:9000,y:8000},{x:9000,y:8900}]);const g=new Gameplay(['a','b'],'combat-bot',movement,{},new Patrols([{x:63000,y:45000}]));g.advance(20000);g.advance(22000);
 const pursuer=['a','b'].find(id=>g.view(id).gameplay.self.role==='pursuer')!,bots=new Bots([pursuer],'reaction');const actions:any[]=[];
 const port={view:(id:string)=>g.view(id),position:(id:string)=>g.movement.position(id),input:(id:string,v:any,n:number)=>g.input(id,v,n),action(id:string,v:any,n:number){actions.push(v);return g.action(id,v,n);}};
 for(let n=22000;n<=24000;n+=50){bots.advance(n,port);g.advance(n);}
 const attack=actions.find(v=>v.type==='action.attack');assert.ok(attack);assert.equal(attack.payload.aim_x,0);assert.equal(Math.abs(attack.payload.aim_y),1);
 assert.equal(actions.filter(v=>v.type==='action.attack').length,1);assert.ok(g.view(pursuer).gameplay.self.cooldown_remaining_ms>0);
});
test('49 autonomous bots use collision-safe movement, public reservation, goals/submission and freeze over 300s',()=>{
 const ids=Array.from({length:50},(_,i)=>'p'+i),g=new Gameplay(ids,'bot-probe-map-v2',undefined,{},undefined,['p0']);const before=ids.map(id=>g.movement.position(id));
 let maxTick=0;const start=performance.now();
 for(let n=0;n<=300000;n+=50){const t=performance.now();g.advance(n);maxTick=Math.max(maxTick,performance.now()-t);
  if(n%1000===0)for(const id of ids)assert.ok(walkable(g.movement.position(id).x,g.movement.position(id).y));
  if(n===59950){const reserved=(g as any).supply.nodes.filter((node:any)=>!(g as any).supply.allowed(node.id,'p1',n));assert.ok(reserved.length>=2);assert.ok(reserved.every((node:any)=>!node.completed));}
 }
 const states=ids.slice(1).map(id=>g.view(id).gameplay.self);assert.equal(ids.slice(1).filter((id,i)=>g.movement.position(id).x!==before[i+1].x||g.movement.position(id).y!==before[i+1].y).length,49);
 assert.ok(states.every(s=>s.action_ack>0));assert.ok(states.some(s=>s.objective?.state==='accepted'));assert.ok(states.some(s=>s.elimination_reason==='boss'));assert.equal(g.view('p0').gameplay.public_progress,100);
 const end=JSON.stringify(ids.map(id=>g.movement.position(id)));g.advance(301000);assert.equal(JSON.stringify(ids.map(id=>g.movement.position(id))),end);
 console.log('BOT SIMULATION',JSON.stringify({simulation_ms:performance.now()-start,max_tick_ms:maxTick,accepted:states.filter(s=>s.objective?.state==='accepted').length}));
});
test('bot can enter and leave hiding through ordinary interaction authority',()=>{
 const g=new Gameplay(['a'],'hide',new Movement(['a'],[{x:3100,y:3000}]),{},new Patrols([{x:63000,y:45000}]));const bots=new Bots(['a'],'hide');let danger=true;
 const port={view(id:string){const v=g.view(id);if(danger)v.gameplay.npcs=[{id:'fixture',kind:'patrol',x:3600,y:3000,state:'chase',aim_x:1,aim_y:0,telegraph_remaining_ms:0}];return v;},position:(id:string)=>g.movement.position(id),input:(id:string,v:any,n:number)=>g.input(id,v,n),action:(id:string,v:any,n:number)=>g.action(id,v,n)};
 for(let n=0;n<=2000;n+=50){bots.advance(n,port);g.advance(n);}assert.equal(g.view('a').gameplay.self.hide_state,'hidden');danger=false;
 for(let n=2050;n<=4000;n+=50){bots.advance(n,port);g.advance(n);}assert.equal(g.view('a').gameplay.self.hide_state,'none');
});
