import { RoomMap as map } from '../shared/map-generated.ts';

export interface Position {actor_id:string;x:number;y:number;ack:number;}
interface Actor extends Position {dx:number;dy:number;received:number;blocked:boolean;}
export function walkable(x:number,y:number):boolean {
    if(!Number.isFinite(x)||!Number.isFinite(y)||x<map.radius||y<map.radius||x>map.width-map.radius||y>map.height-map.radius)return false;
    return !map.walls.some(w=>{
        const dx=x-Math.max(w.x,Math.min(x,w.x+w.w)),dy=y-Math.max(w.y,Math.min(y,w.y+w.h));
        return dx*dx+dy*dy<map.radius*map.radius;
    });
}
export function lineOfSight(x:number,y:number,bx:number,by:number):boolean {
    return !map.walls.some(w=>{
        let lo=0,hi=1;
        for(const [start,delta,min,max] of [[x,bx-x,w.x,w.x+w.w],[y,by-y,w.y,w.y+w.h]]){
            if(delta===0){if(start<min||start>max)return false;continue;}
            const a=(min-start)/delta,b=(max-start)/delta;
            lo=Math.max(lo,Math.min(a,b));hi=Math.min(hi,Math.max(a,b));if(lo>hi)return false;
        }
        return true;
    });
}
export class Movement {
    private actors=new Map<string,Actor>();
    private frozen=false;
    constructor(ids:string[],spawns:readonly {x:number;y:number}[]=map.spawns){
        if(ids.length>50||new Set(ids).size!==ids.length)throw Error('INVALID_ROSTER');
        ids.forEach((id,i)=>{const point=spawns[i];if(!point||!walkable(point.x,point.y))throw Error('INVALID_SPAWN');
            this.actors.set(id,{actor_id:id,...point,ack:0,dx:0,dy:0,received:-Infinity,blocked:false});});
    }
    input(id:string,value:any,now:number):boolean {
        const actor=this.actors.get(id);
        if(this.frozen||!actor||!value||Object.keys(value).sort().join(',')!=='seq,type,x,y'||value.type!=='move'||
            !Number.isSafeInteger(value.seq)||value.seq<=actor.ack||!Number.isFinite(value.x)||!Number.isFinite(value.y)||Math.abs(value.x)>1||Math.abs(value.y)>1)return false;
        const length=Math.max(1,Math.hypot(value.x,value.y));actor.dx=value.x/length;actor.dy=value.y/length;actor.ack=value.seq;actor.received=now;return true;
    }
    stop(id:string){const actor=this.actors.get(id);if(actor){actor.dx=actor.dy=0;actor.received=-Infinity;}}
    block(id:string,blocked:boolean){const actor=this.actors.get(id);if(actor){actor.blocked=blocked;if(blocked)this.stop(id);}}
    position(id:string):Position {const a=this.actors.get(id);if(!a)throw Error('ACTOR_NOT_FOUND');return {actor_id:id,x:a.x,y:a.y,ack:a.ack};}
    advance(now:number,freeze=false){
        if(freeze)this.frozen=true;if(this.frozen)return;
        const distance=map.speed*map.tick_ms/1000;
        for(const actor of this.actors.values()){
            if(actor.blocked||now-actor.received>=map.input_timeout_ms)continue;
            const x=actor.x+actor.dx*distance,y=actor.y+actor.dy*distance;
            if(walkable(x,actor.y))actor.x=x;
            if(walkable(actor.x,y))actor.y=y;
        }
    }
    view(id:string,range=map.visibility,include:(id:string)=>boolean=()=>true){
        const self=this.actors.get(id);if(!self)throw Error('ACTOR_NOT_FOUND');
        const publicPosition=(a:Actor):Position=>({actor_id:a.actor_id,x:Math.round(a.x),y:Math.round(a.y),ack:a.ack});
        return {self:publicPosition(self),visible:[...this.actors.values()].filter(a=>a!==self&&include(a.actor_id)&&Math.hypot(a.x-self.x,a.y-self.y)<=range&&lineOfSight(self.x,self.y,a.x,a.y)).map(publicPosition)};
    }
}
