import { createHash } from 'node:crypto';
import * as R from '../shared/rules-generated.ts';
export interface ResultFact {id:string;alive:boolean;online:boolean;accepted:boolean;memory:number;stories:readonly string[];}
export class RoundResults {
    private humans:Set<string>;private nodes=new Map<string,string>();private escapes=new Set<string>();private indirect=new Map<string,Set<string>>();private frozen=false;
    private previews=new Map<string,ReturnType<RoundResults['calculate']>>();
    private matchId:string;
    constructor(matchId:string,humanIds:readonly string[]){this.matchId=matchId;this.humans=new Set(humanIds);}
    publicTask(actor:string,node:string){if(!this.frozen&&!this.nodes.has(node))this.nodes.set(node,actor);}
    escape(actor:string){if(!this.frozen)this.escapes.add(actor);}
    indirectKill(actor:string,victim:string){if(this.frozen||actor===victim||!actor||!this.humans.has(victim))return;let set=this.indirect.get(actor);if(!set){set=new Set();this.indirect.set(actor,set);}set.add(victim);}
    private calculate(f:ResultFact){
        const victory=f.alive&&f.online&&f.accepted;
        const score_breakdown={victory:victory?R.ScoreVictory:0,objective:f.accepted?R.ScoreObjective:0,
            public_task:Math.min(R.ScorePublicTaskCap,[...this.nodes.values()].filter(a=>a===f.id).length*R.ScorePublicTask),
            memory:victory?Math.min(R.ScoreMemoryCap,f.memory):0,trick:Math.min(R.ScoreTrickCap,((this.escapes.has(f.id)?1:0)+(this.indirect.get(f.id)?.size??0))*R.ScoreTrick)};
        const result={match_id:this.matchId,actor_id:f.id,outcome:!f.alive||!f.online?'eliminated':victory?'victory':'survived_unqualified',objective_completed:f.accepted,
            score:Math.min(R.ScoreMaximum,Object.values(score_breakdown).reduce((a,b)=>a+b,0)),score_breakdown,
            proposed_collection_coin_delta:victory?String(f.memory):'0',proposed_codex_unlocks:victory?[...new Set(f.stories)].sort():[],frozen_tick:R.DurationSeconds*R.TickRate};
        return {...result,digest:createHash('sha256').update(JSON.stringify(result)).digest('hex')};
    }
    freeze(facts:readonly ResultFact[]){if(this.frozen)return;for(const f of facts)if(!Number.isSafeInteger(f.memory)||f.memory<0)throw Error('INVALID_RESULT_FACT');
        for(const f of facts)this.previews.set(f.id,this.calculate(f));this.frozen=true;}
    preview(id:string){return this.previews.has(id)?structuredClone(this.previews.get(id)!):null;}
    result(id:string){return {durable:false,state:'pending',phase:this.frozen?'awaiting_transaction':'round_active',next_poll_after_ms:1000,preview:this.preview(id)};}
}
