import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';
import WebSocket from 'ws';

test('formal HTTP admission shares profile and room waits for durable authenticated-ready start',{timeout:30000},async(t)=>{
    const script=`from app import LocalServer
from formal_world import FormalWorldStore
from test_formal_world import era_config
import hashlib,json
class Fixture(LocalServer):
 def issue_access(self,sid):
  value=super().issue_access(sid);account=self.auth_sessions[sid]['account']
  self.formal_world.provision(account,'s1','p-'+hashlib.sha256(account.encode()).hexdigest()[:24],{'display_name':'Fixture','base_avatar_id':'appearance_female_01','appearance':{'outfit_id':'initial'},'owned_outfits':['initial'],'onboarding_state':'completed'})
  return value
 def receive_results(self,event):
  super().receive_results(event)
  if event['event']=='match.started':print('START:'+json.dumps({'humans':len(event['players']),'world':event['world_id']}),flush=True)
s=Fixture(('127.0.0.1',0));s.formal_world=FormalWorldStore(s.db,{'s1':'formal-fixture','s2':'formal-fixture'});s.formal_world.configure_eras('formal-fixture',era_config());print(s.server_port,flush=True);s.serve_forever()`;
    const child=spawn(process.env.CR_TEST_PYTHON||'python3',['-u','-B','-c',script],{cwd:fileURLToPath(new URL('../local/',import.meta.url)),env:{...process.env,CR_ROOM_NODE:process.execPath}});
    let socket:WebSocket|undefined;const lines=createInterface({input:child.stdout});const events:string[]=[];
    t.after(()=>{socket?.terminate();lines.close();child.kill();});
    const port=await new Promise<string>((resolve,reject)=>{lines.once('line',resolve);child.once('exit',()=>reject(Error('fixture exited before listen')));});
    lines.on('line',line=>{if(line.startsWith('START:'))events.push(line);});
    const origin='http://127.0.0.1:'+port;
    async function call(path:string,token?:string,body?:any){const response=await fetch(origin+path,{method:body?'POST':'GET',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(4000)});const value=await response.json() as any;assert.equal(response.status,200,path+' '+value.code);return value;}
    const login=await call('/dev/login',undefined,{acknowledge_test_mode:true,policy_version:'local-test-v1'}),token=login.token;
    const profiles=[];
    for(const server_id of ['s1','s2']){await call('/v1/servers/enter',token,{server_id,client_build:1});profiles.push((await call('/v1/profile/world',token)).data);}
    assert.deepEqual(profiles[0],profiles[1]);
    const fields={map_id:'M001',protocol_version:'local-test-v0',content_version:'local-bundled-v1'};
    const queued=(await call('/v1/match/tickets',token,fields)).data;
    await new Promise(r=>setTimeout(r,5200));
    const ticket=(await call('/v1/match/tickets/'+queued.ticket_id,token)).data;
    socket=new WebSocket(origin.replace('http:','ws:')+'/room');await once(socket,'open');
    const received:any[]=[];socket.on('message',raw=>received.push(JSON.parse(raw.toString())));
    socket.send(JSON.stringify({type:'authenticate',room_ticket:ticket.room_ticket}));
    await new Promise(r=>setTimeout(r,250));assert.equal(events.length,0);assert.ok(received.some(s=>s.room?.status==='loading'));
    await call('/v1/matches/'+ticket.match_id+'/ready',token,{...fields,rules_version:'fd1-baseline-1',map_version:'fd10-development-2',gameplay_version:'fd23-boss-bots-development-1'});
    const deadline=Date.now()+5000;while(!events.length&&Date.now()<deadline)await new Promise(r=>setTimeout(r,100));
    assert.ok(events.length>0);assert.deepEqual(JSON.parse(events[0].slice(6)),{humans:1,world:'formal-fixture'});
    await new Promise(r=>setTimeout(r,250));assert.ok(received.some(s=>s.timeline?.elapsed_ms>0));
    const board=(await call('/v1/leaderboards/overall',token)).data;assert.deepEqual(board.entries,[]);assert.equal(board.self,null);
});
