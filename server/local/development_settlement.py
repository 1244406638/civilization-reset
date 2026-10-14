"""Development-only atomic settlement. Never writes the formal economy or ranking."""
import re
import json
import time
from datetime import datetime,timedelta,timezone


def encoded(value):
    return json.dumps(value,ensure_ascii=False,sort_keys=True,separators=(',',':'),allow_nan=False)


class DevelopmentSettlement:
    def __init__(self, db):
        self.db=db
        with db:
            db.execute('CREATE TABLE IF NOT EXISTS development_starts (match_id TEXT PRIMARY KEY, body TEXT NOT NULL)')
            db.execute('CREATE TABLE IF NOT EXISTS development_results (match_id TEXT NOT NULL, player_id TEXT NOT NULL, digest TEXT NOT NULL, body TEXT NOT NULL, PRIMARY KEY(match_id,player_id))')
            db.execute('CREATE TABLE IF NOT EXISTS development_wallets (player_id TEXT PRIMARY KEY, balance TEXT NOT NULL)')
            db.execute('CREATE TABLE IF NOT EXISTS development_wallet_entries (match_id TEXT NOT NULL, player_id TEXT NOT NULL, delta TEXT NOT NULL, PRIMARY KEY(match_id,player_id))')
            db.execute('CREATE TABLE IF NOT EXISTS development_codex (player_id TEXT NOT NULL, codex_id TEXT NOT NULL, match_id TEXT NOT NULL, PRIMARY KEY(player_id,codex_id))')
            db.execute('CREATE TABLE IF NOT EXISTS development_scores (match_id TEXT NOT NULL, player_id TEXT NOT NULL, score INTEGER NOT NULL, PRIMARY KEY(match_id,player_id))')
            db.execute('CREATE TABLE IF NOT EXISTS development_contributions (match_id TEXT NOT NULL, world_id TEXT NOT NULL, points INTEGER NOT NULL CHECK(points=0), PRIMARY KEY(match_id,world_id))')
            db.execute('CREATE TABLE IF NOT EXISTS development_outbox (match_id TEXT NOT NULL, player_id TEXT NOT NULL, body TEXT NOT NULL, PRIMARY KEY(match_id,player_id))')
        self.ensure_notifications()

    def started(self,event):
        if set(event)!={'event','match_id','world_id','started_ms','players'} or event['event']!='match.started' or event['world_id']!='development-main':raise ValueError('INVALID_START')
        if not isinstance(event['match_id'],str) or not re.fullmatch(r'[a-f0-9-]{36}',event['match_id']):raise ValueError('INVALID_START')
        players=event['players']
        if type(event['started_ms']) is not int or event['started_ms']<0 or not isinstance(players,list) or not 1<=len(players)<=50 or any(not isinstance(p,str) for p in players) or len(set(players))!=len(players):raise ValueError('INVALID_START')
        event={**event,'players':sorted(players)};body=encoded(event)
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            for player in players:
                if not self.db.execute("SELECT 1 FROM world_profiles WHERE player_id=? AND world_id='development-main'",(player,)).fetchone():raise ValueError('RESULT_PROFILE_NOT_FOUND')
            old=self.db.execute('SELECT body FROM development_starts WHERE match_id=?',(event['match_id'],)).fetchone()
            if old and old[0]!=body:raise ValueError('START_CONFLICT')
            self.db.execute('INSERT OR IGNORE INTO development_starts VALUES(?,?)',(event['match_id'],body))

    def commit(self,match):
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            start=self.db.execute('SELECT body FROM development_starts WHERE match_id=?',(match,)).fetchone()
            evidence=self.db.execute('SELECT body FROM contribution_inbox WHERE match_id=?',(match,)).fetchone()
            if not start or not evidence:return False
            start=json.loads(start[0]);evidence=json.loads(evidence[0])
            rows=self.db.execute('SELECT player_id,world_id,digest,body FROM result_inbox WHERE match_id=? ORDER BY player_id',(match,)).fetchall()
            if {r[0] for r in rows}!=set(start['players']):return False
            if evidence['scope']!='development' or evidence['calculation']!={'total':0,'allocations':{p:0 for p in start['players']}}:raise ValueError('INVALID_DEVELOPMENT_CONTRIBUTION')
            for player,world,digest,body in rows:
                if world!='development-main':raise ValueError('FORMAL_SETTLEMENT_NOT_SUPPORTED')
                old=self.db.execute('SELECT digest FROM development_results WHERE match_id=? AND player_id=?',(match,player)).fetchone()
                if old:
                    if old[0]!=digest:raise ValueError('RESULT_DIGEST_CONFLICT')
                    continue
                preview=json.loads(body);victory=preview['outcome']=='victory'
                delta=preview['proposed_collection_coin_delta'];codex=preview['proposed_codex_unlocks']
                if not isinstance(delta,str) or not delta.isascii() or not delta.isdigit() or str(int(delta))!=delta or int(delta)>9007199254740991:raise ValueError('INVALID_REWARD')
                if not isinstance(codex,list) or any(not isinstance(c,str) or not c for c in codex):raise ValueError('INVALID_REWARD')
                if not victory and (delta!='0' or codex):raise ValueError('INVALID_REWARD')
                if preview['outcome'] not in ('victory','survived_unqualified','eliminated') or type(preview['score']) is not int or not 0<=preview['score']<=100:raise ValueError('INVALID_RESULT')
                unlocked=[]
                for entry in sorted(set(codex)):
                    if self.db.execute('INSERT OR IGNORE INTO development_codex VALUES(?,?,?)',(player,entry,match)).rowcount:unlocked.append(entry)
                balance=self.db.execute('SELECT balance FROM development_wallets WHERE player_id=?',(player,)).fetchone()
                amount=int(balance[0]) if balance else 0
                self.db.execute('INSERT INTO development_wallet_entries VALUES(?,?,?)',(match,player,delta))
                self.db.execute('INSERT INTO development_wallets VALUES(?,?) ON CONFLICT(player_id) DO UPDATE SET balance=excluded.balance',(player,str(amount+int(delta))))
                result={k:preview[k] for k in ('match_id','outcome','objective_completed','score','score_breakdown')}
                result.update(collection_coin_delta=delta,codex_unlocked=unlocked,world_contribution=0,digest=digest)
                self.db.execute('INSERT INTO development_scores VALUES(?,?,?)',(match,player,preview['score']))
                self.db.execute('INSERT INTO development_results VALUES(?,?,?,?)',(match,player,digest,encoded(result)))
                self.db.execute('INSERT INTO development_outbox VALUES(?,?,?)',(match,player,encoded({'type':'development.result_committed','result':result})))
            self.db.execute('INSERT OR IGNORE INTO development_contributions VALUES(?,?,0)',(match,'development-main'))
        return True

    def recover(self):
        for (match,) in self.db.execute('SELECT match_id FROM development_starts').fetchall():self.commit(match)

    def ensure_notifications(self):
        with self.db:self.db.execute('CREATE TABLE IF NOT EXISTS development_notification_reads (match_id TEXT NOT NULL, player_id TEXT NOT NULL, PRIMARY KEY(match_id,player_id))')

    def weekly_ranking(self,profiles,player,week=None,cursor=0,limit=20):
        """Read only development results. Row order preserves original commit ordering on rebuild."""
        tz=timezone(timedelta(hours=8));now=datetime.now(tz);today=now.date()
        current=(today-timedelta(days=today.weekday())).isoformat()
        try:
            day=datetime.strptime(week or current,'%Y-%m-%d').date()
            if day.weekday()!=0 or day.isoformat()!=(week or current):raise ValueError()
        except (TypeError,ValueError):raise ValueError('INVALID_WEEK')
        if type(cursor) is not int or type(limit) is not int or not 0<=cursor<100 or not 1<=limit<=100:raise ValueError('INVALID_ARGUMENT')
        start_ms=int(datetime.combine(day,datetime.min.time(),tz).timestamp()*1000);end_ms=start_ms+604800000
        by_player={};values={};achieved={}
        for sequence,match,p,body,started in self.db.execute('SELECT r.rowid,r.match_id,r.player_id,r.body,s.body FROM development_results r JOIN development_starts s ON s.match_id=r.match_id ORDER BY r.rowid'):
            stamp=json.loads(started)['started_ms'];result=json.loads(body)
            if not start_ms<=stamp<end_ms or p not in profiles:continue
            rows=by_player.setdefault(p,[]);rows.append((result['score'],int(result['outcome']=='victory'),result['score_breakdown']['public_task'],stamp,match))
            best=sorted(rows,key=lambda r:(-r[0],-r[1],-r[2],r[3],r[4]))[:10]
            score=tuple(sum(r[i] for r in best) for i in range(3))
            if values.get(p)!=score:achieved[p]=sequence
            values[p]=score
        entries=[]
        for p in sorted(values,key=lambda p:(-values[p][0],-values[p][1],-values[p][2],achieved[p],p)):
            profile=profiles[p];score=values[p]
            entries.append(dict(rank=len(entries)+1,player_id=p,display_name=profile['display_name'],avatar_summary={'base_avatar_id':profile.get('base_avatar_id',profile.get('appearance_id'))},total_score=score[0],victory_count=score[1],public_task_score=score[2]))
        end=min(cursor+limit,100)
        return dict(scope='development',week_key=day.isoformat(),current_week_key=current,score_rule_version='development-best10-v1',week_start_at=start_ms,week_end_at=end_ms,generated_at=int(time.time()*1000),updated_at=None,entries=entries[cursor:end],self=next((e for e in entries if e['player_id']==player),None),next_cursor=end if end<min(100,len(entries)) else None)

    def notifications(self,player,cursor=None):
        unread=self.db.execute('SELECT count(*) FROM development_outbox o LEFT JOIN development_notification_reads r ON o.match_id=r.match_id AND o.player_id=r.player_id WHERE o.player_id=? AND r.match_id IS NULL',(player,)).fetchone()[0]
        rows=self.db.execute('SELECT o.rowid,o.match_id,o.body,r.match_id FROM development_outbox o LEFT JOIN development_notification_reads r ON o.match_id=r.match_id AND o.player_id=r.player_id WHERE o.player_id=? AND (? IS NULL OR o.rowid<?) ORDER BY o.rowid DESC LIMIT 21',(player,cursor,cursor)).fetchall()
        items=[]
        for _,match,body,read in rows[:20]:
            result=json.loads(body)['result']
            items.append(dict(notification_id=match,type='development.result_committed',match_id=match,collection_coin_delta=result['collection_coin_delta'],score=result['score'],read=read is not None))
        return dict(scope='development',items=items,unread_count=unread,next_cursor=str(rows[19][0]) if len(rows)>20 else None)

    def read_notification(self,player,identity):
        with self.db:
            if not self.db.execute('SELECT 1 FROM development_outbox WHERE match_id=? AND player_id=?',(identity,player)).fetchone():return None
            self.db.execute('INSERT OR IGNORE INTO development_notification_reads VALUES(?,?)',(identity,player))
        return dict(notification_id=identity,read=True,unread_count=self.notifications(player)['unread_count'])

    def read(self,match,player):
        row=self.db.execute('SELECT body FROM development_results WHERE match_id=? AND player_id=?',(match,player)).fetchone()
        return json.loads(row[0]) if row else None

    def lobby_summary(self,player):
        balance=self.db.execute('SELECT balance FROM development_wallets WHERE player_id=?',(player,)).fetchone()
        amount=balance[0] if balance else '0'
        if not isinstance(amount,str) or not amount.isascii() or not amount.isdigit() or str(int(amount))!=amount:raise ValueError('INVALID_BALANCE')
        codex=[r[0] for r in self.db.execute('SELECT codex_id FROM development_codex WHERE player_id=? ORDER BY codex_id',(player,))]
        rows=self.db.execute('SELECT i.match_id,i.body,r.body FROM result_inbox i LEFT JOIN development_results r ON r.match_id=i.match_id AND r.player_id=i.player_id WHERE i.player_id=? AND i.world_id=? ORDER BY i.rowid DESC LIMIT 20',(player,'development-main')).fetchall()
        results=[]
        for match,preview,committed in rows:
            value=json.loads(committed or preview)
            results.append(dict(match_id=match,state='committed' if committed else 'pending',outcome=value['outcome'],score=value['score'],collection_coin_delta=value['collection_coin_delta'] if committed else '0'))
        return dict(available=True,scope='development',balance=amount,codex_ids=codex,results=results)
