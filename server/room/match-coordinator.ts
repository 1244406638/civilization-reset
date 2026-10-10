import { randomUUID, randomBytes } from 'node:crypto';
import { Seats, MinimumReadyHumans, MatchCollectionSeconds, HumanLoadSeconds } from '../shared/rules-generated.ts';

export interface Pool {
    worldId: string; mapId: string; clientCompatibility: string;
    protocolVersion: string; rulesVersion: string; contentVersion: string;
}
export interface Applicant { playerId: string; pool: Pool; appearance: Record<string, string>; }
export type TicketStatus = 'waiting'|'assigned'|'loading'|'ready'|'started'|'cancelled'|'expired'|'failed';
export interface Ticket {
    id: string; playerId: string; pool: Pool; appearance: Record<string,string>;
    status: TicketStatus; createdAt: number; deadlineAt: number; matchId: string|null;
}
export interface Seat { actorId: string; playerId: string|null; isBot: boolean; appearance: Record<string,string>; }
export interface Room {
    id: string; pool: Pool; status: 'loading'|'started'|'cancelled'|'finished';
    deadlineAt: number; startedAt: number|null; seed: string;
    tickets: string[]; seats: Seat[]; abandoned: string[];
}
const poolFields: (keyof Pool)[] = ['worldId','mapId','clientCompatibility','protocolVersion','rulesVersion','contentVersion'];
function key(pool: Pool): string { return JSON.stringify(poolFields.map(field => pool[field])); }
function text(value: unknown): value is string { return typeof value==='string' && value.length>0 && value.length<=128; }
function fail(code: string): never { throw new Error(code); }

/** Single authority, in-memory coordinator. The host must authenticate and serialize calls; no HTTP or economy decisions here. */
export class MatchCoordinator {
    private readonly clock: () => number;
    private readonly seed: () => string;
    private last: number;
    private readonly tickets = new Map<string,Ticket>();
    private readonly active = new Map<string,string>();
    private readonly rooms = new Map<string,Room>();
    constructor(clock: () => number, seed = () => randomBytes(16).toString('hex')) {
        this.clock=clock; this.seed=seed; this.last=clock();
        if (!Number.isFinite(this.last)||this.last<0) fail('INVALID_SERVER_CLOCK');
    }
    private time(): number {
        const now=this.clock();
        if (!Number.isFinite(now)||now<this.last) fail('INVALID_SERVER_CLOCK');
        this.last=now; return now;
    }
    create(applicant: Applicant): Ticket {
        if (!applicant||!text(applicant.playerId)||!applicant.pool||poolFields.some(f=>!text(applicant.pool[f])) ||
            !applicant.appearance||Array.isArray(applicant.appearance)||Object.keys(applicant.appearance).length>32 ||
            Object.entries(applicant.appearance).some(([k,v])=>!text(k)||!text(v))) fail('INVALID_APPLICANT');
        this.tick();
        const prior=this.active.get(applicant.playerId);
        if(prior){ const ticket=this.tickets.get(prior)!; if(key(ticket.pool)!==key(applicant.pool))fail('ACTIVE_MATCH_EXISTS'); return structuredClone(ticket); }
        const now=this.last;
        const queued=[...this.tickets.values()].filter(t=>t.status==='waiting'&&key(t.pool)===key(applicant.pool));
        const ticket: Ticket={id:randomUUID(),playerId:applicant.playerId,pool:structuredClone(applicant.pool),appearance:structuredClone(applicant.appearance),
            status:'waiting',createdAt:now,deadlineAt:queued.length?queued[0].deadlineAt:now+MatchCollectionSeconds*1000,matchId:null};
        this.tickets.set(ticket.id,ticket);this.active.set(ticket.playerId,ticket.id);
        return structuredClone(ticket);
    }
    private own(playerId: string,id: string): Ticket {
        const ticket=this.tickets.get(id);if(!ticket||ticket.playerId!==playerId)fail('TICKET_NOT_FOUND');return ticket;
    }
    read(playerId: string,id: string): Ticket { this.tick();return structuredClone(this.own(playerId,id)); }
    current(playerId: string): Ticket|null { this.tick();const id=this.active.get(playerId);return id?structuredClone(this.own(playerId,id)):null; }
    cancel(playerId: string,id: string): Ticket {
        this.tick();const ticket=this.own(playerId,id);
        if(ticket.status==='cancelled'||ticket.status==='expired'||ticket.status==='failed')return structuredClone(ticket);
        if(ticket.status!=='waiting')fail('MATCH_ALREADY_ASSIGNED');
        ticket.status='cancelled';this.release(ticket);return structuredClone(ticket);
    }
    markLoading(playerId: string,id: string): Ticket {
        this.tick();const ticket=this.own(playerId,id);
        if(ticket.status==='assigned')ticket.status='loading';
        else if(!['loading','ready','started'].includes(ticket.status))fail('MATCH_NOT_ACTIVE');
        return structuredClone(ticket);
    }
    ready(playerId: string,id: string,versions: Pick<Pool,'mapId'|'protocolVersion'|'rulesVersion'|'contentVersion'>): Ticket {
        this.tick();const ticket=this.own(playerId,id);
        if(!versions||(['mapId','protocolVersion','rulesVersion','contentVersion'] as const).some(f=>ticket.pool[f]!==versions[f]))fail('LOADED_VERSION_MISMATCH');
        if(!['assigned','loading','ready','started'].includes(ticket.status))fail('MATCH_NOT_ACTIVE');
        if(ticket.status!=='started'){
            ticket.status='ready';this.resolve(this.rooms.get(ticket.matchId!)!,this.last);
        }
        return structuredClone(ticket);
    }
    leave(playerId: string,id: string): Ticket {
        this.tick();const ticket=this.own(playerId,id);
        if(['cancelled','expired','failed'].includes(ticket.status))return structuredClone(ticket);
        if(ticket.status==='started'){
            const room=this.rooms.get(ticket.matchId!)!;
            if(room.status==='started'&&!room.abandoned.includes(playerId))room.abandoned.push(playerId);
            this.release(ticket);
        }else{
            ticket.status='cancelled';this.release(ticket);
            if(ticket.matchId)this.resolve(this.rooms.get(ticket.matchId)!,this.last);
        }
        return structuredClone(ticket);
    }
    releaseEliminated(playerId:string,id:string):void {this.release(this.own(playerId,id));}
    forMatch(playerId:string,matchId:string):Ticket {const room=this.room(playerId,matchId);return structuredClone(this.own(playerId,room.tickets.find(id=>this.tickets.get(id)!.playerId===playerId)!));}
    disconnect(playerId: string,id: string): Ticket { return this.read(playerId,id); }
    room(playerId: string,id: string): Room {
        this.tick();const room=this.rooms.get(id);
        if(!room||!room.tickets.some(t=>this.tickets.get(t)!.playerId===playerId))fail('ROOM_NOT_FOUND');
        return structuredClone(room);
    }
    /** Called only by the authoritative room host after its lifecycle ends. */
    finish(id: string): void {
        this.tick();const room=this.rooms.get(id);if(!room)fail('ROOM_NOT_FOUND');
        if(room.status==='finished')return;
        if(room.status!=='started')fail('ROOM_NOT_STARTED');
        room.status='finished';for(const id of room.tickets)this.release(this.tickets.get(id)!);
    }
    private summaries=new Map<string,{signature:string;revision:number}>();private summaryRevision=0;
    summary(player:string,id:string){
        this.tick();const ticket=this.own(player,id);
        if(["cancelled","expired","failed"].includes(ticket.status))return null;
        let candidate:string,humans:number,bots=0,phase:string;
        if(ticket.matchId){const room=this.rooms.get(ticket.matchId)!;candidate=room.id;humans=room.seats.filter(s=>!s.isBot).length;bots=room.seats.filter(s=>s.isBot).length;phase='allocated';}
        else{const queue=[...this.tickets.values()].filter(t=>t.status==='waiting'&&key(t.pool)===key(ticket.pool));const index=queue.findIndex(t=>t.id===id);const batch=queue.slice(Math.max(0,Math.floor(index/Seats)*Seats),Math.max(0,Math.floor(index/Seats)*Seats)+Seats);candidate=batch[0]?.id??id;humans=batch.length;phase='queued';}
        if(!humans)return null;
        const signature=JSON.stringify([humans,bots,phase]),old=this.summaries.get(candidate);
        const revision=old?.signature===signature?old.revision:++this.summaryRevision;this.summaries.set(candidate,{signature,revision});
        return {candidate_id:candidate,revision,capacity:Seats,human_slots:humans,bot_slots:bots,phase,can_cancel:ticket.status==='waiting'};
    }
    private roster(humans:Ticket[],id:string):Seat[]{
        const seats:Seat[]=humans.map(t=>({actorId:t.playerId,playerId:t.playerId,isBot:false,appearance:structuredClone(t.appearance)}));
        while(seats.length<Seats)seats.push({actorId:'bot:'+id+':'+seats.length,playerId:null,isBot:true,appearance:{base_avatar_id:seats.length%2?'appearance_male_01':'appearance_female_01'}});
        return seats;
    }
    private release(ticket: Ticket): void { if(this.active.get(ticket.playerId)===ticket.id)this.active.delete(ticket.playerId); }
    tick(): void {
        const now=this.time();
        for(const room of this.rooms.values())if(room.status==='loading')this.resolve(room,now);
        const pools=new Map<string,Ticket[]>();
        for(const ticket of this.tickets.values())if(ticket.status==='waiting'){
            const k=key(ticket.pool);if(!pools.has(k))pools.set(k,[]);pools.get(k)!.push(ticket);
        }
        for(const queue of pools.values()){
            while(queue.length&&queue[0].deadlineAt<=now){
                const batch=queue.splice(0,Seats);const seed=this.seed();if(!text(seed))fail('INVALID_SERVER_SEED');
                const room: Room={id:randomUUID(),pool:structuredClone(batch[0].pool),status:'loading',deadlineAt:now+HumanLoadSeconds*1000,
                    startedAt:null,seed,tickets:batch.map(t=>t.id),seats:[],abandoned:[]};
                room.seats=this.roster(batch,room.id);this.rooms.set(room.id,room);
                for(const ticket of batch){ticket.status='assigned';ticket.matchId=room.id;ticket.deadlineAt=room.deadlineAt;}
            }
        }
    }
    private resolve(room: Room,now: number): void {
        if(room.status!=='loading')return;
        let humans=room.tickets.map(id=>this.tickets.get(id)!).filter(t=>['assigned','loading','ready'].includes(t.status));
        if(now>=room.deadlineAt){
            for(const ticket of humans)if(ticket.status!=='ready'){ticket.status='expired';this.release(ticket);}
            humans=humans.filter(t=>t.status==='ready');
        }
        if(humans.length===0){room.status='cancelled';room.seats=[];return;}
        // Loading membership is live; only the started roster is frozen.
        room.seats=this.roster(humans,room.id);
        if(humans.some(t=>t.status!=='ready'))return;
        if(humans.length<MinimumReadyHumans){room.status='cancelled';return;}
        room.startedAt=now;room.status='started';for(const ticket of humans)ticket.status='started';
    }
}
