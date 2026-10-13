import * as R from '../shared/rules-generated.ts';
import { RoomMap as map } from '../shared/map-generated.ts';
export interface ContributionFact {actor_id:string;active_ms:number;rooms:string[];public_nodes:string[];story_instances:string[];victory:boolean;}
/** Receives server-confirmed activity only; never accepts client claims. */
export class ContributionEvidence {
    private facts=new Map<string,ContributionFact>();private last=new Map<string,number>();private frozen=false;
    constructor(humans:readonly string[]){for(const id of humans)this.facts.set(id,{actor_id:id,active_ms:0,rooms:[],public_nodes:[],story_instances:[],victory:false});}
    activity(id:string,now:number,dt:number,x:number,y:number){
        const f=this.facts.get(id);if(this.frozen||!f||dt<=0||this.last.get(id)===now)return;
        this.last.set(id,now);f.active_ms+=Math.min(map.tick_ms,dt);
        const room=map.rooms.find(r=>x>=r.x&&x<r.x+r.w&&y>=r.y&&y<r.y+r.h);
        if(room&&!f.rooms.includes(room.id))f.rooms.push(room.id);
    }
    publicTask(id:string,node:string){const f=this.facts.get(id);if(!this.frozen&&f&&!f.public_nodes.includes(node))f.public_nodes.push(node);}
    freeze(outcomes:readonly {id:string;victory:boolean;stories:string[]}[]){if(!this.frozen){for(const o of outcomes){const f=this.facts.get(o.id);if(f){f.victory=o.victory;f.story_instances=o.victory?[...new Set(o.stories)].sort():[];}}
        // The monotonic clock carries sub-millisecond fractions. The settlement wire uses integer milliseconds.
        // Round only once, at freeze, so small valid intervals are retained without rounding activity upward.
        for(const f of this.facts.values())f.active_ms=Math.min(R.DurationSeconds*1000,Math.floor(f.active_ms));
        this.frozen=true;}return structuredClone([...this.facts.values()]);}
}
export function calculateContribution(facts:readonly ContributionFact[],eligible:ReadonlySet<string>){
    const ids=new Set<string>(),nodes=new Set<string>(),stories=new Set<string>();
    for(const f of facts){if(ids.has(f.actor_id)||!Number.isFinite(f.active_ms)||f.active_ms<0)throw Error('INVALID_CONTRIBUTION_FACT');ids.add(f.actor_id);
        for(const n of new Set(f.public_nodes)){if(!R.RoundContent.nodes.some(q=>q.id===n)||nodes.has(n))throw Error('DUPLICATE_CONTRIBUTION_NODE');nodes.add(n);}
        for(const s of new Set(f.story_instances)){if(stories.has(s))throw Error('DUPLICATE_STORY_INSTANCE');stories.add(s);}}
    const actors=facts.filter(f=>eligible.has(f.actor_id)&&f.active_ms>=R.EffectiveActivityMs&&(new Set(f.rooms).size>=2||f.public_nodes.length>0));
    const allocations=Object.fromEntries(facts.map(f=>[f.actor_id,0]));if(!actors.some(f=>f.victory))return {total:0,allocations};
    const t=Math.min(R.ContributionPublicCap,actors.reduce((n,f)=>n+new Set(f.public_nodes).size*R.PublicProgressReward,0));
    const s=Math.min(R.ContributionStoryCap,actors.filter(f=>f.victory).reduce((n,f)=>n+new Set(f.story_instances).size,0));
    const total=1+Math.floor(t/R.ContributionPublicDivisor)+s;
    const weighted=actors.map(f=>({id:f.actor_id,weight:1+new Set(f.public_nodes).size+(f.victory?2+2*new Set(f.story_instances).size:0),remainder:0}));
    const sum=weighted.reduce((n,f)=>n+f.weight,0);let remaining=total;
    for(const f of weighted){allocations[f.id]=Math.floor(total*f.weight/sum);remaining-=allocations[f.id];f.remainder=total*f.weight%sum;}
    weighted.sort((a,b)=>b.remainder-a.remainder||(a.id<b.id?-1:a.id>b.id?1:0));
    for(let i=0;i<remaining;i++)allocations[weighted[i].id]++;
    return {total,allocations};
}
