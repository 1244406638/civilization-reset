// Local QA only: eight story peers, or one stationary hunt peer with --hunt.
// Ordinary authenticated clients, no authority/clock writes.
// Join before the Windows player to exercise a reproducible multiplayer spawn slot.
import { mkdirSync, existsSync, writeFileSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { randomBytes, randomUUID } from 'node:crypto';
import WebSocket from '../server/node_modules/ws/wrapper.mjs';
const folder=fileURLToPath(new URL('../.artifacts/story-companions/',import.meta.url));
mkdirSync(folder,{recursive:true});
for(const name of ['join','queued','prepared'])rmSync(folder+name,{force:true});
const origin='http://127.0.0.1:8790', clients=[];
const hunt=process.argv.includes('--hunt'),count=hunt?1:8;
const versions={map_id:'M001',content_version:'local-bundled-v1',protocol_version:'local-test-v0'};
const delay=ms=>new Promise(resolve=>setTimeout(resolve,ms));
async function until(check,ms=30000){const end=Date.now()+ms;while(!check()){if(Date.now()>end)throw Error('QA wait timed out');await delay(50);}}
async function call(path,token,body){
 const response=await fetch(origin+path,{method:body?'POST':'GET',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(8000)});
 const data=await response.json();if(response.status!==200)throw Error(path+' failed: '+response.status+' '+data.code);return data;
}
try{
 for(let i=0;i<count;i++){
  const login=await call('/dev/login',null,{acknowledge_test_mode:true,policy_version:'local-test-v1',resume_key:randomBytes(32).toString('hex')});
  const token=login.token, context=await call('/character/context',token,{server_id:'local-1'});
  await call('/characters',token,{server_id:'local-1',session_handle:context.session_handle,mutation_id:randomUUID(),appearance_id:'appearance_male_01',normalized_name:'故事验证'+i});
  await call('/v1/tutorial/skip',token,{tutorial_version:'fd07-v1'});clients.push({token});
 }
 writeFileSync(folder+'prepared','ready');console.log(count+' isolated QA accounts prepared; no credentials logged.');
 await until(()=>existsSync(folder+'join'),120000);
 for(const c of clients)c.ticket=(await call('/v1/match/tickets',c.token,versions)).data;
 writeFileSync(folder+'queued','ready');
 await delay(5200);
 for(const c of clients){
  c.ticket=(await call('/v1/match/tickets/'+c.ticket.ticket_id,c.token)).data;
  c.socket=new WebSocket(origin.replace('http:','ws:')+'/room');
  c.socket.on('message',raw=>{const m=JSON.parse(raw.toString());if(m.type==='snapshot')c.state=m;});
  c.socket.on('error',()=>{});
  await until(()=>c.socket.readyState===WebSocket.OPEN);
  c.socket.send(JSON.stringify({type:'authenticate',room_ticket:c.ticket.room_ticket}));
  await until(()=>!!c.state);
  await call('/v1/matches/'+c.ticket.match_id+'/ready',c.token,{...versions,rules_version:'fd1-baseline-1',map_version:'fd10-development-2',gameplay_version:'fd23-boss-bots-development-1'});
 }
 await until(()=>clients.every(c=>c.state?.room.status==='started'));
 console.log('Companions loaded; normal server clock, no movement or reward commands.');
 await until(()=>clients.every(c=>c.state?.gameplay?.frozen),330000);
 console.log('Normal room freeze observed.');
}catch(error){console.error(error.message);process.exitCode=1;}
finally{for(const c of clients)c.socket?.close();}
