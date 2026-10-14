import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn,spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';
import { mkdirSync,mkdtempSync,readFileSync,writeFileSync } from 'node:fs';
import { join } from 'node:path';
import WebSocket from 'ws';
import { route,clearPath } from '../room/patrol.ts';
import { RoomMap } from '../shared/map-generated.ts';
import { GameplayVersion } from '../room/gameplay.ts';
import { RoundContent } from '../shared/rules-generated.ts';

for(const objectiveType of ['O002','O003'])test(`real HTTP/socket ${objectiveType} pickup ->3s objective submission ->reconnect accepted -> frozen victory preview; isolated clock only`,{timeout:100000},async(t)=>{
    // Accelerate scheduled boundaries in a copied host only. Production has no clock control API.
    const artifacts=fileURLToPath(new URL('../../.artifacts/',import.meta.url));mkdirSync(artifacts,{recursive:true});const temp=mkdtempSync(join(artifacts,'objective-http-'));
    const clock=join(temp,'offset.txt'),script=join(temp,'host.mts');writeFileSync(clock,'0');
    let source=readFileSync(new URL('../room/host.ts',import.meta.url),'utf8');
    source=source.replace(/from '(\.\.?\/[^']+)'/g,(_,p)=>"from '"+new URL(p,new URL('../room/host.ts',import.meta.url)).href+"'");
    source=source.replace("from 'ws'","from '"+new URL('../node_modules/ws/wrapper.mjs',import.meta.url).href+"'");
    assert.ok(source.includes('const clock=()=>performance.now(), epoch=Date.now()-clock();'));
    source="import { readFileSync } from 'node:fs';\n"+source.replace('const clock=()=>performance.now(), epoch=Date.now()-clock();',`let clockOffset=0;const clock=()=>{try{clockOffset=Math.max(clockOffset,Number(readFileSync(${JSON.stringify(clock)},'utf8'))||0);}catch{}return performance.now()+clockOffset;};const epoch=Date.now()-clock();`);
    // Stable seeded scenario: random boss/loot layouts must not make this objective persistence check flaky.
    source=source.replace("new MatchCoordinator(clock)","new MatchCoordinator(clock,()=>'objective-http-v1')");
    writeFileSync(script,source);
    const startApi=()=>spawn(process.env.CR_TEST_PYTHON||'python3',['-u','-B','-c',"import os; from app import LocalServer; s=LocalServer(('127.0.0.1',0),os.environ['CR_RESULT_TEST_DB']); print(s.server_port,flush=True); s.serve_forever()"],
        {cwd:fileURLToPath(new URL('../local/',import.meta.url)),env:{...process.env,CR_ROOM_NODE:process.execPath,CR_ROOM_SCRIPT:script,CR_RESULT_TEST_DB:join(temp,'state.db')}});
    let child=startApi();
    const clients:any[]=[];t.after(()=>{for(const c of clients)c.socket?.terminate();child.kill();});
    const delay=(n:number)=>new Promise(r=>setTimeout(r,n));
    async function until(fn:()=>boolean,ms=6000){const deadline=Date.now()+ms;while(!fn()&&Date.now()<deadline)await delay(50);assert.ok(fn(),'condition timed out');}
    try{
        const [port]=await once(createInterface({input:child.stdout}),'line',{signal:t.signal});let origin='http://127.0.0.1:'+port;
        async function call(path:string,token?:string,body?:any){const r=await fetch(origin+path,{method:body?'POST':'GET',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(5000)});const data=await r.json() as any;assert.equal(r.status,200,path+' '+data.code);return data;}
        const versions={map_id:'M001',content_version:'local-bundled-v1',protocol_version:'local-test-v0'};
        for(let i=0;i<50;i++){
            const login=await call('/dev/login',undefined,{acknowledge_test_mode:true,policy_version:'local-test-v1',resume_key:i.toString(16).padStart(64,'0')}),token=login.token;
            const context=await call('/character/context',token,{server_id:'local-1'});
            await call('/characters',token,{server_id:'local-1',session_handle:context.session_handle,mutation_id:crypto.randomUUID(),appearance_id:'appearance_male_01',normalized_name:'目标验证'+i});
            await call('/v1/tutorial/skip',token,{tutorial_version:'fd07-v1'});clients.push({token,resume:i.toString(16).padStart(64,'0'),move:0,seq:0,state:null,socket:null});
        }
        for(const c of clients)c.ticket=(await call('/v1/match/tickets',c.token,versions)).data;
        await delay(5200);
        async function connect(c:any,ticket:any){const s=new WebSocket(origin.replace('http:','ws:')+'/room');c.socket=s;s.on('message',raw=>{const m=JSON.parse(raw.toString());if(m.type==='snapshot')c.state=m;});await once(s,'open',{signal:t.signal});s.send(JSON.stringify({type:'authenticate',room_ticket:ticket.room_ticket}));await until(()=>!!c.state);}
        for(const c of clients){c.ticket=(await call('/v1/match/tickets/'+c.ticket.ticket_id,c.token)).data;await connect(c,c.ticket);await call('/v1/matches/'+c.ticket.match_id+'/ready',c.token,{...versions,rules_version:'fd1-baseline-1',map_version:'fd10-development-2',gameplay_version:GameplayVersion});}
        await until(()=>clients.every(c=>c.state?.room.status==='started'));writeFileSync(clock,'20000');await until(()=>clients.every(c=>c.state?.gameplay?.self.objective?.type));
        const candidates=clients.filter(c=>c.state.gameplay.self.objective.type===objectiveType);assert.equal(candidates.length,16);
        let chosen=candidates.find(c=>c.state.gameplay.items.some((i:any)=>i.kind==='relic'&&i.variant===c.state.gameplay.self.objective.target_variant_id))??candidates[0];
        writeFileSync(clock,'240000');await until(()=>chosen.state.timeline.elapsed_ms>=240000);assert.ok(chosen.state.gameplay.npcs.every((n:any)=>n.kind==='boss'));
        async function moveTo(destination:{x:number;y:number}){
            const deadline=Date.now()+30000;
            while(Math.hypot(chosen.state.motion.self.x-destination.x,chosen.state.motion.self.y-destination.y)>700&&Date.now()<deadline){
                const p=chosen.state.motion.self,path=route(p,destination);assert.ok(path.length);const next=[...path].reverse().find(v=>clearPath(p,v))??path[0];const d=Math.hypot(next.x-p.x,next.y-p.y);
                chosen.socket.send(JSON.stringify({type:'move',seq:++chosen.move,x:(next.x-p.x)/d,y:(next.y-p.y)/d}));await delay(70);
            }
            chosen.socket.send(JSON.stringify({type:'move',seq:++chosen.move,x:0,y:0}));await delay(300);assert.ok(Math.hypot(chosen.state.motion.self.x-destination.x,chosen.state.motion.self.y-destination.y)<=1200);
        }
        const proofs:string[]=[];
        if(objectiveType==='O002'){
            const variant=chosen.state.gameplay.self.objective.target_variant_id;
            let item=chosen.state.gameplay.items.find((i:any)=>i.kind==='relic'&&i.variant===variant);
            if(!item){const room=RoomMap.rooms[Number(variant.slice(-1))-1];await moveTo({x:room.x+4500,y:room.y+12000});item=chosen.state.gameplay.items.find((i:any)=>i.kind==='relic'&&i.variant===variant);}
            assert.ok(item);await moveTo(item);assert.equal(chosen.state.gameplay.self.context.id,item.id);
            chosen.socket.send(JSON.stringify({type:'action.interact',seq:++chosen.seq,payload:{target_id:item.id,phase:'begin'}}));await until(()=>chosen.state.gameplay.self.objective.state==='ready');
            proofs.push(item.id);
        }else{
            const p=chosen.state.motion.self;
            const anchors=RoomMap.rooms.map(r=>({x:r.x+4500,y:r.y+4500})).sort((a,b)=>Math.hypot(a.x-p.x,a.y-p.y)-Math.hypot(b.x-p.x,b.y-p.y));
            for(const anchor of anchors){
                await moveTo(anchor);
                while(proofs.length<3){
                    const target=chosen.state.gameplay.self.context;
                    const item=chosen.state.gameplay.items.find((i:any)=>i.id===target?.id&&i.kind==='box');
                    if(!item)break;
                    chosen.socket.send(JSON.stringify({type:'action.interact',seq:++chosen.seq,payload:{target_id:item.id,phase:'begin'}}));
                    await until(()=>chosen.state.gameplay.self.items.some((i:any)=>i.id===item.id));proofs.push(item.id);
                }
                if(proofs.length===3)break;
            }
            assert.equal(new Set(proofs).size,3);assert.equal(chosen.state.gameplay.self.objective.state,'ready');
        }
        const position=chosen.state.motion.self,submit=[...chosen.state.gameplay.submit_points].sort((a,b)=>Math.hypot(a.x-position.x,a.y-position.y)-Math.hypot(b.x-position.x,b.y-position.y))[0];await moveTo(submit);
        assert.equal(chosen.state.gameplay.self.context.kind,'submit');chosen.socket.send(JSON.stringify({type:'action.interact',seq:++chosen.seq,payload:{target_id:submit.id,phase:'begin'}}));
        await delay(500);assert.equal(chosen.state.gameplay.self.objective.state,'ready');await until(()=>chosen.state.gameplay.self.objective.state==='accepted',5000);assert.ok(!chosen.state.gameplay.self.items.some((i:any)=>proofs.includes(i.id)));
        const accepted=chosen.state.gameplay.self.objective.accepted_tick;chosen.socket.terminate();chosen.state=null;
        const ticket=(await call('/v1/match/current',chosen.token)).data;await connect(chosen,ticket);assert.equal(chosen.state.gameplay.self.objective.state,'accepted');assert.equal(chosen.state.gameplay.self.objective.accepted_tick,accepted);
        // Submission rooms need not contain a public node; travel to a configured public anchor first.
        const anchors=RoundContent.nodes.map(n=>{const r=RoomMap.rooms.find(r=>r.id===n.room)!;return {...n,x:r.x+r.w/2,y:r.y+r.h/2};});
        const p=chosen.state.motion.self;
        const anchor=anchors.sort((a,b)=>Math.hypot(a.x-p.x,a.y-p.y)-Math.hypot(b.x-p.x,b.y-p.y))[0];
        await moveTo(anchor);
        const node=chosen.state.gameplay.nodes.find((n:any)=>n.id===anchor.id&&!n.completed);assert.ok(node);
        assert.equal(chosen.state.gameplay.self.context.id,node.id);chosen.socket.send(JSON.stringify({type:'action.interact',seq:++chosen.seq,payload:{target_id:node.id,phase:'begin'}}));
        await until(()=>chosen.state.gameplay.nodes.some((n:any)=>n.id===node.id&&n.completed),5000);assert.ok(chosen.state.gameplay.self.memory>=4);
        const resultPath='/v1/matches/'+chosen.ticket.match_id+'/result';assert.equal((await call(resultPath,chosen.token)).data.preview,null);
        writeFileSync(clock,'300000');await until(()=>!!chosen.state.gameplay.result_preview);
        let result=(await call(resultPath,chosen.token)).data;
        for(let i=0;result.state!=='committed'&&i<40;i++){await delay(100);result=(await call(resultPath,chosen.token)).data;}assert.equal(result.durable,true);
        assert.equal(result.state,'committed');assert.equal(result.scope,'development');assert.equal(result.result.digest,result.preview.digest);assert.ok(BigInt(result.result.collection_coin_delta)>=4n);assert.equal(result.preview.outcome,'victory');assert.ok(result.preview.score>=60);
        assert.deepEqual(result.preview,chosen.state.gameplay.result_preview);for(let i=0;i<10;i++)assert.deepEqual((await call(resultPath,chosen.token)).data,result);
        const roleContext=await call('/character/context',chosen.token,{server_id:'local-1'});
        const entry={server_id:'local-1',role_id:roleContext.roles[0].role_id,client_build:1,manifest_version:'local-bundled-v1',protocol_version:'local-test-v0'};
        const recovered=(await call('/v1/sessions/enter',chosen.token,{...entry,recovery_match_id:chosen.ticket.match_id})).data;
        assert.equal(recovered.entry_state,'result');assert.equal(recovered.recovery_match_id,chosen.ticket.match_id);
        const historical=(await call('/v1/sessions/enter',chosen.token,entry)).data;
        assert.equal(historical.entry_state,'lobby');assert.ok(historical.pending_results.some((r:any)=>r.match_id===chosen.ticket.match_id));
        assert.equal(historical.player_snapshot.coins,result.result.collection_coin_delta);
        const other=clients.find(c=>c!==chosen);assert.equal((await call(resultPath,other.token)).data.preview.actor_id,other.state.self_id);
        // Querying is not what persists the batch: all 50 player records were delivered automatically.
        for(const c of clients){const saved=(await call(resultPath,c.token)).data;assert.equal(saved.durable,true);assert.equal(saved.preview.actor_id,c.state.self_id);c.socket.terminate();}
        const exited=once(child,'exit');child.kill();await exited;
        const audit=spawnSync(process.env.CR_TEST_PYTHON||'python3',['-B','-c',"import sqlite3,json,sys; c=sqlite3.connect(sys.argv[1]); row=c.execute('SELECT body FROM contribution_inbox WHERE match_id=?',(sys.argv[2],)).fetchone(); assert row; e=json.loads(row[0]); assert len(e['facts'])==50; assert e['calculation']['total']==0; f=next(f for f in e['facts'] if f['actor_id']==sys.argv[3]); assert f['active_ms']>=3000; assert c.execute('SELECT count(*) FROM contribution_eligibility').fetchone()[0]==0; assert c.execute('SELECT count(*) FROM development_results').fetchone()[0]==50; assert c.execute('SELECT count(*) FROM development_wallet_entries').fetchone()[0]==50; assert c.execute('SELECT count(*) FROM development_outbox').fetchone()[0]==50; c.close()",join(temp,'state.db'),chosen.ticket.match_id,chosen.state.self_id],{encoding:'utf8'});
        assert.equal(audit.status,0,audit.stderr);

        child=startApi();const [newPort]=await once(createInterface({input:child.stdout}),'line',{signal:t.signal});origin='http://127.0.0.1:'+newPort;
        const login=await call('/dev/login',undefined,{acknowledge_test_mode:true,policy_version:'local-test-v1',resume_key:chosen.resume});
        assert.deepEqual((await call(resultPath,login.token)).data,result);
        assert.equal((await call('/v1/sessions/enter',login.token,{...entry,recovery_match_id:chosen.ticket.match_id})).data.entry_state,'result');
        assert.equal((await call('/v1/sessions/enter',login.token,entry)).data.entry_state,'lobby');
        assert.equal((await call('/v1/match/current',login.token)).data,null); // No fabricated running-room recovery.


    }finally{for(const c of clients)c.socket?.terminate();child.kill();/* Raw fixture retained under ignored .artifacts for diagnosis. */}
});
