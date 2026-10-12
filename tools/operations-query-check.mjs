// DOM harness: query routing and clearing stale results. Not visual browser QA.
import fs from 'node:fs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
const html=fs.readFileSync(new URL('../server/local/operations.html',import.meta.url),'utf8');
const nodes=new Map();
const node=id=>{if(!nodes.has(id))nodes.set(id,{value:'',textContent:'',add(){},replaceChildren(){},append(){}});return nodes.get(id);};
let requested='',fail=false;
const context=vm.createContext({document:{getElementById:node,createElement:()=>({append(){}})},Option:function(){},AbortSignal,crypto:globalThis.crypto,
 fetch:async path=>{requested=path;assert.equal(node('queryResult').textContent,'');return {ok:!fail,json:async()=>fail?{code:'STORAGE_UNAVAILABLE'}:{data:{entries:[]}}};}});
vm.runInContext(html.match(/<script>([\s\S]*?)<\/script>/)[1],context);
node('queryId').value='player-1';
for(const [kind,path] of [['player_contributions','players/player-1/contributions'],['world_contributions','worlds/player-1/contributions'],['players','players/player-1/ledgers'],['matches','matches/player-1'],['feedback','feedback/player-1']]){
 node('queryKind').value=kind;node('queryResult').textContent='old data';await node('query').onclick();
 assert.equal(requested,'/internal/v1/'+path);assert.match(node('queryResult').textContent,/entries/);
}
fail=true;await node('query').onclick();assert.equal(node('queryResult').textContent,'');assert.match(node('status').textContent,/STORAGE_UNAVAILABLE/);
console.log('PASS: five query routes and failed query clears stale result');
context.fetch=async path=>{requested=path;assert.equal(node('wishResult').textContent,'');return {ok:!fail,json:async()=>fail?{code:'STORAGE_UNAVAILABLE'}:{data:{from_day:'2026-10-12',to_day:'2026-10-12',total:2,entries:[{day:'2026-10-12',category:'story',status:'received',count:2}]}}};};
fail=false;node('wishFrom').value=node('wishTo').value='2026-10-12';node('wishResult').textContent='old';
await node('wishSummary').onclick();assert.equal(requested,'/internal/v1/wishes/summary?from=2026-10-12&to=2026-10-12');assert.match(node('wishResult').textContent,/故事 · 已收到：2 条/);
fail=true;await node('wishSummary').onclick();assert.equal(node('wishResult').textContent,'');
console.log('PASS: anonymous wish summary route, Chinese display and stale result clearing');
