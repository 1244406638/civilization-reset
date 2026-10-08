import { createHash } from 'node:crypto';
import * as R from '../shared/rules-generated.ts';
import { RoomMap as map } from '../shared/map-generated.ts';

export interface ObjectiveActor {id:string;alive:boolean;role:string;x:number;y:number;items:readonly {id:string;kind:string;variant?:string}[];name?:string;appearance?:string;isBot?:boolean;}
export interface Objective {objective_id:string;type:string;revision:number;state:string;required_count:number;current_count:number;target_actor_id:string;target_variant_id:string;survey_room_ids:string[];survey_completed_room_ids:string[];accepted_tick:number;target_name:string;target_appearance:string;target_is_bot:boolean;}
type Emit=(type:string,now:number,audience:string[],data:Record<string,unknown>)=>void;
type Idle={home:string;since:number;candidate:string;candidateSince:number;nextClue:number;warning:number;};
export function roomOf(p:{x:number;y:number}){return map.rooms.find(r=>p.x>=r.x&&p.x<r.x+r.w&&p.y>=r.y&&p.y<r.y+r.h)?.id??'';}
export function roomDistance(a:string,b:string){
    const q=[a],dist=new Map([[a,0]]);for(let i=0;i<q.length;i++){const r=q[i];if(r===b)return dist.get(r)!;
        for(const e of map.links){const n=e.a===r?e.b:e.b===r?e.a:null;if(n&&!dist.has(n)){dist.set(n,dist.get(r)!+1);q.push(n);}}}return Infinity;
}
const cmp=(a:string,b:string)=>a<b?-1:a>b?1:0;
export class Objectives {
    private seed:string;private emit:Emit;private assigned=false;
    private records=new Map<string,Objective>();private reassigned=new Set<string>();private kills=new Set<string>();
    private idle=new Map<string,Idle>();private clues:{room:string;expires:number}[]=[];
    private slots=new Set<string>();private pending=new Map<string,string>();
    private hints=new Map<string,{room:string;expires:number}>();private warnings=new Map<string,number>();
    private submit:{id:string;room:string;x:number;y:number}[];
    constructor(seed:string,emit:Emit){this.seed=seed;this.emit=emit;
        const pairs=map.rooms.flatMap(a=>map.rooms.filter(b=>cmp(a.id,b.id)<0&&roomDistance(a.id,b.id)>=R.ObjectiveSubmitDistance).map(b=>[a,b] as const));
        pairs.sort((a,b)=>cmp(this.hash('submit:'+a[0].id+a[1].id),this.hash('submit:'+b[0].id+b[1].id)));
        if(!pairs.length)throw Error('NO_SUBMIT_PAIR');this.submit=pairs[0].map(r=>({id:'submit:'+r.id,room:r.id,x:r.x+r.w/2,y:r.y+r.h/2}));
    }
    private hash(key:string){return createHash('sha256').update(this.seed+'|objective|'+key).digest('hex');}
    private order<T extends {id:string}>(values:readonly T[],key:string){return [...values].sort((a,b)=>cmp(this.hash(key+':'+a.id),this.hash(key+':'+b.id))||cmp(a.id,b.id));}
    private changed(id:string,now:number){const o=this.records.get(id)!;o.revision++;this.emit('objective.updated',now,[id],{objective_id:o.objective_id,revision:o.revision,state:o.state,current_count:o.current_count});}
    private survey(id:string,actor:ObjectiveActor,now:number){
        const o=this.records.get(id)!;const nodes=R.RoundContent.nodes.filter(n=>n.room!==roomOf(actor));
        const pairs=nodes.flatMap(a=>nodes.filter(b=>cmp(a.room,b.room)<0&&roomDistance(a.room,b.room)>=R.ObjectiveSurveyDistance).map(b=>[a.room,b.room]));
        pairs.sort((a,b)=>cmp(this.hash(id+':survey:'+a.join()),this.hash(id+':survey:'+b.join())));if(!pairs.length)throw Error('NO_SURVEY_PAIR');
        Object.assign(o,{type:'O004',state:'active',required_count:R.ObjectiveSurveyRooms,current_count:0,target_actor_id:'',target_variant_id:'',target_name:'',target_appearance:'',target_is_bot:false,survey_room_ids:pairs[0],survey_completed_room_ids:[]});
        this.hints.delete(id);this.changed(id,now);
    }
    private target(id:string,actors:readonly ObjectiveActor[],now:number){
        const used=new Set([...this.records.entries()].filter(([other,o])=>other!==id&&o.type==='O001'&&o.state==='active').map(([,o])=>o.target_actor_id));
        const candidate=this.order(actors.filter(a=>a.alive&&a.id!==id&&!used.has(a.id)),id+':target:'+this.records.get(id)!.revision)[0];
        if(!candidate)return false;const o=this.records.get(id)!;
        Object.assign(o,{target_actor_id:candidate.id,target_name:candidate.name??candidate.id,target_appearance:candidate.appearance??'',target_is_bot:!!candidate.isBot});this.hints.delete(id);this.changed(id,now);return true;
    }
    assign(now:number,actors:readonly ObjectiveActor[]){
        if(this.assigned||now<R.SafetyEndsSeconds*1000||now>=R.DurationSeconds*1000)return;this.assigned=true;
        const alive=actors.filter(a=>a.alive),pursuers=this.order(alive.filter(a=>a.role==='pursuer'),'hunters');
        const hunts=Math.min(Math.ceil(alive.length*R.ObjectiveHuntPercent/100),pursuers.length,Math.max(0,alive.length-1));
        const hunters=pursuers.slice(0,hunts),hunterIds=new Set(hunters.map(a=>a.id)),rest=this.order(alive.filter(a=>!hunterIds.has(a.id)),'types');
        const relics=Math.min(Math.ceil(alive.length*R.ObjectiveCollectPercent/100),rest.length),boxes=Math.min(Math.ceil(alive.length*R.ObjectiveCollectPercent/100),rest.length-relics);
        for(const [index,a] of [...hunters,...rest].entries()){
            const i=index-hunts,type=index<hunts?'O001':i<relics?'O002':i<relics+boxes?'O003':'O004';
            this.records.set(a.id,{objective_id:'objective-'+this.hash(a.id).slice(0,24),type,revision:1,state:'active',required_count:type==='O003'?R.BoxCapacity:type==='O004'?R.ObjectiveSurveyRooms:1,current_count:0,
                target_actor_id:'',target_variant_id:type==='O002'?R.RoundContent.relic_variants[i%3]:'',survey_room_ids:[],survey_completed_room_ids:[],accepted_tick:-1,target_name:'',target_appearance:'',target_is_bot:false});
            this.idle.set(a.id,{home:roomOf(a),since:R.SafetyEndsSeconds*1000,candidate:'',candidateSince:0,nextClue:R.SafetyEndsSeconds*1000+R.IdleFirstClueMs,warning:0});
        }
        for(const a of [...hunters,...rest]){const o=this.records.get(a.id)!;if(o.type==='O001'&&!this.target(a.id,alive,now)||o.type==='O004')this.survey(a.id,a,now);
            this.emit('objective.assigned',now,[a.id],{objective_id:o.objective_id,type:o.type});}
        this.refresh(now,actors);
    }
    recordElimination(victim:string,attacker:string){if(!attacker)return;const o=this.records.get(attacker);if(o?.type==='O001'&&o.target_actor_id===victim&&o.state!=='accepted')this.kills.add(attacker);}
    refresh(now:number,actors:readonly ObjectiveActor[]){
        if(now>=R.DurationSeconds*1000)return;
        for(const a of actors){const o=this.records.get(a.id);if(!o||o.state==='accepted')continue;
            const count=o.type==='O001'?Number(this.kills.has(a.id)):o.type==='O002'?Math.min(1,a.items.filter(i=>i.kind==='relic'&&i.variant===o.target_variant_id).length):o.type==='O003'?Math.min(R.BoxCapacity,new Set(a.items.filter(i=>i.kind==='box').map(i=>i.id)).size):o.survey_completed_room_ids.length;
            const state=count>=o.required_count?'ready':'active';if(o.current_count!==count||o.state!==state){o.current_count=count;o.state=state;this.changed(a.id,now);}
        }
    }
    advance(now:number,actors:readonly ObjectiveActor[]){
        if(!this.assigned||now>=R.DurationSeconds*1000)return;this.refresh(now,actors);
        for(const a of actors){const o=this.records.get(a.id);if(!o||!a.alive)continue;
            if(o.type==='O001'&&o.state==='active'){
                if(now>=R.HuntConvertSeconds*1000)this.survey(a.id,a,now);
                else if(!actors.some(b=>b.id===o.target_actor_id&&b.alive)){
                    if(this.reassigned.has(a.id)||!this.target(a.id,actors,now))this.survey(a.id,a,now);else this.reassigned.add(a.id);
                }
            }
        }
        for(let second=R.HuntHintFirstSeconds;second<=R.HuntHintLastSeconds;second+=R.HuntHintIntervalSeconds){
            const time=second*1000,warnKey='warn:'+second,hintKey='hint:'+second;
            if(now>=time-R.HuntWarningMs&&!this.slots.has(warnKey)){this.slots.add(warnKey);
                if(now<time)for(const [id,o] of this.records)if(o.type==='O001'&&o.state==='active'&&actors.some(a=>a.id===id&&a.alive)){
                    this.pending.set(second+':'+id,o.target_actor_id);this.warnings.set(o.target_actor_id,time);this.emit('hunt.target_warning',now,[o.target_actor_id],{effective_tick:time/map.tick_ms});}}
            if(now>=time&&!this.slots.has(hintKey)){this.slots.add(hintKey);
                if(now<time+R.HuntHintMs)for(const [id,o] of this.records){const target=actors.find(a=>a.id===o.target_actor_id&&a.alive);
                    if(o.type==='O001'&&o.state==='active'&&target&&this.pending.get(second+':'+id)===target.id){const hint={room:roomOf(target),expires:time+R.HuntHintMs};this.hints.set(id,hint);this.emit('hunt.room_hint',now,[id],{room:hint.room,expires_tick:hint.expires/map.tick_ms});}}}
        }
        for(const a of actors){if(!a.alive)continue;const idle=this.idle.get(a.id);if(!idle)continue;const room=roomOf(a);
            if(room!==idle.home){if(idle.candidate!==room){idle.candidate=room;idle.candidateSince=now;}
                else if(now-idle.candidateSince>=R.IdleRoomResetMs){idle.home=room;idle.since=now;idle.nextClue=now+R.IdleFirstClueMs;idle.warning=0;idle.candidate='';}}
            else idle.candidate='';
            if(now>=idle.nextClue-R.IdleWarningMs&&idle.warning!==idle.nextClue){idle.warning=idle.nextClue;this.emit('idle.warning',now,[a.id],{effective_tick:idle.nextClue/map.tick_ms});}
            if(now>=idle.nextClue){this.clues.push({room,expires:now+R.IdleClueMs});idle.nextClue+=(Math.floor((now-idle.nextClue)/R.IdleRepeatMs)+1)*R.IdleRepeatMs;}
        }
        this.clues=this.clues.filter(c=>c.expires>now);
    }
    aiClues(now:number){return this.clues.filter(c=>c.expires>now).map(c=>({room:c.room}));}
    view(id:string,now:number){const o=this.records.get(id),hint=this.hints.get(id),idle=this.idle.get(id);return {
        objective:o?structuredClone(o):null,hunt_hint:hint&&hint.expires>now?{...hint}:null,
        hunt_warning:Math.max(0,(this.warnings.get(id)??0)-now),idle_warning:idle&&idle.warning>now?idle.warning-now:0};}
    surveyPoints(id:string){const o=this.records.get(id);if(o?.type!=='O004'||o.state==='accepted')return [];
        return R.RoundContent.nodes.filter(n=>o.survey_room_ids.includes(n.room)).map(n=>{const room=map.rooms.find(r=>r.id===n.room)!;return {id:'survey:'+n.id,room:n.room,x:room.x+room.w/2,y:room.y+room.h/2,completed:o.survey_completed_room_ids.includes(n.room)};});}
    submitPoints(now:number){return now>=R.ObjectiveSubmitSeconds*1000?this.submit.map(p=>({...p})):[];}
    matchesItem(id:string,item:{kind:string;variant?:string}){const o=this.records.get(id);return !!o&&o.state!=='accepted'&&(o.type==='O002'&&item.kind==='relic'&&item.variant===o.target_variant_id||o.type==='O003'&&item.kind==='box');}
    finishSurvey(id:string,pointId:string,now:number){const o=this.records.get(id),point=this.surveyPoints(id).find(p=>p.id===pointId&&!p.completed);if(!o||!point)return false;
        o.survey_completed_room_ids.push(point.room);o.current_count=o.survey_completed_room_ids.length;o.state=o.current_count>=o.required_count?'ready':'active';this.changed(id,now);return true;}
    accept(id:string,actor:ObjectiveActor,now:number):string[]|null{
        if(!actor.alive||now<R.ObjectiveSubmitSeconds*1000||now>=R.DurationSeconds*1000)return null;this.refresh(now,[actor]);const o=this.records.get(id);if(o?.state!=='ready')return null;
        const consumed=o.type==='O002'?actor.items.filter(i=>i.kind==='relic'&&i.variant===o.target_variant_id).slice(0,1).map(i=>i.id):o.type==='O003'?[...new Set(actor.items.filter(i=>i.kind==='box').map(i=>i.id))].sort().slice(0,R.BoxCapacity):[];
        o.state='accepted';o.accepted_tick=Math.floor(now/map.tick_ms);o.revision++;this.emit('objective.accepted',now,[id],{objective_id:o.objective_id,accepted_tick:o.accepted_tick});return consumed;
    }
}
