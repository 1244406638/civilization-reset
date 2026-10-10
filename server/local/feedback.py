"""FD24 feedback; tools/protocols/feedback-v1.md."""
import json
import re
import uuid

CATEGORIES = ('login', 'performance', 'match', 'non_payment', 'content', 'other')
SECRET = re.compile(r'(?i)(bearer\s+|(?:access_token|refresh_token|authorization)\s*["\x27]?\s*[:=])')

class FeedbackConflict(Exception):
    pass

def text_ok(value, limit):
    return isinstance(value, str) and 1 <= len(value) <= limit and bool(value.strip()) and not any(0xD800 <= ord(c) <= 0xDFFF or ord(c) < 32 and c not in '\n\r\t' for c in value)

def validate(data):
    if not isinstance(data, dict) or set(data) != {'category','text','match_id','error_id','client_build','device_summary'}:
        raise ValueError('fields')
    if data['category'] not in CATEGORIES or not text_ok(data['text'],500):
        raise ValueError('text')
    for name in ('match_id','error_id'):
        if data[name] is not None and (not isinstance(data[name],str) or not re.fullmatch(r'[A-Za-z0-9_-]{1,128}',data[name])):
            raise ValueError('context')
    if type(data['client_build']) is not int or not 1 <= data['client_build'] <= 2147483647:
        raise ValueError('build')
    device=data['device_summary']
    if not isinstance(device,dict) or set(device)!={'platform','os'} or not all(text_ok(v,128) for v in device.values()):
        raise ValueError('device')
    body=json.dumps(data,ensure_ascii=False,sort_keys=True,separators=(',',':'))
    if any(SECRET.search(v) for v in [data['text'],*device.values()]):raise ValueError('credentials')
    return body

class FeedbackStore:
    def __init__(self,db):
        self.db=db
        with db:db.execute('CREATE TABLE IF NOT EXISTS feedback (account_id TEXT NOT NULL, operation_id TEXT NOT NULL, feedback_id TEXT NOT NULL UNIQUE, body TEXT NOT NULL, PRIMARY KEY(account_id,operation_id))')
    def submit(self,account,key,data):
        if not isinstance(key,str) or not re.fullmatch('[a-f0-9]{32}',key):raise ValueError('key')
        body=validate(data)
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            old=self.db.execute('SELECT feedback_id,body FROM feedback WHERE account_id=? AND operation_id=?',(account,key)).fetchone()
            if old:
                if old[1]!=body:raise FeedbackConflict()
                identity=old[0]
            else:
                identity=uuid.uuid4().hex
                self.db.execute('INSERT INTO feedback VALUES(?,?,?,?)',(account,key,identity,body))
        return {'feedback_id':identity,'status':'received','scope':'development'}
