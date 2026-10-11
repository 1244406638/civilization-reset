import { createHash } from 'node:crypto';
import * as R from '../shared/rules-generated.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
import { walkable } from './movement.ts';

export interface GroundItem {id:string;kind:'health'|'memory'|'relic'|'box'|'story';variant?:string;amount:number;x:number;y:number;owner:string;unlock:number;expires:number;}
/** Development-map fallback: nearest configured legal ground anchor, stable ties. */
export function dropPosition(point:{x:number;y:number}):{x:number;y:number}{
    if(walkable(point.x,point.y))return {x:point.x,y:point.y};
    const x=Number.isFinite(point.x)?point.x:map.width/2,y=Number.isFinite(point.y)?point.y:map.height/2;
    const candidates=[...map.spawns,...map.hiding,...map.rooms.map(r=>({x:r.x+r.w/2,y:r.y+r.h/2}))]
        .filter(p=>walkable(p.x,p.y)).sort((a,b)=>Math.hypot(a.x-x,a.y-y)-Math.hypot(b.x-x,b.y-y)||a.x-b.x||a.y-b.y);
    if(!candidates.length)throw Error('NO_LEGAL_DROP_ANCHOR');
    return {x:candidates[0].x,y:candidates[0].y};
}
export class RoundItems {
    readonly nodes=R.RoundContent.nodes.map(n=>{
        const room=map.rooms.find(r=>r.id===n.room)!;if(!room)throw Error('NODE_ROOM_MISSING');
        return {...n,x:room.x+room.w/2,y:room.y+room.h/2,completed:false};
    });
    private waves=new Set<string>();private seed:string;private humans:Set<string>;private reserved:Set<string>;
    constructor(seed:string,humanIds:readonly string[]){
        this.seed=seed;this.humans=new Set(humanIds);
        const count=Math.min(this.nodes.length,Math.max(2,Math.ceil(this.humans.size/5)));
        this.reserved=new Set([...this.nodes].sort((a,b)=>this.hash(a.id).localeCompare(this.hash(b.id))).slice(0,count).map(n=>n.id));
    }
    private hash(key:string){return createHash('sha256').update(this.seed+'|supply|'+key).digest('hex');}
    allowed(id:string,actor:string,now:number){return now>=R.HumanReserveSeconds*1000||!this.reserved.has(id)||this.humans.has(actor);}
    available(id:string,actor:string,now:number){const n=this.nodes.find(n=>n.id===id);return !!n&&!n.completed&&this.allowed(id,actor,now);}
    complete(id:string,actor:string,now:number){if(!this.available(id,actor,now))return false;this.nodes.find(n=>n.id===id)!.completed=true;return true;}
    get progress(){return this.nodes.filter(n=>n.completed).length*R.PublicProgressReward;}
    advance(now:number,spawn:(item:GroundItem)=>void){
        if(now>=R.DurationSeconds*1000)return;
        const waves=[{key:'memory',time:0,count:R.InitialMemoryCount,kind:'memory'},
            {key:'story',time:0,count:R.StorySpawnCount,kind:'story'},
            {key:'relic',time:R.RelicSpawnSeconds*1000,count:R.RelicSpawnCount,kind:'relic'},
            ...[R.BoxFirstSeconds,R.BoxSecondSeconds,R.BoxThirdSeconds].map(time=>({key:'box-'+time,time:time*1000,count:R.BoxWaveCount,kind:'box'}))];
        for(const wave of waves){if(now<wave.time||this.waves.has(wave.key))continue;this.waves.add(wave.key);
            for(let i=0;i<wave.count;i++){
                const kind=wave.kind as GroundItem['kind'];
                // Deterministic development anchors. Box waves cover all twelve rooms before repeats.
                const room=map.rooms[kind==='story'?[2,10][i]:i%map.rooms.length];
                const second=Math.floor(i/map.rooms.length)%2;
                const x=room.x+(second?13500:4500),y=room.y+(kind==='memory'?9000:kind==='relic'?12000:4500);
                if(!walkable(x,y))throw Error('INVALID_ITEM_ANCHOR');
                spawn({id:'supply-'+this.hash(wave.key+':'+i).slice(0,24),kind,variant:kind==='relic'?R.RoundContent.relic_variants[i%3]:kind==='story'?R.RoundContent.story_variant:undefined,
                    amount:kind==='memory'?R.InitialMemoryAmount:1,x,y,owner:'',unlock:0,expires:R.DurationSeconds*1000});
            }
        }
    }
}
