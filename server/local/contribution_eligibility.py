"""Internal start-time reservation only. No public API or formal-world start hook yet."""
from datetime import datetime, timedelta, timezone
from rules_generated import DailyContributionLimit


class ContributionEligibility:
    def __init__(self, db):
        self.db = db
        with db:
            db.execute('CREATE TABLE IF NOT EXISTS contribution_eligibility (match_id TEXT NOT NULL, account_id TEXT NOT NULL, world_id TEXT NOT NULL, day TEXT NOT NULL, started_ms INTEGER NOT NULL, eligible INTEGER NOT NULL, PRIMARY KEY(match_id,account_id))')

    def reserve(self, match, world, accounts, started_ms, *, formal, started, loaded):
        if started is not True or loaded is not True or type(started_ms) is not int or started_ms < 0:
            raise ValueError('FORMAL_START_REQUIRED')
        if not isinstance(match,str) or not match or not isinstance(world,str) or not world or not accounts or len(set(accounts)) != len(accounts) or any(not isinstance(a,str) or not a for a in accounts):
            raise ValueError('INVALID_START_ROSTER')
        if type(formal) is not bool:
            raise ValueError('INVALID_WORLD_MODE')
        if formal and world=='development-main':raise ValueError('INVALID_WORLD_MODE')
        if not formal:
            return {account:False for account in accounts}
        day=datetime.fromtimestamp(started_ms/1000,timezone(timedelta(hours=8))).date().isoformat()
        result={}
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            old_accounts={row[0] for row in self.db.execute('SELECT account_id FROM contribution_eligibility WHERE match_id=?',(match,))}
            if old_accounts and old_accounts != set(accounts):raise ValueError('START_RESERVATION_CONFLICT')
            for account in accounts:
                old=self.db.execute('SELECT world_id,day,started_ms,eligible FROM contribution_eligibility WHERE match_id=? AND account_id=?',(match,account)).fetchone()
                if old:
                    if old[:3] != (world,day,started_ms):raise ValueError('START_RESERVATION_CONFLICT')
                    result[account]=bool(old[3]);continue
                count=self.db.execute('SELECT count(*) FROM contribution_eligibility WHERE account_id=? AND day=? AND eligible=1',(account,day)).fetchone()[0]
                eligible=count<DailyContributionLimit
                self.db.execute('INSERT INTO contribution_eligibility VALUES(?,?,?,?,?,?)',(match,account,world,day,started_ms,int(eligible)))
                result[account]=eligible
        return result
