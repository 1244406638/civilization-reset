import { RoomMap as map } from '../shared/map-generated.ts';
import * as R from '../shared/rules-generated.ts';
import { walkable,lineOfSight } from './movement.ts';

export interface Point {x:number;y:number;}
export interface PerceivedActor extends Point {id:string;}
interface Guard extends Point {
    id:string;state:string;aim_x:number;aim_y:number;until:number;
    chaseActor:string;chaseSince:number;escapeActor:string;lastSeen:number;lastPoint:Point|null;routeIndex:number;path:Point[];destination:string;
}
const distance=(a:Point,b:Point)=>Math.hypot(a.x-b.x,a.y-b.y);
const compare=(a:string,b:string)=>a<b?-1:a>b?1:0;
// Check the complete swept segment with the same body radius as player movement.
export function clearPath(a:Point,b:Point){
    const steps=Math.max(1,Math.ceil(distance(a,b)/100));
    for(let i=0;i<=steps;i++)if(!walkable(a.x+(b.x-a.x)*i/steps,a.y+(b.y-a.y)*i/steps))return false;
    return true;
}
const cell=1000,columns=Math.floor(map.width/cell),rows=Math.floor(map.height/cell);
const node=(key:number):Point=>({x:(key%columns+.5)*cell,y:(Math.floor(key/columns)+.5)*cell});
const legal=Array.from({length:columns*rows},(_,i)=>walkable(node(i).x,node(i).y));
function nearby(p:Point){
    const x=Math.floor(p.x/cell),y=Math.floor(p.y/cell),found:number[]=[];
    for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){
        const bx=x+dx,by=y+dy,k=by*columns+bx;
        if(bx>=0&&bx<columns&&by>=0&&by<rows&&legal[k]&&clearPath(p,node(k)))found.push(k);
    }
    return found.sort((a,b)=>distance(p,node(a))-distance(p,node(b))||a-b);
}
/** Static development map navigation. Never teleports or crosses blocked door edges. */
export function route(from:Point,to:Point):Point[]{
    if(clearPath(from,to))return [{...to}];
    const starts=nearby(from),goals=new Set(nearby(to));if(!starts.length||!goals.size)return [];
    const parents=new Map<number,number>(),queue:number[]=[];
    for(const s of starts){parents.set(s,-1);queue.push(s);}
    for(let index=0;index<queue.length;index++){
        const k=queue[index];
        if(goals.has(k)){const path:Point[]=[{...to}];let cur=k;while(cur!==-1){path.push(node(cur));cur=parents.get(cur)!;}return path.reverse();}
        const x=k%columns,y=Math.floor(k/columns);
        for(const [dx,dy] of [[1,0],[0,1],[-1,0],[0,-1]]){
            const nx=x+dx,ny=y+dy,n=ny*columns+nx;
            if(nx<0||ny<0||nx>=columns||ny>=rows||!legal[n]||parents.has(n)||!clearPath(node(k),node(n)))continue;
            parents.set(n,k);queue.push(n);
        }
    }
    return [];
}
const developmentRoute=map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2}));
export class Patrols {
    private guards:Guard[]=[];private started=false;private retired=false;private clock=0;
    private points:readonly Point[];
    // Optional trusted level fixture, never supplied by a client.
    constructor(points:readonly Point[]=developmentRoute){
        if(!points.length||points.some(p=>!walkable(p.x,p.y)))throw Error('INVALID_PATROL_ROUTE');this.points=points.map(p=>({...p}));
    }
    /** Approved Demo sound: a one-shot position, never an actor tracker. */
    hearAttack(point:Point,now:number){
        if(this.retired||now<R.SafetyEndsSeconds*1000||now>=R.FinalStartsSeconds*1000)return;
        for(const g of this.guards)if(distance(g,point)<=R.PatrolSoundRange&&lineOfSight(g.x,g.y,point.x,point.y)){
            g.lastPoint={x:point.x,y:point.y};g.lastSeen=now;
        }
    }
    private walk(g:Guard,to:Point,speed:number,dt:number){
        const destination=Math.floor(to.x/cell)+':'+Math.floor(to.y/cell);
        if(clearPath(g,to)){g.path=[{...to}];g.destination=destination;}
        else if(destination!==g.destination||!g.path.length){g.path=route(g,to);g.destination=destination;}
        let remaining=speed*dt/1000;
        while(remaining>0&&g.path.length){const next=g.path[0],length=distance(g,next);
            if(length<.01){g.path.shift();continue;}
            const step=Math.min(remaining,length),x=g.x+(next.x-g.x)*step/length,y=g.y+(next.y-g.y)*step/length;
            if(!clearPath(g,{x,y})){g.path=[];break;}g.x=x;g.y=y;remaining-=step;
            if(step===length)g.path.shift();
        }
    }
    advance(now:number,actors:readonly PerceivedActor[],footprints:readonly Point[],eliminate:(actor:string,source:string)=>void,freeze=false,roomClues:readonly {room:string}[]=[],escaped:(actor:string)=>void=()=>{}){
        if(now<this.clock)throw Error('BACKWARDS_PATROL_CLOCK');
        const dt=Math.min(map.tick_ms,now-this.clock);this.clock=now;
        if(freeze||now>=R.FinalStartsSeconds*1000){this.retired=true;this.guards=[];return;}
        if(this.retired||now<R.SafetyEndsSeconds*1000)return;
        if(!this.started){this.started=true;this.guards=Array.from({length:R.PatrolCount},(_,i)=>{
            const index=Math.floor(i*this.points.length/R.PatrolCount),p=this.points[index];
            return {...p,id:'patrol-'+(i+1),state:'patrol',aim_x:1,aim_y:0,until:0,chaseActor:'',chaseSince:0,escapeActor:'',lastSeen:-Infinity,lastPoint:null,routeIndex:index,path:[],destination:''};
        });}
        const killed=new Set<string>();
        for(const g of this.guards){
            const candidates=actors.filter(a=>!killed.has(a.id)&&distance(g,a)<=R.PatrolSight&&lineOfSight(g.x,g.y,a.x,a.y)).sort((a,b)=>distance(g,a)-distance(g,b)||compare(a.id,b.id));
            if(g.state==='telegraph'){
                if(now<g.until)continue;
                const cos=Math.cos(R.PatrolAttackAngleDegrees*Math.PI/360);
                const victim=candidates.find(a=>{const d=distance(g,a);return d<=R.PatrolAttackRange&&(d===0||((a.x-g.x)*g.aim_x+(a.y-g.y)*g.aim_y)/d>=cos);});
                if(victim){eliminate(victim.id,g.id);killed.add(victim.id);}g.state='recover';g.until=now+R.PatrolRecoveryMs;continue;
            }
            if(g.state==='recover'){if(now<g.until)continue;g.state='patrol';}
            const target=candidates[0];
            if(target){
                if(g.chaseActor!==target.id){g.chaseActor=target.id;g.chaseSince=now;g.escapeActor='';}
                else if(now-g.chaseSince>=R.EscapeChaseMs)g.escapeActor=target.id;
                g.lastPoint={x:target.x,y:target.y};g.lastSeen=now;g.state='chase';
                const d=distance(g,target);
                if(d<=R.PatrolAttackRange){g.chaseActor='';g.aim_x=d?(target.x-g.x)/d:1;g.aim_y=d?(target.y-g.y)/d:0;g.state='telegraph';g.until=now+R.PatrolWindupMs;g.path=[];continue;}
                this.walk(g,target,R.PatrolChaseSpeed,dt);continue;
            }
            g.chaseActor='';
            // Footprints contain points only, never actor IDs or a hidden actor's live position.
            const clue=footprints.filter(p=>distance(g,p)<=R.PatrolSight&&lineOfSight(g.x,g.y,p.x,p.y)).sort((a,b)=>distance(g,a)-distance(g,b)||a.x-b.x||a.y-b.y)[0]??roomClues.map(c=>map.rooms.find(r=>r.id===c.room)).filter(r=>!!r).map(r=>({x:r!.x+r!.w/2,y:r!.y+r!.h/2})).sort((a,b)=>distance(g,a)-distance(g,b)||a.x-b.x||a.y-b.y)[0];
            if(clue&&(!g.lastPoint||distance(g.lastPoint,clue)>.01)){g.lastPoint={...clue};g.lastSeen=now;}
            if(g.lastPoint&&now-g.lastSeen<R.PatrolForgetMs){g.state='investigate';this.walk(g,g.lastPoint,R.PatrolChaseSpeed,dt);}
            else{if(g.escapeActor){escaped(g.escapeActor);g.escapeActor='';}g.lastPoint=null;g.state='patrol';if(distance(g,this.points[g.routeIndex])<100)g.routeIndex=(g.routeIndex+1)%this.points.length;this.walk(g,this.points[g.routeIndex],R.PatrolSpeed,dt);}
        }
    }
    view(position:Point,range:number){return this.guards.filter(g=>distance(g,position)<=range&&lineOfSight(g.x,g.y,position.x,position.y)).map(g=>({
        id:g.id,kind:'patrol',x:Math.round(g.x),y:Math.round(g.y),state:g.state,aim_x:g.aim_x,aim_y:g.aim_y,
        telegraph_remaining_ms:g.state==='telegraph'?Math.max(0,g.until-this.clock):0
    }));}
}
