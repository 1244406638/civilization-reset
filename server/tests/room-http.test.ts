import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';
import WebSocket from 'ws';

test('authenticated HTTP -> actual WebSocket -> ready, reconnect and leave',{timeout:40000},async()=>{
    const root=fileURLToPath(new URL('../local/',import.meta.url));
    const python=process.env.CR_TEST_PYTHON||'python3';
    const child=spawn(python,['-u','-B','-c',"from app import LocalServer; s=LocalServer(('127.0.0.1',0)); print(s.server_port,flush=True); s.serve_forever()"],
        {cwd:root,env:{...process.env,CR_ROOM_NODE:process.execPath}});
    let socket:WebSocket|undefined,other:WebSocket|undefined;
    try{
        const lines=createInterface({input:child.stdout});
        const [port]=await once(lines,'line');const origin='http://127.0.0.1:'+port;
        async function call(path:string,token?:string,body?:any,method?:string){
            const response=await fetch(origin+path,{method:method||(body?'POST':'GET'),headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined});
            return {status:response.status,...await response.json() as any};
        }
        async function login(){
            const auth=await call('/dev/login',undefined,{acknowledge_test_mode:true,policy_version:'local-test-v1'});const token=auth.token;
            const context=await call('/character/context',token,{server_id:'local-1'});
            const created=await call('/characters',token,{server_id:'local-1',session_handle:context.session_handle,mutation_id:crypto.randomUUID(),appearance_id:'appearance_male_01',normalized_name:'房间验证'});
            assert.equal(created.status,200);
            assert.equal((await call('/v1/tutorial/skip',token,{tutorial_version:'fd07-v1'})).status,200);
            return token;
        }
        const a=await login(),b=await login();
        const fields={map_id:'M001',content_version:'local-bundled-v1',protocol_version:'local-test-v0'};
        assert.equal((await call('/v1/match/current')).status,401);
        assert.equal((await call('/v1/match/tickets',a,{...fields,player_id:'other'})).status,400);
        assert.equal((await call('/v1/match/tickets',a,{...fields,map_id:'bad'})).status,409);
        const first=(await call('/v1/match/tickets',a,fields)).data;
        assert.equal((await call('/v1/match/tickets',a,fields)).data.ticket_id,first.ticket_id);
        assert.equal((await call('/v1/match/tickets/'+first.ticket_id,b)).status,404);
        const cancelled=(await call('/v1/match/tickets',b,fields)).data;
        assert.equal((await call('/v1/match/tickets/'+cancelled.ticket_id,b,undefined,'DELETE')).data.status,'cancelled');
        await new Promise(r=>setTimeout(r,5200));
        let ticket=(await call('/v1/match/tickets/'+first.ticket_id,a)).data;
        assert.equal(ticket.status,'assigned');assert.ok(ticket.deadline_at>Date.now());
        assert.equal(ticket.wss_endpoint,'/room');assert.equal(ticket.wss_endpoint,ticket.room_endpoint);
        assert.equal((await call('/v1/match/tickets/'+first.ticket_id,a,undefined,'DELETE')).code,'MATCH_ALREADY_ASSIGNED');
        const context=(await call('/character/context',a,{server_id:'local-1'}));
        const entryPayload={server_id:'local-1',role_id:context.roles[0].role_id,client_build:1,manifest_version:'local-bundled-v1',protocol_version:'local-test-v0'};
        const restoring=(await call('/v1/sessions/enter',a,entryPayload)).data;
        assert.equal(restoring.entry_state,'reconnect');assert.equal(restoring.active_match.ticket_id,ticket.ticket_id);
        assert.equal(restoring.active_match.room_ticket,undefined); // Entry must not invalidate the previously issued grant.
        const ready='/v1/matches/'+ticket.match_id+'/ready',versions={...fields,rules_version:'fd1-baseline-1',map_version:'fd10-development-2',gameplay_version:'fd23-boss-bots-development-1'};
        assert.equal((await call(ready,a,versions)).code,'ROOM_NOT_CONNECTED');
        async function connect(grant:string,autoPong=true){
            const ws=new WebSocket(origin.replace('http:','ws:')+'/room',{autoPong});
            await once(ws,'open');const message=once(ws,'message');ws.send(JSON.stringify({type:'authenticate',room_ticket:grant}));
            const [raw]=await message;return {ws,data:JSON.parse(raw.toString())};
        }
        const opened=await connect(ticket.room_ticket);socket=opened.ws;assert.equal(opened.data.room.status,'loading');
        assert.equal((await call(ready,a,{...versions,rules_version:'wrong'})).code,'LOADED_VERSION_MISMATCH');
        assert.equal((await call(ready,a,{...versions,map_version:'wrong'})).code,'LOADED_MAP_MISMATCH');
        assert.equal((await call(ready,a,{...versions,gameplay_version:'old'})).code,'GAMEPLAY_VERSION_MISMATCH');
        assert.equal((await call(ready,a,versions)).data.status,'started');
        const [raw]=await once(socket,'message');const snapshot=JSON.parse(raw.toString());
        assert.equal(snapshot.room.seed,undefined);assert.equal(snapshot.gameplay_version,'fd23-boss-bots-development-1');
        assert.equal(snapshot.room.seats.length,50);assert.equal(snapshot.room.seats.filter((s:any)=>s.isBot).length,49);
        const seat=snapshot.room.seats.find((s:any)=>!s.isBot).actorId;
        const originalX=snapshot.motion.self.x;
        socket.send(JSON.stringify({type:'move',seq:1,x:1,y:0}));
        await new Promise(r=>setTimeout(r,230));
        const [movedRaw]=await once(socket,'message');const moved=JSON.parse(movedRaw.toString());
        assert.ok(moved.motion.self.x>originalX);assert.equal(moved.motion.self.ack,1);
        const retainedX=moved.motion.self.x;
        const restored=(await call('/v1/sessions/enter',a,entryPayload)).data;
        assert.equal(restored.entry_state,'reconnect');assert.equal(restored.active_match.actor_id,seat);

        socket.terminate();
        ticket=(await call('/v1/match/current',a)).data;
        const reconnected=await connect(ticket.room_ticket);other=reconnected.ws;
        assert.equal(reconnected.data.room.seats.find((s:any)=>!s.isBot).actorId,seat);
        assert.equal(reconnected.data.motion.self.x,retainedX);
        const replay=new WebSocket(origin.replace('http:','ws:')+'/room');await once(replay,'open');
        const closed=once(replay,'close');replay.send(JSON.stringify({type:'authenticate',room_ticket:ticket.room_ticket}));
        assert.equal((await closed)[0],1008);
        let state=reconnected.data;let moveSeq=state.motion.self.ack;
        const messages:any[]=[];other.on('message',raw=>messages.push(JSON.parse(raw.toString())));
        for(let step=0;step<48;step++){
            const p=state.motion.self;
            if(Math.hypot(p.x-3000,p.y-3000)<850)break;
            const dx=3000-p.x,dy=3000-p.y,length=Math.hypot(dx,dy);
            other.send(JSON.stringify({type:'move',seq:++moveSeq,x:dx/length,y:dy/length}));
            await new Promise(r=>setTimeout(r,50));
            const updates=messages.filter(m=>m.type==='snapshot');if(updates.length)state=updates.at(-1);
        }
        other.send(JSON.stringify({type:'move',seq:++moveSeq,x:0,y:0}));await new Promise(r=>setTimeout(r,250));
        state=messages.filter(m=>m.type==='snapshot').at(-1);
        assert.equal(state.gameplay.self.context.id,'A-1');
        other.send(JSON.stringify({type:'action.interact',seq:1,payload:{target_id:'A-1',phase:'begin'}}));
        await new Promise(r=>setTimeout(r,650));
        assert.ok(messages.some(m=>m.type==='action.result'&&m.code==='OK'));
        state=messages.filter(m=>m.type==='snapshot').at(-1);assert.equal(state.gameplay.self.hide_state,'hidden');
        other.send(JSON.stringify({type:'action.interact',seq:2,payload:{target_id:'A-1',phase:'cancel'}}));
        // Wait for the matching acknowledgement and resulting snapshot, not a fixed network delay.
        const exitDeadline=Date.now()+3000;
        while(Date.now()<exitDeadline){
            const reply=messages.find(m=>m.type==='action.result'&&m.seq===2);
            if(reply){assert.equal(reply.code,'OK');const latest=messages.filter(m=>m.type==='snapshot').at(-1);if(latest?.gameplay.self.action_ack>=2&&latest.gameplay.self.hide_state==='none')break;}
            await new Promise(r=>setTimeout(r,25));
        }
        assert.ok(messages.some(m=>m.type==='action.result'&&m.seq===2&&m.code==='OK'),'hide cancellation acknowledged');
        state=messages.filter(m=>m.type==='snapshot').at(-1);assert.equal(state.gameplay.self.hide_state,'none');
        const resultPath='/v1/matches/'+ticket.match_id+'/result';assert.equal((await call(resultPath,b)).status,404);assert.equal((await call(resultPath,a)).data.phase,'round_active');
        const reconnect='/v1/matches/'+ticket.match_id+'/reconnect';
        assert.equal((await call(reconnect,b,{})).status,404);
        assert.equal((await call(reconnect,a,{actor_id:'other'})).status,400);
        other.terminate();await new Promise(r=>setTimeout(r,100));
        const recovery=(await call(reconnect,a,{})).data;assert.equal(recovery.actor_id,seat);
        const silent=await connect(recovery.room_ticket,false);other=silent.ws;
        assert.equal(silent.data.self_id,seat);assert.ok(silent.data.gameplay.self.alive);
        await once(other,'close'); // No pong: the real six-second server heartbeat deadline closes it.
        const again=(await call(reconnect,a,{})).data;const recovered=await connect(again.room_ticket);other=recovered.ws;
        assert.ok(recovered.data.gameplay.self.alive);assert.equal(recovered.data.self_id,seat);
        const stale=(await call(reconnect,a,{})).data.room_ticket;
        assert.equal((await call('/v1/matches/'+ticket.match_id+'/leave',a,{reason:'exit'})).code,'ABANDON_CONFIRMATION_REQUIRED');
        assert.equal((await call('/v1/matches/'+ticket.match_id+'/leave',a,{reason:'exit',confirm_abandon:true})).data.status,'abandoned');
        assert.equal((await call('/v1/match/current',a)).data,null);
        const next=(await call('/v1/match/tickets',a,fields)).data;assert.notEqual(next.ticket_id,ticket.ticket_id);
        assert.equal((await call(reconnect,a,{})).code,'MATCH_NOT_ACTIVE');
        const oldSocket=new WebSocket(origin.replace('http:','ws:')+'/room');await once(oldSocket,'open');const oldClosed=once(oldSocket,'close');oldSocket.send(JSON.stringify({type:'authenticate',room_ticket:stale}));assert.equal((await oldClosed)[0],1008);
        assert.equal((await call('/v1/match/current',a)).data.ticket_id,next.ticket_id);
    }finally{socket?.terminate();other?.terminate();child.kill();}
});
