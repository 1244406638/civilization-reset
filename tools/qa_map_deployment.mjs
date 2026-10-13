// Explicit development-service smoke. Creates one disposable QA role and leaves its room.
// Credentials stay in memory and are never printed.
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {once} from 'node:events';
const require=createRequire(new URL('../server/package.json',import.meta.url));
const WebSocket=require('ws');
const origin='http://127.0.0.1:8787';
const pause=ms=>new Promise(r=>setTimeout(r,ms));
let token,match,socket;
async function call(path,body,method){
 const r=await fetch(origin+path,{method:method??(body?'POST':'GET'),headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(8000)});
 return {status:r.status,...await r.json()};
}
try{
 assert.equal((await call('/health')).room_available,true);
 token=(await call('/dev/login',{acknowledge_test_mode:true,policy_version:'local-test-v1'})).token;assert.ok(token);
 const context=await call('/character/context',{server_id:'local-1'});
 const role=await call('/characters',{server_id:'local-1',session_handle:context.session_handle,mutation_id:crypto.randomUUID(),appearance_id:'appearance_male_01',normalized_name:'地图接入验收'});assert.equal(role.status,200);
 assert.equal((await call('/v1/tutorial/skip',{tutorial_version:'fd07-v1'})).status,200);
 const fields={map_id:'M001',content_version:'local-bundled-v1',protocol_version:'local-test-v0'};
 let ticket=(await call('/v1/match/tickets',fields)).data;assert.ok(ticket?.ticket_id);
 for(let i=0;i<20&&ticket.status==='waiting';i++){await pause(500);ticket=(await call('/v1/match/tickets/'+ticket.ticket_id)).data;}
 assert.equal(ticket.status,'assigned');match=ticket.match_id;
 socket=new WebSocket(origin.replace('http:','ws:')+'/room');socket.on('error',()=>{});
 await once(socket,'open',{signal:AbortSignal.timeout(8000)});
 let latest;socket.on('message',raw=>{const data=JSON.parse(raw.toString());if(data.motion)latest=data;});
 const first=once(socket,'message',{signal:AbortSignal.timeout(8000)});socket.send(JSON.stringify({type:'authenticate',room_ticket:ticket.room_ticket}));await first;
 const versions={...fields,rules_version:'fd1-baseline-1',gameplay_version:'fd23-boss-bots-development-1'};
 assert.equal((await call('/v1/matches/'+match+'/ready',{...versions,map_version:'fd10-development-1'})).code,'LOADED_MAP_MISMATCH');
 assert.equal((await call('/v1/matches/'+match+'/ready',{...versions,map_version:'fd10-development-2'})).data.status,'started');
 for(let i=0;i<20&&!latest;i++)await pause(100);
 assert.ok(latest);assert.equal(latest.map_version,'fd10-development-2');assert.equal(latest.room.seats.filter(s=>s.isBot).length,49);
 const start={...latest.motion.self};
 for(let seq=1;seq<=10;seq++){socket.send(JSON.stringify({type:'move',seq,x:1,y:0}));await pause(60);}
 assert.ok(latest.motion.self.x>start.x);assert.equal(latest.motion.self.actor_id,start.actor_id);

}finally{
 try {if(match){const result=await call('/v1/matches/'+match+'/leave',{reason:'qa_complete',confirm_abandon:true});assert.equal(result.status,200);}}
 finally {socket?.close();}
}

console.log('MAP DEPLOYMENT PASS: v1 rejected, v2 started, 49 bots, authoritative movement, confirmed leave');
