"""Central authoritative storage. Mutation methods are trusted-server-only, never HTTP handlers."""
import hashlib
import json
import re
import time
import rules_generated as R
from datetime import datetime, timedelta, timezone

TZ = timezone(timedelta(hours=8))
FIELDS = ('match_id','actor_id','outcome','objective_completed','score','score_breakdown','proposed_collection_coin_delta','proposed_codex_unlocks','frozen_tick')

def encoded(value):
    return json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(',', ':'), allow_nan=False)

def calendar(stamp):
    if type(stamp) is not int or stamp < 0: raise ValueError('INVALID_SERVER_TIME')
    day = datetime.fromtimestamp(stamp / 1000, TZ).date()
    return day.isoformat(), (day-timedelta(days=day.weekday())).isoformat()

def identity(value):
    return isinstance(value,str) and bool(re.fullmatch(r'[A-Za-z0-9_-]{1,128}',value))

class FormalWorldStore:
    def __init__(self, db, servers=None, clock=None, rule='fd1-score-1'):
        self.db, self.servers = db, dict(servers or {})
        if any(not identity(s) or not identity(w) or w=='development-main' for s,w in self.servers.items()): raise ValueError('INVALID_FORMAL_DIRECTORY')
        if not identity(rule): raise ValueError('INVALID_SCORE_RULE')
        self.rule, self.clock = rule, clock or (lambda: int(time.time()*1000))
        with db:
            db.executescript('''
CREATE TABLE IF NOT EXISTS fw_profiles(account TEXT NOT NULL, world TEXT NOT NULL, player TEXT NOT NULL UNIQUE, revision INTEGER NOT NULL, body TEXT NOT NULL, PRIMARY KEY(account,world));
CREATE TABLE IF NOT EXISTS fw_mutations(account TEXT NOT NULL, world TEXT NOT NULL, op TEXT NOT NULL, payload TEXT NOT NULL, response TEXT NOT NULL, PRIMARY KEY(account,world,op));
CREATE TABLE IF NOT EXISTS fw_starts(match TEXT PRIMARY KEY, world TEXT NOT NULL, started INTEGER NOT NULL, day TEXT NOT NULL, week TEXT NOT NULL, rule TEXT NOT NULL, roster TEXT NOT NULL, state TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS fw_eligibility(match TEXT NOT NULL, account TEXT NOT NULL, player TEXT NOT NULL, day TEXT NOT NULL, eligible INTEGER NOT NULL, PRIMARY KEY(match,account));
CREATE TABLE IF NOT EXISTS fw_refunds(match TEXT NOT NULL, account TEXT NOT NULL, PRIMARY KEY(match,account));
CREATE TABLE IF NOT EXISTS fw_results(match TEXT NOT NULL, player TEXT NOT NULL, digest TEXT NOT NULL, body TEXT NOT NULL, PRIMARY KEY(match,player));
CREATE TABLE IF NOT EXISTS fw_wallets(player TEXT PRIMARY KEY, balance TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS fw_wallet_entries(match TEXT NOT NULL, player TEXT NOT NULL, delta TEXT NOT NULL, PRIMARY KEY(match,player));
CREATE TABLE IF NOT EXISTS fw_codex(player TEXT NOT NULL, entry TEXT NOT NULL, PRIMARY KEY(player,entry));
CREATE TABLE IF NOT EXISTS fw_scores(seq INTEGER PRIMARY KEY AUTOINCREMENT, match TEXT NOT NULL, world TEXT NOT NULL, player TEXT NOT NULL, week TEXT NOT NULL, rule TEXT NOT NULL, score INTEGER NOT NULL, victory INTEGER NOT NULL, public_score INTEGER NOT NULL, started INTEGER NOT NULL, committed INTEGER NOT NULL, UNIQUE(match,player));
CREATE TABLE IF NOT EXISTS fw_contributions(match TEXT NOT NULL, world TEXT NOT NULL, points INTEGER NOT NULL, evidence TEXT NOT NULL, PRIMARY KEY(match,world));
CREATE TABLE IF NOT EXISTS fw_outbox(match TEXT NOT NULL, player TEXT NOT NULL, body TEXT NOT NULL, PRIMARY KEY(match,player));
CREATE TABLE IF NOT EXISTS fw_conflicts(match TEXT NOT NULL, digest TEXT NOT NULL, PRIMARY KEY(match,digest));
CREATE TABLE IF NOT EXISTS fw_era_config(world TEXT PRIMARY KEY, revision INTEGER NOT NULL, body TEXT NOT NULL, updated INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS fw_era_opened(world TEXT NOT NULL, era TEXT NOT NULL, body TEXT NOT NULL, opened INTEGER NOT NULL, PRIMARY KEY(world,era));
CREATE INDEX IF NOT EXISTS fw_eligibility_day ON fw_eligibility(account,day,eligible);
CREATE INDEX IF NOT EXISTS fw_scores_week ON fw_scores(world,week,rule,seq);
''')
    def world(self, server):
        if server not in self.servers: raise ValueError('FORMAL_WORLD_UNAVAILABLE')
        return self.servers[server]
    def provision(self, account, server, player, body):
        """Called by the authenticated identity/character authority, not by clients."""
        world=self.world(server)
        if not identity(account) or not identity(player) or not isinstance(body,dict): raise ValueError('INVALID_PROFILE')
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            old=self.db.execute('SELECT player,body FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
            if old:
                if old!=(player,encoded(body)): raise ValueError('PROFILE_EXISTS')
            else:self.db.execute('INSERT INTO fw_profiles VALUES(?,?,?,1,?)',(account,world,player,encoded(body)))
        return self.profile(account,server)
    def create_initial_role(self, account, server, name, avatar):
        """Authenticated handler validates name/moderation before this atomic creation."""
        import uuid
        world=self.world(server)
        if not identity(account) or not isinstance(name,str) or not 2<=len(name)<=10 or avatar not in ('appearance_female_01','appearance_male_01'):
            raise ValueError('INVALID_PROFILE')
        created=False
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            row=self.db.execute('SELECT player FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
            if row is None:
                player='player-'+uuid.uuid4().hex
                stamp=datetime.fromtimestamp(self.clock()/1000,timezone.utc).isoformat().replace('+00:00','Z')
                role={'role_id':'role-'+uuid.uuid4().hex,'player_id':player,'world_id':world,'display_name':name,'base_avatar_id':avatar,'appearance_id':avatar,'appearance':{},'revision':1,'created_at':stamp,'entitlements':['local-initial'],'onboarding_state':'not_started',
                      'fd07_tutorial':{'player_id':player,'tutorial_version':'fd07-v1','stage_id':'G01','status':'not_started','revision':0,'updated_at':None}}
                self.db.execute('INSERT INTO fw_profiles VALUES(?,?,?,1,?)',(account,world,player,encoded(role)))
                self.db.execute('INSERT INTO fw_wallets VALUES(?,?)',(player,'0'))
                created=True
        saved=self.identity_profile(account,server)
        return {'kind':'created' if created else 'existing','role':saved['profile'],'profile':{'player_id':saved['player_id'],'world_id':world,'role_id':saved['profile']['role_id'],'revision':saved['revision'],'default_entitlements':saved['profile'].get('entitlements',[])}}

    def identity_profile(self, account, server):
        world=self.world(server)
        row=self.db.execute('SELECT player,revision,body FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
        if not row:raise ValueError('PROFILE_NOT_FOUND')
        return dict(world_id=world,player_id=row[0],revision=row[1],profile=json.loads(row[2]))

    def profile(self, account, server):
        world=self.world(server)
        # One read transaction prevents mixed old/new profile, wallet and codex snapshots.
        with self.db:
            self.db.execute('BEGIN')
            row=self.db.execute('SELECT player,revision,body FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
            if not row: raise ValueError('PROFILE_NOT_FOUND')
            player,revision,body=row
            wallet=self.db.execute('SELECT balance FROM fw_wallets WHERE player=?',(player,)).fetchone()
            codex=[r[0] for r in self.db.execute('SELECT entry FROM fw_codex WHERE player=? ORDER BY entry',(player,))]
            return dict(world_id=world,player_id=player,revision=revision,profile=json.loads(body),collection_coin_balance=wallet[0] if wallet else '0',codex_unlocked=codex)
    def appearance(self, account, server, revision, appearance, operation):
        world=self.world(server)
        if not identity(operation) or type(revision) is not int or not isinstance(appearance,dict): raise ValueError('INVALID_ARGUMENT')
        payload=encoded([revision,appearance])
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            prior=self.db.execute('SELECT payload,response FROM fw_mutations WHERE account=? AND world=? AND op=?',(account,world,operation)).fetchone()
            if prior:
                if prior[0]!=payload:raise ValueError('IDEMPOTENCY_CONFLICT')
                return json.loads(prior[1])
            row=self.db.execute('SELECT revision,body FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
            if not row:raise ValueError('PROFILE_NOT_FOUND')
            if row[0]!=revision:raise ValueError('VERSION_CONFLICT')
            body=json.loads(row[1]);owned=body.get('owned_outfits',[])
            if set(appearance)!={'outfit_id'} or appearance['outfit_id'] not in owned:raise ValueError('OUTFIT_NOT_OWNED')
            body['appearance']=appearance;result=dict(revision=revision+1,appearance=appearance)
            self.db.execute('UPDATE fw_profiles SET revision=?,body=? WHERE account=? AND world=?',(revision+1,encoded(body),account,world))
            self.db.execute('INSERT INTO fw_mutations VALUES(?,?,?,?,?)',(account,world,operation,payload,encoded(result)))
            return result
    def started(self,event):
        if set(event)!={'event','match_id','world_id','started_ms','players'} or event['event']!='match.started':raise ValueError('INVALID_START')
        match,world,stamp,players=(event[k] for k in ('match_id','world_id','started_ms','players'))
        if not identity(match) or world not in self.servers.values() or not isinstance(players,list) or not 1<=len(players)<=50 or any(not identity(p) for p in players) or len(set(players))!=len(players):raise ValueError('LOADED_HUMANS_REQUIRED')
        day,week=calendar(stamp);roster=encoded(sorted(players))
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            old=self.db.execute('SELECT world,started,roster FROM fw_starts WHERE match=?',(match,)).fetchone()
            if old:
                if old!=(world,stamp,roster):raise ValueError('START_CONFLICT')
                return
            accounts=[]
            for player in players:
                row=self.db.execute('SELECT account FROM fw_profiles WHERE player=? AND world=?',(player,world)).fetchone()
                if not row:raise ValueError('AUTHENTICATED_PROFILE_REQUIRED')
                accounts.append((row[0],player))
            # The active-seat constraint is global across formal worlds and server aliases.
            for account,_ in accounts:
                if self.db.execute("SELECT 1 FROM fw_eligibility e JOIN fw_starts s ON s.match=e.match WHERE e.account=? AND s.state='started'",(account,)).fetchone():raise ValueError('ACTIVE_FORMAL_MATCH')
            self.db.execute('INSERT INTO fw_starts VALUES(?,?,?,?,?,?,?,?)',(match,world,stamp,day,week,self.rule,roster,'started'))
            for account,player in accounts:
                used=self.db.execute('SELECT count(*) FROM fw_eligibility e LEFT JOIN fw_refunds r ON r.match=e.match AND r.account=e.account WHERE e.account=? AND e.day=? AND e.eligible=1 AND r.match IS NULL',(account,day)).fetchone()[0]
                self.db.execute('INSERT INTO fw_eligibility VALUES(?,?,?,?,?)',(match,account,player,day,int(used<R.DailyContributionLimit)))
    def abort(self,match):
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            row=self.db.execute('SELECT state FROM fw_starts WHERE match=?',(match,)).fetchone()
            if not row:raise ValueError('START_REQUIRED')
            if row[0]=='committed':raise ValueError('ALREADY_COMMITTED')
            self.db.execute("UPDATE fw_starts SET state='aborted' WHERE match=?",(match,))
            self.db.execute('INSERT OR IGNORE INTO fw_refunds SELECT match,account FROM fw_eligibility WHERE match=? AND eligible=1',(match,))
            for (player,) in self.db.execute('SELECT player FROM fw_eligibility WHERE match=?',(match,)).fetchall():
                result=dict(match_id=match,outcome='aborted',objective_completed=False,score=0,
                    score_breakdown=dict(victory=0,objective=0,public_task=0,memory=0,trick=0),
                    collection_coin_delta='0',codex_unlocked=[],world_contribution=0)
                digest=hashlib.sha256(encoded(result).encode()).hexdigest();result['digest']=digest
                self.db.execute('INSERT OR IGNORE INTO fw_results VALUES(?,?,?,?)',(match,player,digest,encoded(result)))
                self.db.execute('INSERT OR IGNORE INTO fw_outbox VALUES(?,?,?)',(match,player,encoded(dict(type='result_aborted',result=result))))

    @staticmethod
    def validate(preview,match):
        if not isinstance(preview,dict) or set(preview)!=set(FIELDS)|{'digest'} or preview['match_id']!=match:raise ValueError('INVALID_RESULT')
        digest=hashlib.sha256(json.dumps({k:preview[k] for k in FIELDS},ensure_ascii=False,separators=(',',':'),allow_nan=False).encode()).hexdigest()
        if preview['digest']!=digest or type(preview['frozen_tick']) is not int or preview['frozen_tick']!=R.DurationSeconds*R.TickRate:raise ValueError('INVALID_RESULT_DIGEST')
        score=preview['score'];parts=preview['score_breakdown'];victory=preview['outcome']=='victory'
        if preview['outcome'] not in ('victory','survived_unqualified','eliminated') or type(preview['objective_completed']) is not bool or victory and not preview['objective_completed']:raise ValueError('INVALID_OUTCOME')
        caps=dict(victory=R.ScoreVictory,objective=R.ScoreObjective,public_task=R.ScorePublicTaskCap,memory=R.ScoreMemoryCap,trick=R.ScoreTrickCap)
        if not isinstance(parts,dict) or set(parts)!=set(caps) or any(type(parts[k]) is not int or not 0<=parts[k]<=caps[k] for k in caps) or type(score) is not int or score!=sum(parts.values()):raise ValueError('INVALID_SCORE')
        if parts['victory']!=(R.ScoreVictory if victory else 0) or parts['objective']!=(R.ScoreObjective if preview['objective_completed'] else 0) or not victory and parts['memory']:raise ValueError('INVALID_SCORE')
        delta=preview['proposed_collection_coin_delta'];codex=preview['proposed_codex_unlocks']
        if not isinstance(delta,str) or not re.fullmatch(r'0|[1-9][0-9]{0,18}',delta) or int(delta)>9223372036854775807 or not isinstance(codex,list) or any(not identity(c) for c in codex) or not victory and (delta!='0' or codex):raise ValueError('INVALID_REWARD')
        return digest
    def commit(self,event):
        if set(event)!={'event','match_id','world_id','previews','contribution'} or event['event']!='results.frozen':raise ValueError('INVALID_RESULT_HANDOFF')
        match=event['match_id'];previews=event['previews'];evidence=event['contribution']
        if not isinstance(previews,list) or not 1<=len(previews)<=50:raise ValueError('LOADED_HUMANS_REQUIRED')
        for p in previews:self.validate(p,match)
        players=[p['actor_id'] for p in previews]
        if len(set(players))!=len(players):raise ValueError('INVALID_ROSTER')
        conflict=False
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            start=self.db.execute('SELECT world,started,week,rule,roster,state FROM fw_starts WHERE match=?',(match,)).fetchone()
            if not start or start[0]!=event['world_id'] or start[4]!=encoded(sorted(players)):raise ValueError('LOADED_START_REQUIRED')
            if start[5]=='aborted':raise ValueError('MATCH_ABORTED')
            if self.clock()<start[1]+R.DurationSeconds*1000:raise ValueError('ROUND_NOT_FROZEN')
            total,allocations=self.contribution(match,evidence,previews)
            prior=self.db.execute('SELECT evidence FROM fw_contributions WHERE match=?',(match,)).fetchone()
            if prior and prior[0]!=encoded(evidence):conflict=True
            for p in previews:
                old=self.db.execute('SELECT digest FROM fw_results WHERE match=? AND player=?',(match,p['actor_id'])).fetchone()
                if old and old[0]!=p['digest']:conflict=True
            if conflict:
                self.db.execute('INSERT OR IGNORE INTO fw_conflicts VALUES(?,?)',(match,hashlib.sha256(encoded(event).encode()).hexdigest()))
            elif start[5]!='committed':
                # Persist one server commit time for all members, never a client wall clock.
                last=self.db.execute('SELECT max(committed) FROM fw_scores').fetchone()[0] or 0
                committed=max(self.clock(),last)
                for p in previews:
                    player=p['actor_id'];delta=p['proposed_collection_coin_delta']
                    wallet=self.db.execute('SELECT balance FROM fw_wallets WHERE player=?',(player,)).fetchone()
                    balance=(int(wallet[0]) if wallet else 0)+int(delta)
                    if balance>9223372036854775807:raise ValueError('WALLET_OVERFLOW')
                    self.db.execute('INSERT INTO fw_wallet_entries VALUES(?,?,?)',(match,player,delta))
                    self.db.execute('INSERT INTO fw_wallets VALUES(?,?) ON CONFLICT(player) DO UPDATE SET balance=excluded.balance',(player,str(balance)))
                    unlocked=[]
                    for entry in sorted(set(p['proposed_codex_unlocks'])):
                        if self.db.execute('INSERT OR IGNORE INTO fw_codex VALUES(?,?)',(player,entry)).rowcount:unlocked.append(entry)
                    result={k:p[k] for k in ('match_id','outcome','objective_completed','score','score_breakdown')}
                    result.update(collection_coin_delta=delta,codex_unlocked=unlocked,world_contribution=allocations[player],digest=p['digest'])
                    self.db.execute('INSERT INTO fw_results VALUES(?,?,?,?)',(match,player,p['digest'],encoded(result)))
                    self.db.execute('INSERT INTO fw_scores(match,world,player,week,rule,score,victory,public_score,started,committed) VALUES(?,?,?,?,?,?,?,?,?,?)',(match,start[0],player,start[2],start[3],p['score'],int(p['outcome']=='victory'),p['score_breakdown']['public_task'],start[1],committed))
                    self.db.execute('INSERT INTO fw_outbox VALUES(?,?,?)',(match,player,encoded(dict(type='result_committed',result=result))))
                self.db.execute('INSERT INTO fw_contributions VALUES(?,?,?,?)',(match,start[0],total,encoded(evidence)))
                self.db.execute("UPDATE fw_starts SET state='committed' WHERE match=?",(match,))
                self._advance_world(start[0])
        if conflict:raise ValueError('RESULT_DIGEST_CONFLICT')
    def contribution(self,match,evidence,previews):
        if not isinstance(evidence,dict) or set(evidence)!={'scope','facts','calculation'} or evidence['scope']!='formal':raise ValueError('INVALID_CONTRIBUTION')
        facts=evidence['facts'];players={p['actor_id']:p for p in previews}
        if not isinstance(facts,list) or len(facts)!=len(players) or {f.get('actor_id') for f in facts if isinstance(f,dict)}!=set(players):raise ValueError('INVALID_CONTRIBUTION_ROSTER')
        eligible={r[0] for r in self.db.execute('SELECT player FROM fw_eligibility WHERE match=? AND eligible=1',(match,))}
        actors=[];seen_nodes=set();seen_stories=set()
        for f in facts:
            if set(f)!={'actor_id','active_ms','rooms','public_nodes','story_instances','victory'} or type(f['active_ms']) is not int or not 0<=f['active_ms']<=R.DurationSeconds*1000 or type(f['victory']) is not bool or f['victory']!=(players[f['actor_id']]['outcome']=='victory'):raise ValueError('INVALID_CONTRIBUTION_FACT')
            for key in ('rooms','public_nodes','story_instances'):
                if not isinstance(f[key],list) or any(not identity(x) for x in f[key]) or len(set(f[key]))!=len(f[key]):raise ValueError('INVALID_CONTRIBUTION_FACT')
            if not set(f['rooms'])<=set('ABCDEFGHIJKL') or not set(f['public_nodes'])<={f'Q{i:03}' for i in range(1,11)} or len(f['story_instances'])>1:raise ValueError('INVALID_CONTRIBUTION_FACT')
            if seen_nodes.intersection(f['public_nodes']) or seen_stories.intersection(f['story_instances']):raise ValueError('DUPLICATE_CONTRIBUTION_FACT')
            seen_nodes.update(f['public_nodes']);seen_stories.update(f['story_instances'])
            if f['actor_id'] in eligible and f['active_ms']>=R.EffectiveActivityMs and (len(f['rooms'])>=2 or f['public_nodes']):actors.append(f)
        allocations={p:0 for p in players}
        if not any(f['victory'] for f in actors):return 0,allocations
        total=1+min(R.ContributionPublicCap,sum(len(f['public_nodes'])*R.PublicProgressReward for f in actors))//R.ContributionPublicDivisor+min(R.ContributionStoryCap,sum(len(f['story_instances']) for f in actors if f['victory']))
        weights={f['actor_id']:1+len(f['public_nodes'])+(2+2*len(f['story_instances']) if f['victory'] else 0) for f in actors};den=sum(weights.values())
        for p,w in weights.items():allocations[p]=total*w//den
        for p in sorted(weights,key=lambda p:(-(total*weights[p]%den),p))[:total-sum(allocations.values())]:allocations[p]+=1
        return total,allocations
    def result(self,match,player):
        row=self.db.execute('SELECT body FROM fw_results WHERE match=? AND player=?',(match,player)).fetchone()
        return json.loads(row[0]) if row else None
    def configure_eras(self,world,config):
        if world not in self.servers.values() or not isinstance(config,dict) or set(config)!={'revision','eras'}:raise ValueError('INVALID_ERA_CONFIG')
        revision=config['revision'];eras=config['eras']
        if type(revision) is not int or not 1<=revision<=1000000000 or not isinstance(eras,list) or len(eras)!=9:raise ValueError('INVALID_ERA_CONFIG')
        prior=-1;missing=False
        for i,e in enumerate(eras):
            if not isinstance(e,dict) or set(e)!={'era_id','title','threshold','released','map_ids','story_preview'} or e['era_id']!=f'E{i:03}':raise ValueError('INVALID_ERA_CONFIG')
            if not isinstance(e['title'],str) or not 1<=len(e['title'])<=40 or not isinstance(e['story_preview'],str) or len(e['story_preview'])>200 or type(e['released']) is not bool:raise ValueError('INVALID_ERA_CONFIG')
            if not isinstance(e['map_ids'],list) or len(e['map_ids'])>20 or len(set(e['map_ids']))!=len(e['map_ids']) or any(not identity(m) for m in e['map_ids']):raise ValueError('INVALID_ERA_CONFIG')
            threshold=e['threshold']
            if threshold is None:missing=True
            elif type(threshold) is not int or not 0<=threshold<=9007199254740991 or missing or threshold<=prior:raise ValueError('INVALID_ERA_CONFIG')
            else:prior=threshold
            if i==0 and (threshold!=0 or not e['released']):raise ValueError('INVALID_ERA_CONFIG')
            if threshold is None and e['released']:raise ValueError('INVALID_ERA_CONFIG')
        body=encoded(eras)
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            old=self.db.execute('SELECT revision,body FROM fw_era_config WHERE world=?',(world,)).fetchone()
            if old and revision==old[0] and body!=old[1]:raise ValueError('ERA_CONFIG_CONFLICT')
            if not old or revision>old[0]:
                self.db.execute('INSERT INTO fw_era_config VALUES(?,?,?,?) ON CONFLICT(world) DO UPDATE SET revision=excluded.revision,body=excluded.body,updated=excluded.updated',(world,revision,body,self.clock()))
            self._advance_world(world)

    def _advance_world(self,world):
        row=self.db.execute('SELECT body FROM fw_era_config WHERE world=?',(world,)).fetchone()
        if not row:return
        total=self.db.execute('SELECT coalesce(sum(points),0) FROM fw_contributions WHERE world=?',(world,)).fetchone()[0]
        opened={r[0] for r in self.db.execute('SELECT era FROM fw_era_opened WHERE world=?',(world,))}
        for e in json.loads(row[0]):
            if e['era_id'] in opened:continue
            if e['threshold'] is None or total<e['threshold'] or not e['released']:break
            self.db.execute('INSERT OR IGNORE INTO fw_era_opened VALUES(?,?,?,?)',(world,e['era_id'],encoded(e),self.clock()))

    def world_progress(self,account,world):
        if world not in self.servers.values():raise ValueError('WORLD_NOT_FOUND')
        with self.db:
            self.db.execute('BEGIN')
            profile=self.db.execute('SELECT player FROM fw_profiles WHERE account=? AND world=?',(account,world)).fetchone()
            if not profile:raise ValueError('PROFILE_NOT_FOUND')
            config=self.db.execute('SELECT revision,body,updated FROM fw_era_config WHERE world=?',(world,)).fetchone()
            if not config:raise ValueError('WORLD_CONFIG_REQUIRED')
            total,count=self.db.execute('SELECT coalesce(sum(points),0),count(*) FROM fw_contributions WHERE world=?',(world,)).fetchone()
            opened={era:(json.loads(body),stamp) for era,body,stamp in self.db.execute('SELECT era,body,opened FROM fw_era_opened WHERE world=?',(world,))}
            eras=[];next_era=None;maps=[];current=None
            for configured in json.loads(config[1]):
                e=dict(opened.get(configured['era_id'],(configured,None))[0]);is_open=e['era_id'] in opened
                e['state']='published' if is_open else 'configuration_required' if e['threshold'] is None else 'preparing' if total>=e['threshold'] else 'collecting'
                if is_open:
                    current=e['era_id'];maps.extend(m for m in e['map_ids'] if m not in maps)
                elif next_era is None:next_era=e
                else:e['state']='locked'
                eras.append(e)
            recent=[]
            for match,body in self.db.execute('SELECT r.match,r.body FROM fw_results r JOIN fw_scores s ON s.match=r.match AND s.player=r.player WHERE r.player=? AND s.world=? ORDER BY s.seq DESC LIMIT 10',(profile[0],world)):
                recent.append(dict(match_id=match,points=json.loads(body)['world_contribution']))
            committed=self.db.execute('SELECT max(committed) FROM fw_scores WHERE world=?',(world,)).fetchone()[0] or 0
            stamp=max(config[2],committed,max((v[1] for v in opened.values()),default=0))
            return dict(world_id=world,total_points=total,current_era_id=current,eras=eras,
                next_threshold=next_era['threshold'] if next_era else None,content_state=next_era['state'] if next_era else 'complete',
                revision=config[0]+count+len(opened),updated_at=datetime.fromtimestamp(stamp/1000,timezone.utc).isoformat(),
                opened_maps=maps,next_story_preview=next_era['story_preview'] if next_era else '',recent_contributions=recent)

    def leaderboard(self,account,server,week=None,cursor=0,limit=20):
        world=self.world(server);week=week or calendar(self.clock())[1]
        try:day=datetime.strptime(week,'%Y-%m-%d').date()
        except (TypeError,ValueError):raise ValueError('INVALID_WEEK') from None
        if day.weekday()!=0 or day.isoformat()!=week or type(cursor) is not int or not 0<=cursor<100 or type(limit) is not int or not 1<=limit<=100:raise ValueError('INVALID_ARGUMENT')
        with self.db:
            self.db.execute('BEGIN')
            profiles={p:(a,json.loads(b)) for a,p,b in self.db.execute('SELECT account,player,body FROM fw_profiles WHERE world=?',(world,))}
            own=next((p for p,(a,_) in profiles.items() if a==account),None)
            if own is None:raise ValueError('PROFILE_NOT_FOUND')
            rows=self.db.execute('SELECT match,player,score,victory,public_score,started,committed FROM fw_scores WHERE world=? AND week=? AND rule=? ORDER BY seq',(world,week,self.rule)).fetchall()
            best={};values={};achieved={}
            for match,p,score,victory,public,started,committed in rows:
                best[p]=sorted(best.get(p,[])+[(score,victory,public,started,match)],key=lambda r:(-r[0],-r[1],-r[2],r[3],r[4]))[:10]
                value=tuple(sum(r[i] for r in best[p]) for i in range(3))
                if values.get(p)!=value:achieved[p]=committed
                values[p]=value
            ordered=sorted(values,key=lambda p:(-values[p][0],-values[p][1],-values[p][2],achieved[p],p))
            entries=[dict(rank=i+1,player_id=p,display_name=profiles[p][1].get('display_name',''),avatar_summary={**profiles[p][1].get('appearance',{}),'base_avatar_id':profiles[p][1].get('base_avatar_id')},total_score=values[p][0],victory_count=values[p][1],public_task_score=values[p][2],achieved_at=achieved[p]) for i,p in enumerate(ordered)]
            end=min(cursor+limit,100,len(entries))
            return dict(week_key=week,current_week_key=calendar(self.clock())[1],week_start_at=int(datetime.combine(day,datetime.min.time(),TZ).timestamp()*1000),week_end_at=int(datetime.combine(day+timedelta(days=7),datetime.min.time(),TZ).timestamp()*1000),generated_at=self.clock(),score_rule_version=self.rule,updated_at=max((r[6] for r in rows),default=None),entries=entries[cursor:end],self=next((e for e in entries if e['player_id']==own),None),next_cursor=end if end<min(100,len(entries)) else None)
