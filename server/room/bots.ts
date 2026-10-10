import { createHash } from 'node:crypto';
import * as R from '../shared/rules-generated.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
import { route,clearPath } from './patrol.ts';
import { walkable } from './movement.ts';
import type { Gameplay } from './gameplay.ts';
type View=ReturnType<Gameplay['view']>;
type Point={x:number;y:number};
type Intent={point?:Point;action?:{type:string;payload:Record<string,unknown>};key:string};
interface Brain {id:string;decision:number;reaction:number;pending:{due:number;intent:Intent}|null;path:Point[];goal:string;moveSeq:number;actionSeq:number;roam:number;}
export interface BotPort {view(id:string):View;position(id:string):Point;input(id:string,value:unknown,now:number):boolean;action(id:string,value:unknown,now:number):string;}
/** Only the same filtered snapshot a human receives enters decision making. */
export class Bots {
    private brains:Brain[];private seed:string;
    constructor(ids:readonly string[],seed:string){this.seed=seed;this.brains=ids.map((id,i)=>({id,decision:i%5*50,reaction:R.BotReactionMinMs+this.number(id)% (R.BotReactionMaxMs-R.BotReactionMinMs+1),pending:null,path:[],goal:'',moveSeq:0,actionSeq:0,roam:0}));}
    private number(key:string){return parseInt(createHash('sha256').update(this.seed+'|bot|'+key).digest('hex').slice(0,8),16);}
    private distance(a:Point,b:Point){return Math.hypot(a.x-b.x,a.y-b.y);}
    private decide(b:Brain,v:View):Intent|null {
        const s=v.gameplay.self,p=v.motion.self,g=v.gameplay;
        if(!s.alive||s.stone_remaining_ms>0||s.pending_attack||s.interaction_kind)return {key:'busy'};
        const npcs=g.npcs.filter(n=>this.distance(p,n)<5000);
        const hostile=v.motion.visible.filter(a=>g.visible.some(s=>s.actor_id===a.actor_id&&s.alive&&s.pending_attack));
        const danger=[...npcs,...hostile].sort((a,c)=>this.distance(p,a)-this.distance(p,c))[0];
        if(s.hide_state==='hidden')return danger?{key:'hidden'}:{key:'exit',action:{type:'action.interact',payload:{target_id:s.hide_id??'',phase:'cancel'}}};
        if(danger){
            if(s.context?.kind==='hide')return {key:s.context.id,action:{type:'action.interact',payload:{target_id:s.context.id,phase:'begin'}}};
            const dx=p.x-danger.x,dy=p.y-danger.y,d=Math.hypot(dx,dy)||1;
            for(const sign of [1,-1]){const q={x:p.x+(dx/d-dy/d*sign)*2200,y:p.y+(dy/d+dx/d*sign)*2200};if(walkable(q.x,q.y)&&clearPath(p,q))return {key:'evade:'+Math.round(q.x)+':'+Math.round(q.y),point:q};}
        }
        if(s.role==='pursuer'&&s.cooldown_remaining_ms<=0){
            const targets=v.motion.visible.filter(a=>g.visible.some(t=>t.actor_id===a.actor_id&&t.alive&&!t.stone)).sort((a,c)=>Number(c.actor_id===s.objective?.target_actor_id)-Number(a.actor_id===s.objective?.target_actor_id)||this.distance(p,a)-this.distance(p,c));
            const target=targets[0];if(target&&this.distance(p,target)<=R.AttackRange){const d=this.distance(p,target)||1;return {key:'attack:'+target.actor_id,action:{type:'action.attack',payload:{role_epoch:s.role_epoch,aim_x:target.x===p.x&&target.y===p.y?1:(target.x-p.x)/d,aim_y:(target.y-p.y)/d}}};}
            if(target&&s.objective?.type==='O001'&&s.objective.state==='active')return {key:'hunt:'+target.actor_id+':'+Math.floor(target.x/1000)+':'+Math.floor(target.y/1000),point:target};
        }
        if(s.context&&s.context.kind!=='hide')return {key:s.context.id,action:{type:'action.interact',payload:{target_id:s.context.id,phase:'begin'}}};
        if(s.objective?.state==='ready'&&g.submit_points.length){const q=[...g.submit_points].sort((a,c)=>this.distance(p,a)-this.distance(p,c))[0];return {key:q.id,point:q};}
        const survey=g.survey_points.filter(a=>!a.completed).sort((a,c)=>this.distance(p,a)-this.distance(p,c))[0];if(survey)return {key:survey.id,point:survey};
        const items=g.items.filter(item=>item.kind==='health'?s.health<R.InitialHealth:item.kind==='relic'?s.items.filter(i=>i.kind==='relic').length<R.RelicCapacity:item.kind==='box'?s.items.filter(i=>i.kind==='box').length<R.BoxCapacity:item.kind==='story'?s.items.filter(i=>i.kind==='story').length<R.StoryCapacity:true);
        const score=(item:typeof items[number])=>item.kind==='health'?0:s.objective?.type==='O002'&&item.variant===s.objective.target_variant_id||s.objective?.type==='O003'&&item.kind==='box'?1:2;
        items.sort((a,c)=>score(a)-score(c)||this.distance(p,a)-this.distance(p,c));if(items[0])return {key:items[0].id,point:items[0]};
        const node=g.nodes.filter(n=>!n.completed&&!n.reserved).sort((a,c)=>this.distance(p,a)-this.distance(p,c))[0];if(node)return {key:node.id,point:node};
        if(b.path.length)return null;
        const room=map.rooms[(this.number(b.id)+b.roam++)%map.rooms.length];return {key:'explore:'+b.roam,point:{x:room.x+room.w/2,y:room.y+room.h/2}};
    }
    advance(now:number,port:BotPort,freeze=false){
        for(const b of this.brains){
            if(freeze||now>=R.DurationSeconds*1000){b.path=[];b.pending=null;continue;}
            if(now>=b.decision){b.decision=now+R.BotDecisionMs;const v=port.view(b.id);b.moveSeq=Math.max(b.moveSeq,v.motion.self.ack);b.actionSeq=Math.max(b.actionSeq,v.gameplay.self.action_ack);
                if(!v.gameplay.self.alive||v.gameplay.self.stone_remaining_ms>0||v.gameplay.self.pending_attack||v.gameplay.self.interaction_kind){b.pending=null;b.path=[];b.goal='';}
                else if(!b.pending){const intent=this.decide(b,v);if(intent)b.pending={due:now+b.reaction,intent};}
            }
            if(b.pending&&now>=b.pending.due){const intent=b.pending.intent;b.pending=null;
                if(intent.action){b.path=[];b.goal='';port.input(b.id,{type:'move',seq:++b.moveSeq,x:0,y:0},now);port.action(b.id,{...intent.action,seq:++b.actionSeq},now);}
                else if(intent.point&&b.goal!==intent.key){b.path=route(port.position(b.id),intent.point);b.goal=intent.key;}
                else if(!intent.point){b.path=[];b.goal='';}
            }
            const p=port.position(b.id);while(b.path.length&&this.distance(p,b.path[0])<180)b.path.shift();
            if(b.path.length){const next=b.path[0],d=this.distance(p,next);port.input(b.id,{type:'move',seq:++b.moveSeq,x:(next.x-p.x)/Math.max(d,1),y:(next.y-p.y)/Math.max(d,1)},now);}
            else {b.goal='';port.input(b.id,{type:'move',seq:++b.moveSeq,x:0,y:0},now);}
        }
    }
}
