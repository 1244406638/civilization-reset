import { Director } from './director.ts';
import type { DirectorProvider } from './director.ts';
import { FinalBoss } from './final-boss.ts';
import { Bots } from './bots.ts';
import { roomOf } from './objectives.ts';
import { ContributionEvidence,calculateContribution } from './contribution.ts';
import { RoundResults } from './results.ts';
import { Objectives } from './objectives.ts';
import { RoundItems,dropPosition } from './round-items.ts';
import type { GroundItem } from './round-items.ts';
import { Patrols } from './patrol.ts';
import { createHash } from 'node:crypto';
import { Movement,lineOfSight } from './movement.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
import * as R from '../shared/rules-generated.ts';

export const GameplayVersion='fd23-boss-bots-development-1';
export interface HeldItem {id:string;kind:'relic'|'box'|'story';variant?:string;}
export interface Inventory {memory:number;items:HeldItem[];}
type Drop=GroundItem;
interface ItemRecord {id:string;match_id:string;kind:string;variant?:string;amount:number;state:string;owner:string;position:{x:number;y:number}|null;spawn_tick:number;expire_tick:number;pickup_lock_actor_id:string;pickup_lock_until_tick:number;}
interface Attack {due:number;x:number;y:number;epoch:number;}
interface Interaction {target:string;due:number;kind?:string;}
interface Actor {
    id:string;health:number;role:'pursuer'|'survivor';epoch:number;enabled:number;cooldown:number;stone:number;protect:number;
    attack:Attack|null;interaction:Interaction|null;hide:string|null;hidden:boolean;hideUntil:number;hideCooldown:Map<string,number>;
    actionAck:number;inventory:Inventory;lastHit:{id:string;time:number}|null;
}
interface Plan {effective:number;rule:string;closing:string[];}
const switches=R.Events.filter(e=>e.kind==='role.changed').map(e=>e.second*1000);
const compare=(a:string,b:string)=>a<b?-1:a>b?1:0;
const exact=(value:any,keys:string[])=>value&&typeof value==='object'&&!Array.isArray(value)&&Object.keys(value).sort().join(',')===keys.sort().join(',');

/** Round-only authority. No client-supplied positions, inventory, damage or outcomes. */
export class Gameplay {
    readonly movement:Movement;
    private actors=new Map<string,Actor>();
    private disconnected=new Map<string,number>();
    private eliminated=new Map<string,string>();
    private watching=new Map<string,string>();
    private patrols:Patrols;private boss:FinalBoss;private bots:Bots;
    private supply:RoundItems;
    private objectives:Objectives;private results:RoundResults;private contribution:ContributionEvidence;private contributionFrozen:ReturnType<ContributionEvidence['freeze']>|null=null;
    private identities:Record<string,{name:string;appearance:string;isBot:boolean}>;
    private instances=new Map<string,ItemRecord>();
    private matchId:string;
    private occupied=new Map<string,string>();
    private drops=new Map<string,Drop>();
    private footprints:{x:number;y:number;expires:number}[]=[];
    private closed=new Set<string>();
    private rule='R000';private epoch=0;private warning:Plan|null=null;private now=0;private lastBoundary=-1;private frozen=false;private serial=0;
    private seed:string;private director:Director;private directorBossFrozen=false;private recentRules:string[]=[];
    private nextMemoryClue=Infinity;
    private eventSeq=0;private events:{type:string;seq:number;tick:number;audience:string[];data:Record<string,unknown>}[]=[];
    private emit(type:string,now:number,audience:string[],data:Record<string,unknown>){this.events.push({type,seq:++this.eventSeq,tick:Math.floor(now/map.tick_ms),audience,data});if(this.events.length>512)this.events.shift();}
    constructor(ids:string[],seed:string,movement=new Movement(ids),inventory:Record<string,Inventory>={},patrols=new Patrols(),humanIds:readonly string[]=ids,matchId?:string,identities:Record<string,{name:string;appearance:string;isBot:boolean}>={},directorProvider?:DirectorProvider){
        this.identities=structuredClone(identities);this.boss=new FinalBoss(seed,map.decorative_doors as {id:string;kind:"decoration";x:number;y:number}[]);this.bots=new Bots(ids.filter(id=>!humanIds.includes(id)),seed);
        this.objectives=new Objectives(seed,(type,now,who,data)=>this.emit(type,now,who,data));
        this.matchId=matchId??createHash('sha256').update(seed).digest('hex').slice(0,24);this.results=new RoundResults(this.matchId,humanIds);this.contribution=new ContributionEvidence(humanIds);
        if(humanIds.some(id=>!ids.includes(id))||new Set(humanIds).size!==humanIds.length)throw Error('INVALID_HUMAN_ROSTER');
        this.supply=new RoundItems(seed,humanIds);
        this.patrols=patrols;
        this.movement=movement;this.seed=seed;this.director=new Director(e=>this.fallbackRule(e),this.boss.candidate,directorProvider);const itemIds=new Set<string>();
        for(const id of ids){const held=structuredClone(inventory[id]??{memory:0,items:[]});
            if(!Number.isSafeInteger(held.memory)||held.memory<0||new Set(held.items.map(i=>i.id)).size!==held.items.length||held.items.some(i=>!i.id||!['relic','box','story'].includes(i.kind)))throw Error('INVALID_INVENTORY');
            for(const item of held.items){if(itemIds.has(item.id))throw Error('DUPLICATE_ITEM');itemIds.add(item.id);this.instances.set(item.id,{...item,match_id:this.matchId,amount:1,state:'carried',owner:id,position:null,spawn_tick:0,expire_tick:R.DurationSeconds*1000/map.tick_ms,pickup_lock_actor_id:'',pickup_lock_until_tick:0});}
            this.actors.set(id,{id,health:R.InitialHealth,role:'survivor',epoch:0,enabled:Infinity,cooldown:0,stone:0,protect:0,
                attack:null,interaction:null,hide:null,hidden:false,hideUntil:0,hideCooldown:new Map(),actionAck:0,inventory:held,lastHit:null});}
    }
    private objectiveActors(){return [...this.actors.values()].map(a=>({id:a.id,alive:a.health>0,role:a.role,...this.movement.position(a.id),items:a.inventory.items,...this.identities[a.id]}));}
    private refreshObjectives(now:number){this.objectives.refresh(now,this.objectiveActors());}
    private hash(key:string){return createHash('sha256').update(this.seed+'|'+key).digest('hex');}
    private fallbackRule(effective:number){return effective===240000?'R000':parseInt(this.hash('memory-rule:'+effective).slice(0,8),16)%5===0?'R004':['R000','R001','R002','R003'][parseInt(this.hash('rule:'+effective).slice(0,8),16)%4];}
    private plan(effective:number):Plan {
        const rule=this.director.select(effective,this.fallbackRule(effective));
        const closing:string[]=[];
        if(rule==='R003'){
            const remaining=new Map<string,number>();
            for(const p of map.hiding){const room=roomOf(p);remaining.set(room,(remaining.get(room)??0)+1);}
            for(const p of [...map.hiding].sort((a,b)=>compare(this.hash(effective+':'+a.id),this.hash(effective+':'+b.id))||compare(a.id,b.id))){
                const room=roomOf(p),count=remaining.get(room)??0;
                if(!room||count<=1)continue;
                closing.push(p.id);remaining.set(room,count-1);
                if(closing.length===2)break;
            }
        }
        return {effective,rule,closing};
    }
    private rotate(effective:number){
        this.epoch++;const alive=[...this.actors.values()].filter(a=>a.health>0);
        const final=effective===240000,count=alive.length<=1?0:Math.min(final?6:8,Math.ceil(alive.length*(final?.12:.16)),alive.length-1);
        alive.sort((a,b)=>Number(a.role==='pursuer')-Number(b.role==='pursuer')||compare(this.hash('role:'+effective+':'+a.id),this.hash('role:'+effective+':'+b.id))||compare(a.id,b.id));
        const chosen=new Set(alive.slice(0,count).map(a=>a.id));
        for(const a of this.actors.values()){a.role=chosen.has(a.id)?'pursuer':'survivor';a.epoch=this.epoch;a.enabled=effective+R.RoleAttackDelayMs;a.attack=null;
            this.emit('role.changed',effective,[a.id],{role_epoch:a.epoch,effective_tick:effective/map.tick_ms,role:a.role,attack_enabled_tick:a.enabled/map.tick_ms});}
        if(effective===R.SafetyEndsSeconds*1000)this.objectives.assign(effective,this.objectiveActors());
        const plan=this.warning?.effective===effective?this.warning:this.plan(effective);this.rule=plan.rule;this.recentRules.push(plan.rule);this.closed=new Set(plan.closing);this.warning=null;this.footprints=[];
        this.nextMemoryClue=this.rule==='R004'?effective+R.MemoryTrackingIntervalMs:Infinity;
        this.emit('rule.changed',effective,[...this.actors.keys()],{rule_id:this.rule,effective_tick:effective/map.tick_ms});
        for(const a of this.actors.values())if(a.hide&&this.closed.has(a.hide)){this.exitHide(a,effective);a.protect=Math.max(a.protect,effective+R.ForcedExitProtectionMs);}
    }
    private distance(id:string,x:number,y:number){const p=this.movement.position(id);return Math.hypot(p.x-x,p.y-y);}
    private reachable(id:string,x:number,y:number,range=R.InteractRange){const p=this.movement.position(id);return this.distance(id,x,y)<=range&&lineOfSight(p.x,p.y,x,y);}
    private exitHide(a:Actor,now:number){
        if(a.hide){if(a.hidden)a.hideCooldown.set(a.hide,now+R.HideCooldownMs);if(this.occupied.get(a.hide)===a.id)this.occupied.delete(a.hide);}
        a.hide=null;a.hidden=false;a.hideUntil=0;a.interaction=null;
    }
    disconnect(id:string,now:number){if(this.frozen)return;if(!this.disconnected.has(id))this.disconnected.set(id,now);const a=this.actors.get(id);if(!a)return;this.exitHide(a,now);a.attack=null;a.interaction=null;this.movement.stop(id);}
    reconnect(id:string,now:number){
        if(!this.frozen&&now>=R.DurationSeconds*1000)this.advance(now,true);
        const since=this.disconnected.get(id);
        if(!this.frozen&&since!==undefined&&now-since>=R.ReconnectGraceMs)this.eliminate(id,'disconnect_timeout',now);
        if(!this.frozen)this.disconnected.delete(id);
    }
    isAlive(id:string){return (this.actors.get(id)?.health??0)>0;}
    eliminate(id:string,reason:'abandoned'|'disconnect_timeout'|'offline_at_freeze',now:number){
        const a=this.actors.get(id);if(!a||a.health<=0||this.frozen)return;
        a.health=0;a.attack=null;a.stone=0;this.exitHide(a,now);this.movement.stop(id);this.movement.block(id,true);this.eliminated.set(id,reason);
        this.emit('actor.eliminated',now,[id],{actor_id:id,attacker_id:'',reason});
        if(a.inventory.memory){this.spawn(a,'memory',a.inventory.memory,now);a.inventory.memory=0;}
        for(const item of a.inventory.items)this.spawn(a,item.kind,1,now,item.id,item.variant);a.inventory.items=[];
        this.refreshObjectives(now);

    }
    input(id:string,value:any,now:number):boolean {
        if(this.frozen||this.disconnected.has(id)||now>=R.DurationSeconds*1000)return true;
        if(!this.movement.input(id,value,now))return false;
        const a=this.actors.get(id)!;
        if((value.x!==0||value.y!==0)&&a.interaction&&!a.hidden)this.exitHide(a,now);
        if(a.health<=0||a.stone>now||a.hidden||a.attack)this.movement.stop(id);
        return true;
    }
    private hasCapacity(a:Actor,kind:Drop['kind']){
        const limit=kind==='relic'?R.RelicCapacity:kind==='box'?R.BoxCapacity:kind==='story'?R.StoryCapacity:Infinity;
        return a.inventory.items.filter(i=>i.kind===kind).length<limit;
    }
    // Internal authority audit only; never included in network snapshots.
    itemAudit(){return {instances:structuredClone([...this.instances.values()]),ground:structuredClone([...this.drops.values()]),
        carried_memory:[...this.actors.values()].reduce((n,a)=>n+a.inventory.memory,0),public_progress:this.supply.progress};}
    context(id:string,now=this.now){
        const a=this.actors.get(id);if(!a||a.health<=0||a.stone>now||a.hidden||a.attack)return null;
        const candidates:{id:string;kind:string;priority:number;distance:number}[]=[];
        for(const item of this.drops.values())if(item.expires>now&&(item.owner!==id||now>=item.unlock)&&(item.kind!=='health'||a.health<R.InitialHealth)&&this.hasCapacity(a,item.kind)&&this.reachable(id,item.x,item.y))
            candidates.push({id:item.id,kind:item.kind,priority:item.kind==='health'?0:this.objectives.matchesItem(id,item)?2:item.kind==='story'?5:6,distance:this.distance(id,item.x,item.y)});
        for(const point of map.hiding)if(!this.closed.has(point.id)&&!this.occupied.has(point.id)&&(a.hideCooldown.get(point.id)??0)<=now&&this.reachable(id,point.x,point.y))
            candidates.push({id:point.id,kind:'hide',priority:3,distance:this.distance(id,point.x,point.y)});
        for(const n of this.supply.nodes)if(this.supply.available(n.id,id,now)&&this.reachable(id,n.x,n.y))candidates.push({id:n.id,kind:'public',priority:4,distance:this.distance(id,n.x,n.y)});
        for(const p of this.objectives.surveyPoints(id))if(!p.completed&&this.reachable(id,p.x,p.y))candidates.push({id:p.id,kind:'survey',priority:2,distance:this.distance(id,p.x,p.y)});
        if(this.objectives.view(id,now).objective?.state==='ready')for(const p of this.objectives.submitPoints(now))if(this.reachable(id,p.x,p.y))candidates.push({id:p.id,kind:'submit',priority:1,distance:this.distance(id,p.x,p.y)});
        return candidates.sort((a,b)=>a.priority-b.priority||a.distance-b.distance||compare(a.id,b.id))[0]??null;
    }
    action(id:string,value:any,now:number):string {
        const a=this.actors.get(id);
        if(!a||!exact(value,['type','seq','payload'])||!Number.isSafeInteger(value.seq)||value.seq<=0)return 'INVALID_ACTION';
        if(value.seq<=a.actionAck)return 'ACTION_ALREADY_PROCESSED';
        if(!['action.attack','action.interact','action.drop'].includes(value.type))return 'INVALID_ACTION';
        a.actionAck=value.seq;
        if(this.frozen||now>=R.DurationSeconds*1000)return 'ROUND_FROZEN';
        if(this.disconnected.has(id))return 'DISCONNECTED';
        if(a.health<=0)return 'ELIMINATED';
        if(switches.some(t=>t>this.lastBoundary&&t<=now))return 'STATE_PENDING';
        if(value.type==='action.drop'){
            const p=value.payload;if(!exact(p,['instance_id'])||typeof p.instance_id!=='string'||p.instance_id.length>128)return 'INVALID_ACTION';
            if(a.stone>now||a.hide||a.attack||a.interaction)return 'ACTOR_BUSY';
            const item=a.inventory.items.find(i=>i.id===p.instance_id);if(!item)return 'ITEM_NOT_HELD';
            this.spawn(a,item.kind,1,now,item.id,item.variant);a.inventory.items=a.inventory.items.filter(i=>i.id!==item.id);this.refreshObjectives(now);return 'OK';
        }
        if(value.type==='action.attack'){
            const p=value.payload;if(!exact(p,['role_epoch','aim_x','aim_y'])||!Number.isInteger(p.role_epoch)||!Number.isFinite(p.aim_x)||!Number.isFinite(p.aim_y)||Math.abs(p.aim_x)>1000||Math.abs(p.aim_y)>1000||Math.hypot(p.aim_x,p.aim_y)===0)return 'INVALID_ACTION';
            if(a.role!=='pursuer'||p.role_epoch!==a.epoch||now<a.enabled)return 'ATTACK_NOT_ALLOWED';
            if(a.stone>now||a.hide||a.attack)return 'ACTOR_BUSY';if(now<a.cooldown)return 'ATTACK_COOLDOWN';
            a.interaction=null;const length=Math.hypot(p.aim_x,p.aim_y);a.attack={due:now+R.AttackWindupMs,x:p.aim_x/length,y:p.aim_y/length,epoch:a.epoch};
            const sound=this.movement.position(id);this.patrols.hearAttack({x:sound.x,y:sound.y},now);
            a.cooldown=now+R.AttackCooldownMs;this.movement.stop(id);this.movement.block(id,true);return 'OK';
        }
        const p=value.payload;
        if(!exact(p,['target_id','phase'])||typeof p.target_id!=='string'||p.target_id.length>128||!['begin','cancel'].includes(p.phase))return 'INVALID_ACTION';
        if(p.phase==='cancel'){this.exitHide(a,now);return 'OK';}
        if(a.stone>now||a.hide||a.attack||a.interaction)return 'ACTOR_BUSY';
        const target=this.context(id,now);if(!target||target.id!==p.target_id)return 'TARGET_CHANGED';
        if(target.kind==='hide'){
            this.occupied.set(target.id,id);a.hide=target.id;a.interaction={target:target.id,due:now+R.HideEnterMs};this.movement.stop(id);return 'OK';
        }
        if(['memory','public','survey','submit'].includes(target.kind)){a.interaction={target:target.id,kind:target.kind,due:now+(target.kind==='public'?R.PublicInteractionMs:target.kind==='survey'?R.ObjectiveSurveyMs:target.kind==='submit'?R.ObjectiveSubmitMs:R.MemoryPickupMs)};this.movement.stop(id);return 'OK';}
        return this.pickup(a,target.id,now)?'OK':'TARGET_CHANGED';
    }
    private pickup(a:Actor,id:string,now:number){
        const item=this.drops.get(id);if(!item||!this.hasCapacity(a,item.kind)||item.expires<=now||(item.owner===a.id&&now<item.unlock)||!this.reachable(a.id,item.x,item.y)||a.health<=0||a.stone>now||a.hidden)return false;
        if(item.kind==='health'){if(a.health>=R.InitialHealth)return false;a.health++;}
        else if(item.kind==='memory')a.inventory.memory+=item.amount;
        else a.inventory.items.push({id:item.id,kind:item.kind,variant:item.variant});
        const record=this.instances.get(id)!;record.state=item.kind==='health'||item.kind==='memory'?'consumed':'carried';record.owner=a.id;record.position=null;record.pickup_lock_actor_id='';record.pickup_lock_until_tick=0;
        this.drops.delete(id);this.refreshObjectives(now);return true;
    }
    private spawn(a:Actor,kind:Drop['kind'],amount:number,now:number,id?:string,variant?:string){
        const p=dropPosition(this.movement.position(a.id));const key=id??'drop-'+this.hash('drop:'+(++this.serial)).slice(0,24);
        if(this.drops.has(key))throw Error('DUPLICATE_DROP');
        this.drops.set(key,{id:key,kind,variant,amount,x:p.x,y:p.y,owner:a.id,unlock:now+R.OwnerPickupDelayMs,expires:kind==='health'?now+R.HealthDropLifetimeMs:R.DurationSeconds*1000});
        this.instances.set(key,{id:key,match_id:this.matchId,kind,variant,amount,state:'dropped',owner:'',position:{x:p.x,y:p.y},spawn_tick:this.instances.get(key)?.spawn_tick??Math.floor(now/map.tick_ms),expire_tick:Math.ceil(this.drops.get(key)!.expires/map.tick_ms),pickup_lock_actor_id:a.id,pickup_lock_until_tick:Math.ceil((now+R.OwnerPickupDelayMs)/map.tick_ms)});
        this.emit('item.spawned',now,[a.id],{instance_id:key,kind,amount});
    }
    private hit(a:Actor,now:number,attacker:string){
        a.lastHit={id:attacker,time:now};a.health=Math.max(0,a.health-R.AttackDamage);a.stone=now+R.StoneMs;a.protect=now+R.PlayerProtectionMs;a.attack=null;this.exitHide(a,now);this.movement.stop(a.id);
        this.emit('combat.hit',now,[a.id,attacker],{attacker_id:attacker,target_id:a.id,health:a.health,damage:R.AttackDamage});
        this.emit('actor.stone_changed',now,[a.id],{actor_id:a.id,stone:true});
        this.spawn(a,'health',1,now);
        const memory=Math.ceil(a.inventory.memory*.2);if(memory){a.inventory.memory-=memory;this.spawn(a,'memory',memory,now);}
        const selected=[...a.inventory.items].filter(i=>i.kind==='relic'||i.kind==='box').sort((x,y)=>Number(x.kind!=='relic')-Number(y.kind!=='relic')||compare(x.id,y.id))[0];
        if(selected){a.inventory.items=a.inventory.items.filter(i=>i.id!==selected.id);this.spawn(a,selected.kind,1,now,selected.id,selected.variant);}
        if(a.health===0){
            this.eliminated.set(a.id,'player_attack');
            this.objectives.recordElimination(a.id,attacker);
            this.emit('actor.eliminated',now,[a.id,attacker],{actor_id:a.id,attacker_id:attacker,reason:'player_attack'});
            if(a.inventory.memory){this.spawn(a,'memory',a.inventory.memory,now);a.inventory.memory=0;}
            for(const item of a.inventory.items)this.spawn(a,item.kind,1,now,item.id,item.variant);a.inventory.items=[];
        }
    }
    private npcEliminate(id:string,source:string,now:number){
        const a=this.actors.get(id);if(!a||a.health<=0||a.hidden||this.frozen)return;
        const reason=source.startsWith('boss:')?'boss':'patrol';this.eliminated.set(id,reason);
        const attacker=a.lastHit&&now-a.lastHit.time<=R.IndirectKillMs?a.lastHit.id:'';
        a.health=0;a.attack=null;a.stone=0;this.exitHide(a,now);this.movement.stop(id);this.movement.block(id,true);
        this.objectives.recordElimination(id,attacker);this.results.indirectKill(attacker,id);
        this.emit('actor.eliminated',now,attacker?[id,attacker]:[id],{actor_id:id,attacker_id:attacker,source_id:source,reason});
        if(a.inventory.memory){this.spawn(a,'memory',a.inventory.memory,now);a.inventory.memory=0;}
        for(const item of a.inventory.items)this.spawn(a,item.kind,1,now,item.id,item.variant);a.inventory.items=[];
    }
    private resolveAttack(a:Actor,now:number){
        const attack=a.attack!;a.attack=null;if(a.health<=0||a.stone>now||a.hidden||a.epoch!==attack.epoch||a.role!=='pursuer')return;
        const origin=this.movement.position(a.id),cos=Math.cos(R.AttackAngleDegrees/2*Math.PI/180);
        const victims=[...this.actors.values()].filter(b=>{
            if(b===a||b.health<=0||b.hidden||b.protect>now)return false;
            const p=this.movement.position(b.id),dx=p.x-origin.x,dy=p.y-origin.y,distance=Math.hypot(dx,dy);
            return distance<=R.AttackRange&&(distance===0||(dx*attack.x+dy*attack.y)/distance>=cos)&&lineOfSight(origin.x,origin.y,p.x,p.y);
        }).sort((x,y)=>this.distance(x.id,origin.x,origin.y)-this.distance(y.id,origin.x,origin.y)||compare(x.id,y.id));
        if(victims.length)this.hit(victims[0],now,a.id);
    }
    advance(now:number,freeze=false){
        if(now<this.now)throw Error('BACKWARDS_GAME_CLOCK');const activityDt=Math.min(map.tick_ms,now-this.now);this.now=now;
        if(!this.frozen)for(const [id,since] of this.disconnected){
            if(freeze||now>=R.DurationSeconds*1000)this.eliminate(id,'offline_at_freeze',R.DurationSeconds*1000);
            else if(now-since>=R.ReconnectGraceMs)this.eliminate(id,'disconnect_timeout',now);
        }
        if(freeze||now>=R.DurationSeconds*1000)this.frozen=true;
        if(this.frozen){this.director.dispose();this.contributionFrozen=this.contribution.freeze([...this.actors.values()].map(a=>({id:a.id,victory:a.health>0&&!this.disconnected.has(a.id)&&this.objectives.view(a.id,now).objective?.state==='accepted',stories:a.inventory.items.filter(i=>i.kind==='story').map(i=>i.id)})));this.results.freeze([...this.actors.values()].map(a=>({id:a.id,alive:a.health>0,online:!this.disconnected.has(a.id),accepted:this.objectives.view(a.id,now).objective?.state==='accepted',memory:a.inventory.memory,stories:a.inventory.items.filter(i=>i.kind==='story'&&i.variant).map(i=>i.variant!)})));this.patrols.advance(now,[],[],()=>{},true);this.boss.advance(now,[],[],[],()=>{},()=>{},true);for(const a of this.actors.values()){a.attack=null;a.interaction=null;this.movement.stop(a.id);}this.movement.advance(now,true);return;}
        this.director.advance(now,[...this.actors.values()].filter(a=>a.health>0).length,this.recentRules,map.decorative_doors.length?['B001','B002','B003']:['B001','B002']);
        if(now>=225000&&!this.directorBossFrozen){const candidate=this.director.boss(this.boss.candidate);this.boss.selectCandidate(candidate);this.directorBossFrozen=true;}
        for(const effective of switches){
            const warning=effective-R.IdentityWarningSeconds*1000;
            if(warning>this.lastBoundary&&warning<=now){this.warning=this.plan(effective);this.emit('role.warning',warning,[...this.actors.keys()],{effective_tick:effective/map.tick_ms});this.emit('rule.warning',warning,[...this.actors.keys()],{effective_tick:effective/map.tick_ms,rule_id:this.warning.rule,closing_hides:this.warning.closing});}
            if(effective>this.lastBoundary&&effective<=now)this.rotate(effective);
        }
        this.lastBoundary=now;
        this.supply.advance(now,item=>{if(this.instances.has(item.id))throw Error('DUPLICATE_SUPPLY');this.drops.set(item.id,item);
            this.instances.set(item.id,{id:item.id,match_id:this.matchId,kind:item.kind,variant:item.variant,amount:item.amount,state:'ground',owner:'',position:{x:item.x,y:item.y},spawn_tick:Math.floor(now/map.tick_ms),expire_tick:Math.ceil(item.expires/map.tick_ms),pickup_lock_actor_id:'',pickup_lock_until_tick:0});});
        this.bots.advance(now,{view:id=>this.view(id),position:id=>this.movement.position(id),input:(id,value,time)=>this.input(id,value,time),action:(id,value,time)=>this.action(id,value,time)});
        // Apply current input before locked attacks resolve, so moving out at the deadline can evade.
        for(const a of this.actors.values())this.movement.block(a.id,a.health<=0||a.stone>now||a.hidden||!!a.hide||!!a.attack);
        const before=[...this.actors.keys()].map(id=>this.movement.position(id));
        this.movement.advance(now);
        for(const p of before){const after=this.movement.position(p.actor_id);if(!this.disconnected.has(p.actor_id)&&(p.x!==after.x||p.y!==after.y))this.contribution.activity(p.actor_id,now,activityDt,after.x,after.y);}
        // One footprint per actor per 200ms, independent of snapshot recipients.
        if(this.rule==='R001'&&Math.floor(now/200)!==Math.floor((now-map.tick_ms)/200))for(const p of before){const after=this.movement.position(p.actor_id);if(p.x!==after.x||p.y!==after.y)this.footprints.push({x:p.x,y:p.y,expires:now+R.FootprintLifetimeMs});}

        for(const a of [...this.actors.values()].sort((a,b)=>compare(a.id,b.id)))if(a.attack&&a.attack.due<=now)this.resolveAttack(a,now);
        this.patrols.advance(now,[...this.actors.values()].filter(a=>a.health>0&&!a.hidden).map(a=>({id:a.id,...this.movement.position(a.id)})),
            this.footprints.filter(p=>p.expires>now),(id,source)=>this.npcEliminate(id,source,now),false,this.objectives.aiClues(now),id=>{if(this.isAlive(id))this.results.escape(id);});
        const living=[...this.actors.values()].filter(a=>a.health>0),roomCounts=new Map<string,number>();
        for(const a of living){const room=roomOf(this.movement.position(a.id));roomCounts.set(room,(roomCounts.get(room)??0)+1);}
        this.boss.advance(now,living.filter(a=>!a.hidden).map(a=>({id:a.id,...this.movement.position(a.id)})),living.map(a=>this.movement.position(a.id)),[...roomCounts].map(([room,count])=>({room,count})),(id,source)=>this.npcEliminate(id,source,now),hide=>{
            const id=this.occupied.get(hide),a=id?this.actors.get(id):null;if(a){this.exitHide(a,now);a.protect=Math.max(a.protect,now+R.ForcedExitProtectionMs);this.emit('boss.hide_opened',now,[a.id],{hide_id:hide});}
        },false,this.objectives.aiClues(now));
        this.objectives.advance(now,this.objectiveActors());
        for(const a of [...this.actors.values()].sort((a,b)=>(a.interaction?.due??Infinity)-(b.interaction?.due??Infinity)||compare(a.id,b.id))){
            if(a.stone>0&&a.stone<=now&&a.health>0){a.stone=0;this.emit('actor.stone_changed',now,[a.id],{actor_id:a.id,stone:false});}
            if(a.hidden&&now>=a.hideUntil)this.exitHide(a,now);
            if(a.interaction){
                const point=a.hide?map.hiding.find(p=>p.id===a.hide):a.interaction.kind==='survey'?this.objectives.surveyPoints(a.id).find(p=>p.id===a.interaction!.target&&!p.completed):a.interaction.kind==='submit'?(this.objectives.view(a.id,now).objective?.state==='ready'?this.objectives.submitPoints(now).find(p=>p.id===a.interaction!.target):null):this.supply.nodes.find(n=>n.id===a.interaction!.target)??this.drops.get(a.interaction.target);
                if(a.health<=0||a.stone>now||!point||!this.reachable(a.id,point.x,point.y)){this.exitHide(a,now);}
                else {
                    const duration=a.hide?R.HideEnterMs:a.interaction.kind==='public'?R.PublicInteractionMs:a.interaction.kind==='survey'?R.ObjectiveSurveyMs:a.interaction.kind==='submit'?R.ObjectiveSubmitMs:R.MemoryPickupMs;
                    const pos=this.movement.position(a.id);
                    if(!this.disconnected.has(a.id))this.contribution.activity(a.id,now,Math.max(0,Math.min(now,a.interaction.due)-Math.max(now-activityDt,a.interaction.due-duration)),pos.x,pos.y);
                    if(now>=a.interaction.due){
                    if(a.hide){a.hidden=true;a.hideUntil=a.interaction.due+R.HideMaximumMs;a.interaction=null;this.movement.stop(a.id);}
                    else if(a.interaction.kind==='survey'){this.objectives.finishSurvey(a.id,a.interaction.target,now);a.interaction=null;}
                    else if(a.interaction.kind==='submit'){
                        const consumed=this.objectives.accept(a.id,this.objectiveActors().find(b=>b.id===a.id)!,now);
                        if(consumed){for(const id of consumed){const record=this.instances.get(id)!;record.state='consumed';record.owner='';record.position=null;}a.inventory.items=a.inventory.items.filter(i=>!consumed.includes(i.id));}
                        a.interaction=null;
                    }
                    else if(this.supply.nodes.some(n=>n.id===a.interaction!.target)){
                        const id=a.interaction.target;
                        if(this.supply.complete(id,a.id,now)){this.results.publicTask(a.id,id);this.contribution.publicTask(a.id,id);a.inventory.memory+=R.PublicMemoryReward;
                            this.emit('public.completed',now,[...this.actors.keys()],{node_id:id,progress:this.supply.progress});
                            for(const other of this.actors.values())if(other!==a&&other.interaction?.target===id){other.interaction=null;this.emit('public.already_completed',now,[other.id],{node_id:id});}}
                        else this.emit('public.already_completed',now,[a.id],{node_id:id});
                        a.interaction=null;
                    }else{this.pickup(a,a.interaction.target,now);a.interaction=null;}
                    }
                }
            }
            this.movement.block(a.id,a.health<=0||a.stone>now||a.hidden||!!a.hide||!!a.attack);
        }
        this.refreshObjectives(now);
        if(this.rule==='R004'&&now>=this.nextMemoryClue){
            this.boss.rememberRooms([...this.actors.values()].filter(a=>a.health>0&&!this.disconnected.has(a.id)&&a.inventory.items.some(i=>i.kind==='story')).map(a=>roomOf(this.movement.position(a.id))));
            this.nextMemoryClue+= (Math.floor((now-this.nextMemoryClue)/R.MemoryTrackingIntervalMs)+1)*R.MemoryTrackingIntervalMs;
        }
        this.footprints=this.footprints.filter(p=>p.expires>now);
        for(const [id,item] of this.drops)if(item.expires<=now){this.drops.delete(id);this.instances.get(id)!.state='expired';}
    }
    contributionHandoff(){if(!this.contributionFrozen)throw Error('ROUND_NOT_FROZEN');return {scope:'development',facts:structuredClone(this.contributionFrozen),calculation:calculateContribution(this.contributionFrozen,new Set<string>())};}
    result(id:string){if(!this.actors.has(id))throw Error('ACTOR_NOT_FOUND');return this.results.result(id);}
    private watchable(id:string){const a=this.actors.get(id);return !!a&&a.health>0&&!a.hide&&!a.hidden&&!this.disconnected.has(id);}
    spectate(id:string,message:any):string {
        if(!exact(message,['type','target_actor_id'])||message.type!=='spectate'||typeof message.target_actor_id!=='string'||message.target_actor_id.length>128)return 'INVALID_SPECTATE';
        if(!this.actors.has(id)||this.isAlive(id)||this.frozen||this.disconnected.has(id))return 'SPECTATE_NOT_ALLOWED';
        if(message.target_actor_id&&!this.watchable(message.target_actor_id))return 'TARGET_UNAVAILABLE';
        if(message.target_actor_id)this.watching.set(id,message.target_actor_id);else this.watching.delete(id);return 'OK';
    }
    spectatorView(id:string){
        if(!this.actors.has(id)||this.isAlive(id))return null;
        const candidates=[...this.actors.keys()].filter(other=>this.watchable(other)).sort(compare).map(actor_id=>({actor_id,is_bot:!!this.identities[actor_id]?.isBot}));
        let target=this.watching.get(id)??'';if(!this.watchable(target)){this.watching.delete(id);target='';}
        if(!target)return {candidates,target_actor_id:'',motion:null,world:null};
        const {motion,gameplay:g}=this.view(target),a=this.actors.get(target)!;
        const point=(p:{actor_id:string;x:number;y:number})=>({actor_id:p.actor_id,x:p.x,y:p.y});
        return {candidates,target_actor_id:target,motion:{self:point(motion.self),visible:motion.visible.map(point)},world:{
            target:{actor_id:target,health:a.health,alive:true,stone:a.stone>this.now,pending_attack:!!a.attack},
            boss_phase:g.boss_phase,decorative_doors:g.decorative_doors,visible:g.visible,items:g.items,nodes:g.nodes.map(({reserved,...node})=>node),npcs:g.npcs,
            submit_points:g.submit_points,public_progress:g.public_progress,rule_id:g.rule_id,closed_hides:g.closed_hides,frozen:g.frozen}};
    }
    view(id:string){
        const a=this.actors.get(id);if(!a)throw Error('ACTOR_NOT_FOUND');const now=this.now;
        const range=map.visibility*(this.rule==='R002'?.8:1),position=this.movement.position(id);
        const motion=this.movement.view(id,range,other=>!this.actors.get(other)!.hidden);
        const visible=new Set(motion.visible.map(p=>p.actor_id));
        const inView=(p:{x:number;y:number})=>Math.hypot(p.x-position.x,p.y-position.y)<=range&&lineOfSight(position.x,position.y,p.x,p.y);
        return {motion,gameplay:{
            submit_points:this.objectives.submitPoints(now),survey_points:this.objectives.surveyPoints(id),
            boss_phase:this.boss.publicPhase(),decorative_doors:this.boss.decorativeDoors(),npcs:[...this.patrols.view(position,range),...this.boss.view(position,range)],public_progress:this.supply.progress,result_preview:this.results.preview(id),
            nodes:this.supply.nodes.filter(inView).map(n=>({...n,reserved:!this.supply.allowed(n.id,id,now)})),
            self:{...this.objectives.view(id,now),health:a.health,alive:a.health>0,role:a.role,role_epoch:a.epoch,attack_enabled_tick:Number.isFinite(a.enabled)?Math.ceil(a.enabled/map.tick_ms):-1,
                cooldown_remaining_ms:Math.max(0,a.cooldown-now),stone_remaining_ms:Math.max(0,a.stone-now),protection_remaining_ms:Math.max(0,a.protect-now),
                hide_state:a.hidden?'hidden':a.hide?'entering':'none',hide_id:a.hide,hide_remaining_ms:a.hidden?Math.max(0,a.hideUntil-now):a.interaction?Math.max(0,a.interaction.due-now):0,
                hide_warning:a.hidden&&a.hideUntil-now<=R.HideWarningMs,action_ack:a.actionAck,context:this.context(id),pending_attack:!!a.attack,attack_aim_x:a.attack?.x??0,attack_aim_y:a.attack?.y??0,
                interaction_kind:a.interaction?(a.hide?'hide':a.interaction.kind??'memory'):null,
                interaction_target:a.interaction?.target??null,interaction_remaining_ms:a.interaction?Math.max(0,a.interaction.due-now):0,
                connection_state:this.disconnected.has(id)?'disconnected':'online',reconnect_remaining_ms:this.disconnected.has(id)?Math.max(0,R.ReconnectGraceMs-(this.now-this.disconnected.get(id)!)):0,elimination_reason:this.eliminated.get(id)??'',
                memory:a.inventory.memory,items:structuredClone(a.inventory.items)},
            rule_id:this.rule,warning:this.warning?{effective_tick:this.warning.effective/map.tick_ms,rule_id:this.warning.rule,closing_hides:[...this.warning.closing],closing_soon:this.warning.effective-now<=3000}:null,
            closed_hides:[...this.closed],visible:[...this.actors.values()].filter(b=>visible.has(b.id)).map(b=>({actor_id:b.id,health:b.health,alive:b.health>0,stone:b.stone>now,pending_attack:!!b.attack})),
            footprints:this.footprints.filter(p=>this.reachable(id,p.x,p.y,map.visibility)).map(p=>({x:p.x,y:p.y,remaining_ms:p.expires-now})),
            items:[...this.drops.values()].filter(inView).map(p=>({id:p.id,kind:p.kind,variant:p.variant,amount:p.amount,x:p.x,y:p.y,remaining_ms:p.expires-now})),
            events:this.events.filter(e=>e.audience.includes(id)).map(({audience,...event})=>structuredClone(event)),frozen:this.frozen
        }};
    }
}
