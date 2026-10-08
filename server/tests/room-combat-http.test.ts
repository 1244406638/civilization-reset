import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';
import WebSocket from 'ws';

test('50 actual connections: role rotation -> legal attack -> stone -> owned health pickup',{timeout:65000},async(t)=>{
    const child=spawn(process.env.CR_TEST_PYTHON||'python3',['-u','-B','-c',"from app import LocalServer; s=LocalServer(('127.0.0.1',0)); print(s.server_port,flush=True); s.serve_forever()"],
        {cwd:fileURLToPath(new URL('../local/',import.meta.url)),env:{...process.env,CR_ROOM_NODE:process.execPath}});
    const clients:{token:string;socket:WebSocket;state:any;results:any[];moveSeq:number}[]=[];
    t.after(()=>{for(const client of clients)client.socket.terminate();child.kill();});
    const delay=(ms:number)=>new Promise(r=>setTimeout(r,ms));
    try{
        const [port]=await once(createInterface({input:child.stdout}),'line',{signal:t.signal});const origin='http://127.0.0.1:'+port;
        async function call(path:string,token?:string,body?:any){const response=await fetch(origin+path,{method:body?'POST':'GET',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(5000)});
            const value=await response.json() as any;assert.equal(response.status,200,'API '+path+' '+(value.code??''));return value;}
        const tokens:string[]=[];
        for(let i=0;i<50;i++){
            const auth=await call('/dev/login',undefined,{acknowledge_test_mode:true,policy_version:'local-test-v1'});const token=auth.token;
            const context=await call('/character/context',token,{server_id:'local-1'});
            await call('/characters',token,{server_id:'local-1',session_handle:context.session_handle,mutation_id:crypto.randomUUID(),appearance_id:'appearance_male_01',normalized_name:'联机验证'+i});
            await call('/v1/tutorial/skip',token,{tutorial_version:'fd07-v1'});tokens.push(token);
        }
        const versions={map_id:'M001',content_version:'local-bundled-v1',protocol_version:'local-test-v0'};
        const tickets=[];for(const token of tokens)tickets.push((await call('/v1/match/tickets',token,versions)).data);
        await delay(5200);
        let matchId:string|null=null;
        for(let i=0;i<tokens.length;i++){
            const ticket=(await call('/v1/match/tickets/'+tickets[i].ticket_id,tokens[i])).data;
            if(!matchId)matchId=ticket.match_id;assert.equal(ticket.match_id,matchId);
            const socket=new WebSocket(origin.replace('http:','ws:')+'/room');const client={token:tokens[i],socket,state:null as any,results:[] as any[],moveSeq:0};clients.push(client);
            socket.on('message',raw=>{const m=JSON.parse(raw.toString());if(m.type==='snapshot')client.state=m;else client.results.push(m);});
            await once(socket,'open',{signal:t.signal});const initial=Promise.race([once(socket,'message',{signal:t.signal}),once(socket,'close',{signal:t.signal}).then(()=>{throw Error('room authentication closed');})]);socket.send(JSON.stringify({type:'authenticate',room_ticket:ticket.room_ticket}));await initial;
            await call('/v1/matches/'+ticket.match_id+'/ready',tokens[i],{...versions,rules_version:'fd1-baseline-1',map_version:'fd10-development-1',gameplay_version:'fd15-objectives-development-1'});
        }
        const deadline=Date.now()+26000;
        while(Date.now()<deadline&&!clients.every(c=>c.state?.gameplay?.self?.role_epoch===1&&c.state.timeline?.elapsed_ms>=22500))await delay(100);
        assert.ok(clients.every(c=>c.state.gameplay.self.role_epoch===1));assert.equal(clients.filter(c=>c.state.gameplay.self.role==='pursuer').length,8);
        assert.ok(clients.every(c=>c.state.room.seed===undefined));
        // Isolate PvP regression from patrols currently active in the western development rooms.
        const attacker=clients.filter(c=>c.state.gameplay.self.role==='pursuer'&&c.state.gameplay.self.alive).sort((a,b)=>b.state.motion.self.x-a.state.motion.self.x)[0];
        const room=(p:any)=>Math.floor(p.x/18000)+','+Math.floor(p.y/18000);
        const distance=(a:any,b:any)=>Math.hypot(a.x-b.x,a.y-b.y);
        const victim=clients.filter(c=>c!==attacker&&room(c.state.motion.self)===room(attacker.state.motion.self)).sort((a,b)=>distance(a.state.motion.self,attacker.state.motion.self)-distance(b.state.motion.self,attacker.state.motion.self))[0];
        assert.ok(victim);
        for(let step=0;step<60&&distance(attacker.state.motion.self,victim.state.motion.self)>1000;step++){
            const a=attacker.state.motion.self,b=victim.state.motion.self,length=distance(a,b);
            attacker.socket.send(JSON.stringify({type:'move',seq:++attacker.moveSeq,x:(b.x-a.x)/length,y:(b.y-a.y)/length}));await delay(50);
        }
        attacker.socket.send(JSON.stringify({type:'move',seq:++attacker.moveSeq,x:0,y:0}));await delay(250);
        const a=attacker.state.motion.self,b=victim.state.motion.self,length=distance(a,b);assert.ok(length<=1250);
        attacker.socket.send(JSON.stringify({type:'action.attack',seq:1,payload:{role_epoch:0,aim_x:1000,aim_y:0}}));await delay(100);
        assert.ok(attacker.results.some(m=>m.code==='ATTACK_NOT_ALLOWED'));
        attacker.socket.send(JSON.stringify({type:'action.attack',seq:2,payload:{role_epoch:1,aim_x:(b.x-a.x)/length*1000,aim_y:(b.y-a.y)/length*1000}}));await delay(600);
        assert.equal(victim.state.gameplay.self.health,2);assert.ok(victim.state.gameplay.self.stone_remaining_ms>0);
        assert.ok(attacker.state.gameplay.events.some((e:any)=>e.type==='combat.hit'));
        await delay(4100);
        const target=victim.state.gameplay.self.context;assert.equal(target.kind,'health');
        victim.socket.send(JSON.stringify({type:'action.interact',seq:1,payload:{target_id:target.id,phase:'begin'}}));await delay(300);
        assert.equal(victim.state.gameplay.self.health,3);assert.equal(victim.state.gameplay.self.stone_remaining_ms,0);
    }finally{for(const client of clients)client.socket.terminate();child.kill();}
});
