"""Durable authoritative result handoff, not a reward commit or wallet ledger."""
import hashlib
import json
import re


class ResultInbox:
    def __init__(self, db):
        self.db = db
        with db:
            db.execute('CREATE TABLE IF NOT EXISTS result_inbox (match_id TEXT NOT NULL, player_id TEXT NOT NULL, world_id TEXT NOT NULL, digest TEXT NOT NULL, body TEXT NOT NULL, PRIMARY KEY(match_id,player_id))')
            db.execute('CREATE TABLE IF NOT EXISTS contribution_inbox (match_id TEXT PRIMARY KEY, digest TEXT NOT NULL, body TEXT NOT NULL)')
            db.execute('CREATE TABLE IF NOT EXISTS result_inbox_conflicts (match_id TEXT NOT NULL, player_id TEXT NOT NULL, original_digest TEXT NOT NULL, incoming_digest TEXT NOT NULL, PRIMARY KEY(match_id,player_id,incoming_digest))')

    def receive(self, event):
        if set(event) not in ({'event', 'match_id', 'world_id', 'previews'}, {'event', 'match_id', 'world_id', 'previews', 'contribution'}) or event['event'] != 'results.frozen' or event['world_id'] != 'development-main':
            raise ValueError('INVALID_RESULT_HANDOFF')
        match = event['match_id']
        if not isinstance(match, str) or not re.fullmatch(r'[a-f0-9-]{36}', match):
            raise ValueError('INVALID_RESULT_HANDOFF')
        previews = event['previews']
        if not isinstance(previews, list) or not 1 <= len(previews) <= 50:
            raise ValueError('INVALID_RESULT_HANDOFF')
        rows, players = [], set()
        fields = ('match_id', 'actor_id', 'outcome', 'objective_completed', 'score', 'score_breakdown', 'proposed_collection_coin_delta', 'proposed_codex_unlocks', 'frozen_tick')
        for preview in previews:
            if not isinstance(preview, dict) or set(preview) != set(fields) | {'digest'}:
                raise ValueError('INVALID_RESULT_HANDOFF')
            player = preview['actor_id']
            if not isinstance(player, str) or player in players or preview['match_id'] != match:
                raise ValueError('INVALID_RESULT_HANDOFF')
            players.add(player)
            if not self.db.execute('SELECT 1 FROM world_profiles WHERE player_id=? AND world_id=?', (player, event['world_id'])).fetchone():
                raise ValueError('RESULT_PROFILE_NOT_FOUND')
            body = json.dumps({k: preview[k] for k in fields}, ensure_ascii=False, separators=(',', ':'), allow_nan=False)
            digest = hashlib.sha256(body.encode('utf-8')).hexdigest()
            if digest != preview['digest'] or preview['frozen_tick'] != 6000:
                raise ValueError('INVALID_RESULT_DIGEST')
            rows.append((match, player, event['world_id'], digest, json.dumps(preview, ensure_ascii=False, separators=(',', ':'))))
        contribution=event.get('contribution');contribution_body=None
        if contribution is not None:
            if not isinstance(contribution,dict) or set(contribution)!={'scope','facts','calculation'} or contribution['scope']!='development':raise ValueError('INVALID_CONTRIBUTION_HANDOFF')
            facts=contribution['facts'];calculation=contribution['calculation']
            if not isinstance(facts,list) or len(facts)!=len(players) or {f['actor_id'] for f in facts}!=players:raise ValueError('INVALID_CONTRIBUTION_ROSTER')
            if calculation!={'total':0,'allocations':{p:0 for p in players}}:raise ValueError('DEVELOPMENT_CONTRIBUTION_FORBIDDEN')
            contribution_body=json.dumps(contribution,ensure_ascii=False,sort_keys=True,separators=(',',':'),allow_nan=False)
            contribution_digest=hashlib.sha256(contribution_body.encode()).hexdigest()
        # Compare and insert under the same write transaction, including multi-process writers.
        conflicts = []
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            for match, player, world, digest, body in rows:
                old = self.db.execute('SELECT digest FROM result_inbox WHERE match_id=? AND player_id=?', (match, player)).fetchone()
                if old and old[0] != digest:
                    conflicts.append((match, player, old[0], digest))
            if contribution_body:
                old=self.db.execute('SELECT digest FROM contribution_inbox WHERE match_id=?',(match,)).fetchone()
                if old and old[0]!=contribution_digest:conflicts.append((match,'@contribution',old[0],contribution_digest))
            if conflicts:
                self.db.executemany('INSERT OR IGNORE INTO result_inbox_conflicts VALUES(?,?,?,?)', conflicts)
            else:
                self.db.executemany('INSERT OR IGNORE INTO result_inbox VALUES(?,?,?,?,?)', rows)
                if contribution_body:self.db.execute('INSERT OR IGNORE INTO contribution_inbox VALUES(?,?,?)',(match,contribution_digest,contribution_body))
        if conflicts:
            raise ValueError('RESULT_DIGEST_CONFLICT')

    def read(self, match, player):
        row = self.db.execute('SELECT body FROM result_inbox WHERE match_id=? AND player_id=?', (match, player)).fetchone()
        if not row:
            return None
        return {'state': 'pending', 'phase': 'awaiting_transaction', 'next_poll_after_ms': 1000,
                'preview': json.loads(row[0]), 'durable': True}
