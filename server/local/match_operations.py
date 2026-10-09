"""Durable development join receipts; room grants are never persisted."""
import hashlib
import json
import re
from room_bridge import RoomError

class MatchOperations:
    def __init__(self, db):
        self.db=db
        db.execute("CREATE TABLE IF NOT EXISTS match_operations (player TEXT NOT NULL, operation TEXT NOT NULL, navigation TEXT NOT NULL, business TEXT NOT NULL, instance TEXT NOT NULL, request TEXT NOT NULL, state TEXT NOT NULL, ticket TEXT, code TEXT, PRIMARY KEY(player,operation), UNIQUE(player,navigation))")
        db.commit()

    @staticmethod
    def valid_id(value):
        return isinstance(value,str) and re.fullmatch('[a-f0-9]{32}',value) is not None

    def begin(self, player, payload, bridge, request):
        operation=payload['operation_id'];navigation=payload['source_navigation_id']
        business=json.dumps(dict(payload,world_id=request['pool']['worldId']),sort_keys=True,separators=(',',':'))
        # operation ID is part of equality; scope is the authenticated player.
        row=self.db.execute('SELECT business FROM match_operations WHERE player=? AND operation=?',(player,operation)).fetchone()
        if row:
            if row[0]!=business:raise ValueError('OPERATION_CONFLICT')
        else:
            if self.db.execute('SELECT 1 FROM match_operations WHERE player=? AND navigation=?',(player,navigation)).fetchone():raise ValueError('NAVIGATION_CONSUMED')
            with self.db:
                self.db.execute('INSERT INTO match_operations VALUES (?,?,?,?,?,?,?,NULL,NULL)',(player,operation,navigation,business,bridge.instance_id,json.dumps(request),'pending'))
        return self.read(player,operation,bridge)

    def read(self,player,operation,bridge):
        row=self.db.execute('SELECT business,instance,request,state,ticket,code FROM match_operations WHERE player=? AND operation=?',(player,operation)).fetchone()
        if not row:return dict(operation_id=operation,state='not_received',code=None,ticket=None,retry_after_ms=2000)
        business,instance,request,state,ticket,code=row
        if state=='pending':
            if instance!=bridge.instance_id:
                state='rejected';code='MATCH_OPERATION_INTERRUPTED'
            else:
                try:
                    result=bridge.call('operation_read',player=player,operation=operation)
                    if result['state']=='not_received':
                        result=bridge.call('create_operation',player=player,operation=operation,business_hash=hashlib.sha256(business.encode()).hexdigest(),**json.loads(request))
                    state=result['state'];ticket=result.get('ticket_id');code=result.get('code')
                except RoomError as error:
                    if str(error)!='MATCH_SERVICE_UNAVAILABLE':raise
                    state='pending'
            if state!='pending':
                with self.db:self.db.execute('UPDATE match_operations SET state=?,ticket=?,code=? WHERE player=? AND operation=?',(state,ticket,code,player,operation))
        value=None
        if state=='committed':
            try:value=bridge.call('read',player=player,ticket=ticket)
            except RoomError as error:
                if str(error)=='TICKET_NOT_FOUND':value=dict(ticket_id=ticket,status='expired')
                else:raise
        return dict(operation_id=operation,state=state,code=code,ticket=value,retry_after_ms=2000)
