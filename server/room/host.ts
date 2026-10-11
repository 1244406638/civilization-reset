import { configuredDirector } from './director-provider.ts';
import { createInterface } from 'node:readline';
import { randomBytes } from 'node:crypto';
import { WebSocketServer, WebSocket } from 'ws';
import { MatchCoordinator } from './match-coordinator.ts';
import type { Ticket } from './match-coordinator.ts';
import { RoundTimeline } from './round-timeline.ts';
import { Gameplay,GameplayVersion } from './gameplay.ts';
import { HeartbeatIntervalMs,HeartbeatTimeoutMs } from '../shared/rules-generated.ts';
import { RoomMap } from '../shared/map-generated.ts';

const clock=()=>performance.now(), epoch=Date.now()-clock();
const coordinator=new MatchCoordinator(clock);
const instanceId=randomBytes(16).toString("hex");
const joinOperations=new Map<string,{hash:string,state:string,ticket_id?:string,code?:string}>();
const grants=new Map<string,{player:string,ticket:string,expires:number}>();
const connections=new Map<string,{socket:WebSocket,ticket:string,lastPong:number,nextPing:number,challenge:string}>();
const timelines=new Map<string,RoundTimeline>();
const snapshots=new Map<string,unknown>();
const games=new Map<string,Gameplay>();
const resultRosters=new Map<string,{world:string,players:string[]}>();
const startDeliveries=new Map<string,{event:unknown,next:number}>();
const resultDeliveries=new Map<string,{event:unknown,next:number}>();
const wss=new WebSocketServer({host:'127.0.0.1',port:0,maxPayload:2048,perMessageDeflate:false});
function room(player:string,id:string){
    const value=coordinator.room(player,id);const {tickets,...safe}=value;
    if(value.status==='started'&&!timelines.has(id)){
        // Anchor to the coordinator's start, not the first network snapshot.
        let initial=true;const start=value.startedAt!;
        timelines.set(id,new RoundTimeline(()=>{if(initial){initial=false;return start;}return clock();}));
        games.set(id,new Gameplay(value.seats.map(s=>s.actorId),value.seed,undefined,{},undefined,value.seats.filter(s=>!s.isBot).map(s=>s.actorId),value.id,Object.fromEntries(value.seats.map((s,i)=>[s.actorId,{name:s.appearance.display_name??(s.isBot?'机器人 '+(i+1):s.actorId),appearance:s.appearance.base_avatar_id??'',isBot:s.isBot}])) ,configuredDirector()));
        startDeliveries.set(id,{event:{event:'match.started',match_id:id,world_id:value.pool.worldId,started_ms:Math.floor(epoch+start),players:value.seats.filter(s=>!s.isBot).map(s=>s.actorId)},next:0});
        resultRosters.set(id,{world:value.pool.worldId,players:value.seats.filter(s=>!s.isBot).map(s=>s.actorId)});
        for(const seat of value.seats)if(!seat.isBot&&!connections.has(seat.actorId))games.get(id)!.disconnect(seat.actorId,clock()-start);
    }
    return safe;
}
function wire(player:string,id:string){const state=room(player,id);const {seed,...publicRoom}=state;const game=games.get(id)?.view(player);return {type:'snapshot',room:{...publicRoom,seats:publicRoom.seats.map(s=>{const {display_name,...appearance}=s.appearance;return {...s,appearance};})},timeline:snapshots.get(id)??null,map_version:RoomMap.map_version,gameplay_version:GameplayVersion,self_id:player,motion:game?.motion??null,gameplay:game?.gameplay??null,spectator:games.get(id)?.spectatorView(player)??null};}
function stop(player:string){const c=connections.get(player);const ticket=c?coordinator.read(player,c.ticket):coordinator.current(player);if(ticket?.matchId){const state=coordinator.room(player,ticket.matchId);games.get(ticket.matchId)?.disconnect(player,clock()-(state.startedAt??clock()));}}
function receipt(ticket:Ticket|null,issueGrant=true){
    if(!ticket)return null;
    const value:any={ticket_id:ticket.id,status:ticket.status,match_id:ticket.matchId,content_version:ticket.pool.contentVersion,protocol_version:ticket.pool.protocolVersion,rules_version:ticket.pool.rulesVersion,
        created_at:Math.floor(epoch+ticket.createdAt),deadline_at:Math.floor(epoch+ticket.deadlineAt),queue:coordinator.summary(ticket.playerId,ticket.id)};
    if(ticket.matchId&&['assigned','loading','ready','started'].includes(ticket.status)){
        const state=room(ticket.playerId,ticket.matchId);
        if(state.status==='finished'||state.abandoned.includes(ticket.playerId)){value.status=state.status==='finished'?'finished':'abandoned';return value;}
        if(coordinator.current(ticket.playerId)?.id!==ticket.id){value.status='inactive';return value;}
        if(!issueGrant)return value;
        for(const [key,g] of grants)if(g.player===ticket.playerId)grants.delete(key);
        const token=randomBytes(32).toString('base64url');
        grants.set(token,{player:ticket.playerId,ticket:ticket.id,expires:clock()+30000});
        Object.assign(value,{room_ticket:token,room_endpoint:'/room',wss_endpoint:'/room'});
    }
    return value;
}
function dispatch(command:any):any{
    if(command.op==='health')return {port:(wss.address() as any).port,instance_id:instanceId};
    if(command.op==='start_saved'){startDeliveries.delete(command.match);return {saved:true};}
    if(command.op==='results_saved'){resultDeliveries.delete(command.match);return {saved:true};}
    const player=command.player;
    if(typeof player!=='string'||!player.length||player.length>128)throw Error('INVALID_PLAYER');
    if(command.op==='operation_read'||command.op==='create_operation'){
        if(typeof command.operation!=='string'||! /^[a-f0-9]{32}$/.test(command.operation))throw Error('INVALID_OPERATION');
        const key=player+'|'+command.operation,prior=joinOperations.get(key);
        if(command.op==='operation_read')return prior?{state:prior.state,ticket_id:prior.ticket_id,code:prior.code}:{state:'not_received'};
        if(typeof command.business_hash!=='string'||! /^[a-f0-9]{64}$/.test(command.business_hash))throw Error('INVALID_OPERATION');
        if(prior){if(prior.hash!==command.business_hash)throw Error('OPERATION_CONFLICT');return {state:prior.state,ticket_id:prior.ticket_id,code:prior.code};}
        let outcome:{hash:string,state:string,ticket_id?:string,code?:string};
        try{
            const value=dispatch({...command,op:'create'});
            outcome={hash:command.business_hash,state:'committed',ticket_id:value.ticket_id};
        }catch(error){outcome={hash:command.business_hash,state:'rejected',code:(error as Error).message};}
        joinOperations.set(key,outcome);return {state:outcome.state,ticket_id:outcome.ticket_id,code:outcome.code};
    }
    if(command.op==='create'){
        const old=coordinator.current(player);if(old?.matchId&&games.get(old.matchId)&&!games.get(old.matchId)!.isAlive(player)){
            coordinator.releaseEliminated(player,old.id);connections.get(player)?.socket.close(1000,'new match');
        }
        return receipt(coordinator.create({playerId:player,pool:command.pool,appearance:command.appearance}));
    }
    if(command.op==='entry'){
        const ticket=coordinator.current(player);
        const active=ticket?{...receipt(ticket,false),actor_id:player,world_id:ticket.pool.worldId,alive:ticket.matchId?games.get(ticket.matchId)?.isAlive(player)??true:true}:null;
        let recovery:any=null;
        if(command.match){
            const own=coordinator.forMatch(player,command.match);
            recovery={...receipt(own,false),actor_id:player,world_id:own.pool.worldId};
        }
        return {active,recovery};
    }
    if(command.op==='current')return receipt(coordinator.current(player));
    if(command.op==='read')return receipt(coordinator.read(player,command.ticket));
    if(command.op==='cancel')return receipt(coordinator.cancel(player,command.ticket));
    if(command.op==='result'){coordinator.forMatch(player,command.match);return games.get(command.match)?.result(player)??{durable:false,state:'pending',phase:'round_active',next_poll_after_ms:1000,preview:null};}
    if(command.op==='reconnect'){
        const own=coordinator.forMatch(player,command.match),active=coordinator.current(player);
        if(active?.id!==own.id)throw Error('MATCH_NOT_ACTIVE');
        const state=room(player,command.match),value=receipt(own);
        if(state.status!=='started'||!value?.room_ticket)throw Error('MATCH_NOT_ACTIVE');
        return {...value,actor_id:player,match_state:state.status,protocol_version:state.pool.protocolVersion,content_version:state.pool.contentVersion,wss_endpoint:'/room'};
    }
    const ticket=coordinator.current(player);
    if(!ticket||ticket.matchId!==command.match)throw Error('TICKET_NOT_FOUND');
    if(command.op==='ready'){
        if(command.map_version!==RoomMap.map_version)throw Error('LOADED_MAP_MISMATCH');
        if(command.gameplay_version!==GameplayVersion)throw Error('GAMEPLAY_VERSION_MISMATCH');
        if(connections.get(player)?.ticket!==ticket.id)throw Error('ROOM_NOT_CONNECTED');
        return receipt(coordinator.ready(player,ticket.id,command.versions));
    }
    if(command.op==='leave'){
        const state=room(player,ticket.matchId!),game=games.get(ticket.matchId!);
        if(state.status==='started'&&game?.isAlive(player)){
            if(command.confirm_abandon!==true)throw Error('ABANDON_CONFIRMATION_REQUIRED');
            game.eliminate(player,'abandoned',clock()-state.startedAt!);
        }
        stop(player);
        const result=coordinator.leave(player,ticket.id);connections.get(player)?.socket.close(1000,'left');
        return receipt(result);
    }
    throw Error('INVALID_COMMAND');
}
wss.on('connection',socket=>{
    let player:string|null=null;
    const timeout=setTimeout(()=>socket.close(1008,'authentication required'),5000);
    socket.on('error',()=>{});
    socket.on('message',raw=>{
        try{
            if(player){
                if(connections.get(player)?.socket!==socket)throw Error('connection replaced');
                const ticket=coordinator.read(player,connections.get(player)!.ticket);
                // A final in-flight input can arrive after the authoritative freeze.
                if(!ticket?.matchId||ticket.status!=='started')return;
                if(ticket.pool.worldId!=='development-main'&&startDeliveries.has(ticket.matchId))return;
                const state=room(player,ticket.matchId),message=JSON.parse(raw.toString()),elapsed=clock()-state.startedAt!;
                if(message.type==='spectate'){socket.send(JSON.stringify({type:'spectate.result',code:games.get(ticket.matchId)?.spectate(player,message)??'SPECTATE_NOT_ALLOWED'}));}
                else if(message.type==='move'){
                    if(!games.get(ticket.matchId)?.input(player,message,elapsed))throw Error('invalid movement');
                }else{
                    const code=games.get(ticket.matchId)?.action(player,message,elapsed)??'ROOM_NOT_ACTIVE';
                    socket.send(JSON.stringify({type:'action.result',seq:Number.isSafeInteger(message.seq)?message.seq:0,code}));
                }
                return;
            }
            const message=JSON.parse(raw.toString());const grant=grants.get(message.room_ticket);
            if(message.type!=='authenticate'||!grant||grant.expires<=clock())throw Error('invalid credential');
            grants.delete(message.room_ticket);
            if(coordinator.current(grant.player)?.id!==grant.ticket)throw Error('stale room credential');
            const ticket=coordinator.markLoading(grant.player,grant.ticket);
            const state=room(grant.player,ticket.matchId!);
            if(state.status==='finished'||state.abandoned.includes(grant.player))throw Error('room ended');
            player=grant.player;clearTimeout(timeout);
            stop(player);
            connections.get(player)?.socket.close(1008,'connection replaced');
            connections.set(player,{socket,ticket:ticket.id,lastPong:performance.now(),nextPing:performance.now(),challenge:''});
            games.get(state.id)?.reconnect(player,clock()-state.startedAt!);
            socket.send(JSON.stringify(wire(player,state.id)));
        }catch{socket.close(1008,player?'invalid room input':'authentication failed');}
    });
    socket.on('pong',raw=>{if(!player)return;const c=connections.get(player);if(c?.socket===socket&&c.challenge&&raw.toString()===c.challenge){c.lastPong=performance.now();c.challenge='';}});
    socket.on('close',()=>{clearTimeout(timeout);if(player&&connections.get(player)?.socket===socket){stop(player);connections.delete(player);}});
});
let step=0;
const timer=setInterval(()=>{
    try{
        coordinator.tick();
        for(const [player,c] of connections){
            const now=performance.now();
            if(now-c.lastPong>=HeartbeatTimeoutMs){stop(player);connections.delete(player);c.socket.terminate();continue;}
            if(now>=c.nextPing){c.nextPing=now+HeartbeatIntervalMs;if(!c.challenge)c.challenge=randomBytes(8).toString('hex');c.socket.ping(c.challenge);}
        }
        for(const [id,timeline] of timelines){
            if(resultRosters.get(id)?.world!=='development-main'&&startDeliveries.has(id))continue;
            const snapshot=timeline.advance();snapshots.set(id,snapshot);
            games.get(id)?.advance(snapshot.elapsed_ms,snapshot.phase==='frozen');
            if(snapshot.phase==='frozen'){
                const roster=resultRosters.get(id)!;
                resultDeliveries.set(id,{event:{event:'results.frozen',match_id:id,world_id:roster.world,contribution:{...games.get(id)!.contributionHandoff(),scope:roster.world==='development-main'?'development':'formal'},previews:roster.players.map(p=>games.get(id)!.result(p).preview)},next:0});
                coordinator.finish(id);timelines.delete(id);resultRosters.delete(id);
            }
        }
        for(const delivery of [...startDeliveries.values(),...resultDeliveries.values()])if(delivery.next<=performance.now()){delivery.next=performance.now()+1000;process.stdout.write(JSON.stringify(delivery.event)+'\n');}
        for(const [key,g] of grants)if(g.expires<=clock())grants.delete(key);
        if(++step%4!==0)return;
        for(const [player,{socket,ticket:id}] of connections){
            const ticket=coordinator.read(player,id);
            if(!ticket.matchId||!['loading','ready','started'].includes(ticket.status)){socket.close(1008,'ticket ended');continue;}
            const state=room(player,ticket.matchId);
            if(socket.bufferedAmount>262144){socket.terminate();continue;}
            socket.send(JSON.stringify(wire(player,state.id)));
        }
    }catch{process.exitCode=1;wss.close();clearInterval(timer);process.exit(1);}
},50);
wss.on('listening',()=>{
    const input=createInterface({input:process.stdin,crlfDelay:Infinity});
    input.on('line',line=>{
        let id=null;
        try{if(line.length>16384)throw Error('INVALID_COMMAND');const command=JSON.parse(line);id=command.id;
            process.stdout.write(JSON.stringify({id,data:dispatch(command)})+'\n');
        }catch(error){const message=error instanceof Error?error.message:'';
            process.stdout.write(JSON.stringify({id,error:/^[A-Z_]+$/.test(message)?message:'ROOM_SERVICE_ERROR'})+'\n');}
    });
    input.on('close',()=>process.exit(0));
});
