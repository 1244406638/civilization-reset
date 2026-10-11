// Isolated host fixture only: choose the initial seed, never mutate a running game.
import { createHash } from 'node:crypto';
import { readFileSync,writeFileSync,mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { Objectives } from '../server/room/objectives.ts';
import { Gameplay } from '../server/room/gameplay.ts';
import { RoomMap } from '../server/shared/map-generated.ts';

export function selectHuntSeed(room:any){
 const humans=room.seats.filter((s:any)=>!s.isBot);
 if(humans.length!==2)throw Error('HUNT_FIXTURE_REQUIRES_TWO_QA_CLIENTS');
 const hunter=humans[1].actorId,target=humans[0].actorId,ids=room.seats.map((s:any)=>s.actorId);
 for(let i=0;i<20000;i++){
  const seed='windows-hunt-fixture-'+i;
  const hash=(id:string)=>createHash('sha256').update(seed+'|role:20000:'+id).digest('hex');
  const pursuers=new Set([...ids].sort((a,b)=>hash(a).localeCompare(hash(b))||a.localeCompare(b)).slice(0,8));
  if(!pursuers.has(hunter))continue;
  const objectives=new Objectives(seed,()=>{});
  objectives.assign(20000,ids.map((id:string,index:number)=>({id,alive:true,role:pursuers.has(id)?'pursuer':'survivor',...RoomMap.spawns[index],items:[]})));
  const o=objectives.view(hunter,20000).objective;
  if(o?.type!=='O001'||o.target_actor_id!==target)continue;
  // Verify selection using the actual authority too; this separate simulation is discarded.
  const probe=new Gameplay(ids,seed);probe.advance(20000);
  const actual=probe.view(hunter).gameplay.self.objective;
  if(actual?.type!=='O001'||actual.target_actor_id!==target)throw Error('HUNT_FIXTURE_SELECTION_MISMATCH');
  writeFileSync(new URL('../.artifacts/hunt-fixture/selection.json',import.meta.url),JSON.stringify({seed,match_id:room.id,kind:'initial seed fixture; normal clock and rules'})+'\n');
  return seed;
 }
 throw Error('HUNT_FIXTURE_SEED_NOT_FOUND');
}

if(process.argv.includes('--prepare')){
 const folder=new URL('../.artifacts/hunt-fixture/',import.meta.url);mkdirSync(folder,{recursive:true});
 const sourceUrl=new URL('../server/room/host.ts',import.meta.url);
 let source=readFileSync(sourceUrl,'utf8');
 source=source.replace(/from '(\.\.?\/[^']+)'/g,(_,p)=>"from '"+new URL(p,sourceUrl).href+"'");
 source=source.replace("from 'ws'","from '"+new URL('../server/node_modules/ws/wrapper.mjs',import.meta.url).href+"'");
 const original='new Gameplay(value.seats.map(s=>s.actorId),value.seed,';
 if(!source.includes(original))throw Error('HOST_FIXTURE_SOURCE_CHANGED');
 source="import { selectHuntSeed } from '"+import.meta.url+"';\n"+source.replace(original,'new Gameplay(value.seats.map(s=>s.actorId),selectHuntSeed(value),');
 writeFileSync(new URL('host.mts',folder),source);console.log('Prepared isolated hunt host:',fileURLToPath(new URL('host.mts',folder)));
}
