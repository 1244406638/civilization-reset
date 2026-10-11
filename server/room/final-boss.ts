import { createHash } from 'node:crypto';
import { RoomMap as map } from '../shared/map-generated.ts';
import * as R from '../shared/rules-generated.ts';
import { clearPath,route } from './patrol.ts';
import { lineOfSight,walkable } from './movement.ts';
import { roomOf } from './objectives.ts';
export interface BossPoint {x:number;y:number;}
export interface BossActor extends BossPoint {id:string;}
export interface DecorativeDoor extends BossPoint {id:string;kind:'decoration';}
export class FinalBoss {
    private seed:string;candidate:string;
    private position:BossPoint|null=null;private state='waiting';private now=0;private until=0;
    private aim={x:1,y:0};private target='';private chaseSince=0;private lastTarget='';
    private destination:BossPoint|null=null;private path:BossPoint[]=[];private pathKey='';
    private nextSpecial=0;private charged=0;private marker:BossPoint|null=null;private markedId='';
    private scans=new Set<number>();private scanRooms:{room:string;count:number}[]=[];
    private memoryRooms:string[]=[];private idleRoom='';
    /** Demo: latest room-only sample is retained until investigated; never a player tracker. */
    rememberRooms(rooms:readonly string[]){
        if(this.now>=R.FinalStartsSeconds*1000||this.state==='frozen')return;
        this.memoryRooms=[...new Set(rooms.filter(id=>map.rooms.some(r=>r.id===id)))].sort();
    }
    private doors:(DecorativeDoor&{destroyed:boolean})[];
    constructor(seed:string,doors:readonly DecorativeDoor[]=[],candidate?:string){
        this.seed=seed;
        const protectedPoints=[...map.spawns,...map.hiding,...map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2}))];
        if(new Set(doors.map(d=>d.id)).size!==doors.length||doors.some(d=>d.kind!=='decoration'||!d.id||!Number.isFinite(d.x)||!Number.isFinite(d.y)||!walkable(d.x,d.y)||protectedPoints.some(p=>Math.hypot(p.x-d.x,p.y-d.y)<2000)))throw Error('INVALID_DECORATIVE_WHITELIST');
        this.doors=doors.map(d=>({...d,destroyed:false}));
        const allowed=doors.length?['B001','B002','B003']:['B001','B002'];
        if(candidate&&!allowed.includes(candidate))throw Error('UNAVAILABLE_BOSS');
        this.candidate=candidate??allowed[this.number('candidate')%allowed.length];
    }
    selectCandidate(candidate:string){if(this.now>=225000)throw Error('BOSS_SELECTION_FROZEN');if(!(this.doors.length?['B001','B002','B003']:['B001','B002']).includes(candidate))throw Error('UNAVAILABLE_BOSS');this.candidate=candidate;}
    private number(key:string){return parseInt(createHash('sha256').update(this.seed+'|boss|'+key).digest('hex').slice(0,8),16);}
    private distance(a:BossPoint,b:BossPoint){return Math.hypot(a.x-b.x,a.y-b.y);}
    private perceived(actors:readonly BossActor[]){const p=this.position!;return actors.filter(a=>this.distance(a,p)<=map.visibility&&lineOfSight(p.x,p.y,a.x,a.y)).sort((a,b)=>this.distance(a,p)-this.distance(b,p)||a.id.localeCompare(b.id));}
    private move(to:BossPoint,dt:number){
        const p=this.position!,key=Math.floor(to.x/1000)+':'+Math.floor(to.y/1000);
        if(clearPath(p,to)){this.path=[{...to}];this.pathKey=key;}
        else if(this.pathKey!==key||!this.path.length){this.path=route(p,to);this.pathKey=key;}
        let remaining=R.BossSpeed*dt/1000;
        while(remaining>0&&this.path.length){const next=this.path[0],d=this.distance(p,next);if(d<.01){this.path.shift();continue;}const step=Math.min(remaining,d),q={x:p.x+(next.x-p.x)*step/d,y:p.y+(next.y-p.y)*step/d};if(!clearPath(p,q)){this.path=[];break;}this.aim={x:(q.x-p.x)/step,y:(q.y-p.y)/step};Object.assign(p,q);remaining-=step;if(step===d)this.path.shift();}
    }
    private retarget(){this.lastTarget=this.target;this.target='';this.destination=null;this.state='retarget';this.until=this.now+R.BossRetargetMs;this.path=[];}
    private special(actors:readonly BossActor[]){
        if(this.now<this.nextSpecial)return false;const p=this.position!;
        if(this.candidate==='B001'){
            const a=actors.find(a=>a.id===this.target)??actors[0];if(!a)return false;const d=this.distance(p,a);if(d===0)return false;
            this.aim={x:(a.x-p.x)/d,y:(a.y-p.y)/d};this.state='charge_warning';this.until=this.now+R.BossChargeWindupMs;this.charged=0;
        }else if(this.candidate==='B002'){
            const spots=map.hiding.filter(h=>roomOf(h)===roomOf(p));if(!spots.length)return false;
            const h=spots[this.number('search:'+this.now)%spots.length];this.marker={x:h.x,y:h.y};this.markedId=h.id;this.state='search';this.until=this.now+R.BossSearchWindupMs;
        }else{
            const doors=this.doors.filter(d=>!d.destroyed&&roomOf(d)===roomOf(p));if(!doors.length)return false;
            const d=doors[this.number('door:'+this.now)%doors.length];const distance=this.distance(p,d);if(distance>0)this.aim={x:(d.x-p.x)/distance,y:(d.y-p.y)/distance};this.marker={x:d.x,y:d.y};this.markedId=d.id;this.state='break';this.until=this.now+R.BossBreakWindupMs;
        }
        this.nextSpecial=this.now+R.BossSpecialIntervalMs;this.path=[];return true;
    }
    advance(now:number,actors:readonly BossActor[],spawnAvoid:readonly BossPoint[],roomCounts:readonly {room:string;count:number}[],kill:(id:string,source:string)=>void,openHide:(id:string)=>void,freeze=false,idleClues:readonly {room:string}[]=[]){
        if(now<this.now)throw Error('BACKWARDS_BOSS_CLOCK');const dt=Math.min(map.tick_ms,now-this.now);this.now=now;
        if(freeze||now>=R.DurationSeconds*1000){this.state='frozen';return;}
        if(now<R.FinalStartsSeconds*1000||this.state==='frozen')return;
        if(!this.position){
            const points=[...map.spawns,...map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2})),...map.hiding].filter(p=>walkable(p.x,p.y)).sort((a,b)=>{
                const clearance=(p:BossPoint)=>spawnAvoid.length?Math.min(...spawnAvoid.map(a=>this.distance(p,a))):Infinity;
                return clearance(b)-clearance(a)||this.number('spawn:'+a.x+':'+a.y)-this.number('spawn:'+b.x+':'+b.y);
            });this.position={x:points[0].x,y:points[0].y};this.state='enter';this.until=now+R.BossEntryMs;this.nextSpecial=this.until;
        }
        for(const second of [250,260,270,280,290])if(now>=second*1000&&!this.scans.has(second)){this.scans.add(second);this.scanRooms=roomCounts.filter(r=>r.count>0&&map.rooms.some(m=>m.id===r.room)).map(r=>({...r})).sort((a,b)=>b.count-a.count||a.room.localeCompare(b.room));}
        if(this.state==='enter'||this.state==='retarget'||this.state==='recover'){if(now<this.until)return;this.state='chase';}
        if(this.target&&now-this.chaseSince>=R.BossChaseMs){this.retarget();return;}
        const p=this.position,seen=this.perceived(actors);
        if(this.state==='search'||this.state==='break'){
            if(now<this.until)return;
            if(this.state==='search'){openHide(this.markedId);this.until=now+R.BossSearchRecoveryMs;}
            else{const d=this.doors.find(d=>d.id===this.markedId);if(d)d.destroyed=true;this.until=now+R.BossRecoveryMs;}
            this.marker=null;this.state='recover';return;
        }
        if(this.state==='charge_warning'){if(now<this.until)return;this.state='charge';}
        if(this.state==='charge'){
            let remaining=Math.min(R.BossChargeRange-this.charged,R.BossChargeSpeed*dt/1000);
            while(remaining>0){const step=Math.min(100,remaining),q={x:p.x+this.aim.x*step,y:p.y+this.aim.y*step};if(!clearPath(p,q)){this.state='recover';this.until=now+R.BossRecoveryMs;return;}
                const hit=this.perceived(actors).filter(a=>{const dx=a.x-p.x,dy=a.y-p.y,along=dx*this.aim.x+dy*this.aim.y;return along>=0&&along<=step&&Math.abs(dx*this.aim.y-dy*this.aim.x)<=R.BossChargeWidth/2;}).sort((a,b)=>this.distance(a,p)-this.distance(b,p))[0];
                Object.assign(p,q);this.charged+=step;remaining-=step;if(hit){kill(hit.id,'boss:'+this.candidate);this.retarget();return;}
            }
            if(this.charged>=R.BossChargeRange){this.state='recover';this.until=now+R.BossRecoveryMs;}return;
        }
        if(this.state==='telegraph'){
            if(now<this.until)return;const victim=seen.find(a=>{const d=this.distance(p,a);return d<=R.BossAttackRange&&(d===0||((a.x-p.x)*this.aim.x+(a.y-p.y)*this.aim.y)/d>=Math.cos(R.BossAttackAngleDegrees*Math.PI/360));});
            if(victim)kill(victim.id,'boss:'+this.candidate);this.state='recover';this.until=now+R.BossRecoveryMs;return;
        }
        let target=seen.find(a=>a.id===this.target);
        if(!this.target){target=seen.find(a=>a.id!==this.lastTarget)??seen[0];if(target){this.target=target.id;this.chaseSince=now;}}
        if(target){this.idleRoom='';this.destination={x:target.x,y:target.y};}
        if(this.special(seen))return;
        if(target&&this.distance(p,target)<=R.BossAttackRange){const d=this.distance(p,target);this.aim={x:d?(target.x-p.x)/d:1,y:d?(target.y-p.y)/d:0};this.state='telegraph';this.until=now+R.BossWindupMs;return;}
        // Only room-level, currently valid anti-idle clues; never interrupt locked actions.
        if(!this.target){
            const room=map.rooms.filter(r=>idleClues.some(c=>c.room===r.id)).sort((a,b)=>a.id<b.id?-1:a.id>b.id?1:0)[0];
            if(room){this.idleRoom=room.id;this.destination={x:room.x+room.w/2,y:room.y+room.h/2};}
            else if(this.idleRoom){this.idleRoom='';this.destination=null;}
        }
        if(!this.destination||this.distance(p,this.destination)<100){const memory=this.memoryRooms.shift(),clue=memory??this.scanRooms.shift()?.room;const room=clue?map.rooms.find(r=>r.id===clue)!:map.rooms[this.number('roam:'+Math.floor(now/1000))%map.rooms.length];this.destination={x:room.x+room.w/2,y:room.y+room.h/2};}
        this.move(this.destination,dt);
    }
    publicPhase(){return {candidate_id:this.now>=225000?this.candidate:'',state:this.state,scan_warning_ms:Math.max(0,...[250,260,270,280,290].map(s=>s*1000>this.now&&s*1000-this.now<=R.BossScanWarningMs?s*1000-this.now:0))};}
    decorativeDoors(){return this.doors.map(d=>({...d}));}
    view(position:BossPoint,range:number){const p=this.position;if(!p||this.state==='frozen'||this.distance(p,position)>range||!lineOfSight(p.x,p.y,position.x,position.y))return [];
        return [{id:'boss:'+this.candidate,kind:'boss',boss_id:this.candidate,...p,state:this.state,aim_x:this.aim.x,aim_y:this.aim.y,telegraph_remaining_ms:Math.max(0,this.until-this.now),range:this.state==='charge_warning'||this.state==='charge'?R.BossChargeRange-this.charged:R.BossAttackRange,angle:R.BossAttackAngleDegrees,width:R.BossChargeWidth,marker_x:this.marker?.x??p.x,marker_y:this.marker?.y??p.y}];}
}
