// DOM harness: query routing and clearing stale results. Not visual browser QA.
import fs from 'node:fs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
const html=fs.readFileSync(new URL('../server/local/operations.html',import.meta.url),'utf8');
const nodes=new Map();
const node=id=>{if(!nodes.has(id))nodes.set(id,{value:'',textContent:'',children:[],add(){},replaceChildren(){this.children=[];},append(child){this.children.push(child);},click(){return this.onclick();}});return nodes.get(id);};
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

context.fetch=async path=>{requested=path;return {ok:true,json:async()=>({data:{entries:path.endsWith('/profiles')||path.endsWith('/profile')?[{player_id:'p1',world_id:'world1',display_name:'测试玩家',revision:1}]:[]}})};};
for(const [kind,path] of [['account_profiles','accounts/account1/profiles'],['player_profile','players/account1/profile']]){
 node('queryKind').value=kind;node('queryId').value='account1';await node('query').onclick();assert.equal(requested,'/internal/v1/'+path);assert.equal(node('profileLinks').children.length,2);
}
node('profileLinks').children[1].onclick();await new Promise(r=>setTimeout(r,0));assert.equal(requested,'/internal/v1/players/p1/contributions');assert.equal(node('profileLinks').children.length,0);
console.log('PASS: account/player lookup routes and contribution drilldown');

vm.runInContext("select({id:'draft1',revision:3,status:'approved',content:{kind:'map',title:'Test',payload:{}}})",context);
node('reason').value='preflight';context.fetch=async(path,options)=>{requested=path;assert.equal(JSON.parse(options.body).expected_revision,3);return {ok:true,json:async()=>({data:{revision:3,structural_valid:true,errors:[],release_ready:false,release_blockers:['RELEASE_ADAPTER_UNAVAILABLE']}})};};
await node('validate').onclick();assert.equal(requested,'/internal/v1/content/drafts/draft1/validate');assert.match(node('validation').textContent,/结构检查通过/);assert.match(node('validation').textContent,/发布仍被阻止/);
vm.runInContext('select(null)',context);assert.equal(node('validation').textContent,'');
console.log('PASS: preflight revision, blocked publication and clearing selected report');
