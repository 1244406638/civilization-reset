"""Loopback-only development API. No third-party dependencies or production login."""
from account_notifications import AccountNotifications
from desktop_accounts import DesktopAccounts, AccountError
from account_deletion import AccountDeletion
from wishes import Wishes
from codex_stories import CodexStories
from match_operations import MatchOperations
from wechat_auth import public_policies as wechat_public_policies, configuration as wechat_configuration, exchange as wechat_exchange, AuthError as WechatAuthError
import json
import secrets
import socket
import time
import unicodedata
import os
import math
import hashlib
import ipaddress
import sqlite3
import copy
import re
from pathlib import Path
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from threading import RLock
from urllib.parse import urlsplit, parse_qs
from datetime import datetime, timezone
from room_bridge import configured_bridge, RoomError
from result_inbox import ResultInbox
from contribution_eligibility import ContributionEligibility
from development_settlement import DevelopmentSettlement
from formal_world import FormalWorldStore
from cosmetics import Cosmetics
from announcements import Announcements
from profile_settings import ProfileSettings, VersionConflict
from feedback import FeedbackStore, FeedbackConflict
from map_summary_generated import MAP_SUMMARY
from codex_catalog_generated import CATALOG
from tutorial_geometry_generated import COLLIDERS as OBSTACLES, walkable
import socket
import select

class NicknameRulesUnavailable(Exception):pass

def nickname_allowed(name):
    filename=os.environ.get('CR_NICKNAME_RULES')
    if not filename:return True
    try:
        path=Path(filename)
        if path.is_symlink() or path.stat().st_size>1024*1024:raise ValueError()
        rules=json.loads(path.read_text(encoding='utf-8'))
        if not isinstance(rules,dict) or set(rules)!={'version','blocked_exact','blocked_contains'} or not isinstance(rules['version'],str) or not re.fullmatch(r'[A-Za-z0-9_.-]{1,128}',rules['version']):raise ValueError()
        normalized=unicodedata.normalize('NFKC',name).strip().casefold()
        matches=False
        for key in ('blocked_exact','blocked_contains'):
            values=rules[key]
            if not isinstance(values,list) or len(values)>10000:raise ValueError()
            for value in values:
                if not isinstance(value,str) or not 1<=len(value)<=64:raise ValueError()
                value=unicodedata.normalize('NFKC',value).strip().casefold()
                if not value:raise ValueError()
                matches=matches or (normalized==value if key=='blocked_exact' else value in normalized)
        return not matches
    except (OSError,ValueError,TypeError,KeyError,UnicodeError):raise NicknameRulesUnavailable() from None

def server_catalog():
    value={'status':'normal','min_client_build':1,'recommended':True}
    path=os.environ.get('CR_SERVER_CONFIG')
    if path:
        with open(path,encoding='utf-8') as f:custom=json.load(f)
        if not isinstance(custom,dict) or set(custom)-set(value):raise ValueError('Invalid catalog')
        value.update(custom)
    if value['status'] not in ('normal','busy','full','maintenance','coming_soon') or type(value['min_client_build']) is not int or not 1<=value['min_client_build']<=2147483647 or type(value['recommended']) is not bool:raise ValueError('Invalid catalog')
    if bootstrap_config()['maintenance']['enabled']:value['status']='maintenance'
    return {**value,'server_id':'local-1','world_id':'development-main','name':'开发联调服','region':'development'}

def bootstrap_config():
    """Read public development configuration; malformed config fails closed."""
    value={'maintenance':{'enabled':False,'message':'','estimated_end_at':''},
           'min_client_build':1,'recommended_client_build':1,
           'manifest_version':'local-bundled-v1','bundled_resources_allowed':True}
    path=os.environ.get('CR_BOOTSTRAP_CONFIG')
    if path:
        with open(path,encoding='utf-8') as source:
            raw=source.read(16385)
        if len(raw)>16384:raise ValueError('Bootstrap config too large')
        custom=json.loads(raw)
        if not isinstance(custom,dict) or set(custom)-set(value):raise ValueError('Invalid bootstrap config')
        value.update(custom)
    maintenance=value['maintenance']
    if not isinstance(maintenance,dict) or set(maintenance)!={'enabled','message','estimated_end_at'}:raise ValueError('Invalid maintenance')
    if type(maintenance['enabled']) is not bool or any(not isinstance(maintenance[k],str) or len(maintenance[k])>1024 for k in ('message','estimated_end_at')):raise ValueError('Invalid maintenance values')
    if maintenance['estimated_end_at']:
        stamp=datetime.fromisoformat(maintenance['estimated_end_at'].replace('Z','+00:00'))
        if stamp.utcoffset()!=timezone.utc.utcoffset(stamp):raise ValueError('UTC required')
    if any(type(value[k]) is not int or not 1<=value[k]<=2147483647 for k in ('min_client_build','recommended_client_build')):raise ValueError('Invalid build')
    if value['recommended_client_build']<value['min_client_build']:raise ValueError('Invalid recommended build')
    if not isinstance(value['manifest_version'],str) or not 1<=len(value['manifest_version'])<=128 or type(value['bundled_resources_allowed']) is not bool:raise ValueError('Invalid manifest')
    return value

def ranking_preview(value,role_id):
    if not isinstance(value,dict) or value.get('scope')!='global':return None
    if any(not isinstance(value.get(k),str) or not 1<=len(value[k])<=128 for k in ('rank_board_id','season_id','as_of')):return None
    if type(value.get('revision')) is not int or not 0<=value['revision']<=9007199254740991:return None
    rows=value.get('rows')
    if not isinstance(rows,list) or len(rows)>10000:return None
    ids=set();previous=0;own=None;top=[]
    for row in rows:
        if not isinstance(row,dict):return None
        if any(not isinstance(row.get(k),str) or not 1<=len(row[k])<=64 for k in ('role_id','name')):return None
        if row['role_id'] in ids:return None
        ids.add(row['role_id'])
        if type(row.get('rank')) is not int or not previous<=row['rank']<=9007199254740991 or row['rank']<1:return None
        if type(row.get('score')) is not int or not 0<=row['score']<=9007199254740991:return None
        previous=row['rank'];clean={k:row[k] for k in ('role_id','name','rank','score')}
        if len(top)<3:top.append(clean)
        if row['role_id']==role_id:own=clean
    return {**{k:value[k] for k in ('rank_board_id','season_id','scope','revision','as_of')},'rows':top,'self':own}

def valid_campaign(value):
    if not isinstance(value,dict):return False
    for key in ('campaign_id','next_zone_name','as_of'):
        if not isinstance(value.get(key),str) or not 1<=len(value[key])<=128:return False
    if value.get('scope')!='global':return False
    for key in ('revision','current','target'):
        if type(value.get(key)) is not int or not 0<=value[key]<=9007199254740991:return False
    if value['target']<=0 or value.get('release_state') not in ('locked','collecting','preparing','published'):return False
    if value['release_state'] in ('preparing','published') and value['current']<value['target']:return False
    if value['release_state']=='published' and (type(value.get('published_revision')) is not int or not 1<=value['published_revision']<=9007199254740991):return False
    stages=value.get('stages')
    if not isinstance(stages,list) or not 1<=len(stages)<=4:return False
    ids=set()
    for stage in stages:
        if not isinstance(stage,dict):return False
        if any(not isinstance(stage.get(k),str) or not 1<=len(stage[k])<=64 for k in ('zone_id','title')):return False
        if stage['zone_id'] in ids:return False
        ids.add(stage['zone_id'])
        if stage.get('state') not in ('locked','collecting','preparing','published') or stage.get('category') not in ('fiction','myth','history'):return False
    return True

class TutorialSimulation:
    """Development world geometry. Every gameplay fact is computed here, never accepted from UI."""
    MOVE_SPEED=260
    WARNING_SECONDS=15
    STONE_SECONDS=2
    SURVIVAL_SECONDS=60
    OBSTACLES=OBSTACLES
    def __init__(self, role, now, replay=False):
        self.runtime_id=secrets.token_hex(16)
        self.replay=replay
        self.learned=[] if replay else list(role.get('learned_steps',[]))
        self.step=1 if replay else role.get('training_step',1)
        if self.step not in range(1,7):raise ValueError('CHECKPOINT_UNKNOWN')
        self.seq=0;self.previous_payload=None;self.previous_reply=None
        self.input_ack=0;self.input_credit=0.;self.budget_last=now
        self.complete=False;self.paused=True;self.last=now;self.simulation_time=0
        self.reset()

    def reset(self):
        self.alive=True;self.health=3;self.identity='defender';self.phase='active';self.timer=0
        self.x,self.y=400.,700.;self.enemy_x,self.enemy_y=1000.,800.
        self.target_x,self.target_y=(750.,700.) if self.step==1 else (1250.,700.)
        self.task_count=1 if self.step>=3 else 0
        self.bot_health=3;self.loot=False;self.health_pack=False
        if self.step==3:self.phase='warning';self.timer=self.WARNING_SECONDS
        if self.step==4:self.phase='attack';self.identity='attacker';self.x=800.;self.y=800.
        if self.step==5:self.target_x,self.target_y=1750.,700.;self.enemy_x,self.enemy_y=1250.,700.
        if self.step==6:self.timer=float(self.SURVIVAL_SECONDS);self.enemy_x,self.enemy_y=1650.,700.

    def walk(self,x,y):
        return walkable(x,y)

    def advance(self):
        if self.step not in self.learned:self.learned.append(self.step)
        if self.step==6:self.complete=True;self.paused=True;return
        self.step+=1;self.reset()

    def tick(self,now,command,x=0,y=0):
        gap=max(0,now-self.last);self.last=now
        if command=='pause':self.paused=True;return
        if command=='resume':self.paused=False;return
        if command=='retry':
            if not self.alive:self.reset();self.paused=True
            return
        if gap>1:self.paused=True;return
        if self.paused or not self.alive or self.complete:return
        dt=min(gap,.25);self.simulation_time+=dt
        length=max(1,math.hypot(x,y));x/=length;y/=length
        if self.phase!='stone':
            nx=self.x+x*self.MOVE_SPEED*dt;ny=self.y+y*self.MOVE_SPEED*dt
            if self.walk(nx,self.y):self.x=nx
            if self.walk(self.x,ny):self.y=ny
        if self.step==1 and math.hypot(self.x-self.target_x,self.y-self.target_y)<=60:self.advance()
        elif self.step==2 and command=='interact' and math.hypot(self.x-self.target_x,self.y-self.target_y)<=110:
            self.task_count=1;self.advance()
        elif self.step==3:
            self.timer=max(0,self.timer-dt)
            if self.timer==0:self.advance()
        elif self.step==4:
            distance=math.hypot(self.x-self.enemy_x,self.y-self.enemy_y)
            if self.phase=='attack' and command=='attack' and distance<=110:
                self.bot_health-=1;self.phase='reverse_warning';self.timer=self.WARNING_SECONDS;self.loot=True;self.health_pack=True
            elif self.phase=='reverse_warning':
                self.timer=max(0,self.timer-dt)
                if self.timer==0:self.identity='defender';self.phase='receive_hit'
            elif self.phase=='receive_hit':
                scale=min(1,300*dt/max(.001,distance));self.enemy_x+=(self.x-self.enemy_x)*scale;self.enemy_y+=(self.y-self.enemy_y)*scale
                if math.hypot(self.x-self.enemy_x,self.y-self.enemy_y)<=55:self.health=2;self.phase='stone';self.timer=self.STONE_SECONDS;self.loot=True;self.health_pack=True
            elif self.phase=='stone':
                self.timer=max(0,self.timer-dt)
                if self.timer==0:self.advance()
        elif self.step>=5 and getattr(self,'danger_version',0)==1:
            self.directional_danger(dt)
            if self.alive:
                if self.step==5 and math.hypot(self.x-self.target_x,self.y-self.target_y)<=60:self.advance()
                elif self.step==6:
                    self.timer=max(0,self.timer-dt)
                    if self.timer==0 and self.task_count==1:self.advance()
        elif self.step==5:
            self.enemy_y=700+210*math.sin(self.simulation_time*.7)
            if math.hypot(self.x-self.enemy_x,self.y-self.enemy_y)<=95:self.alive=False;self.health=0;self.paused=True
            elif math.hypot(self.x-self.target_x,self.y-self.target_y)<=60:self.advance()
        elif self.step==6:
            distance=math.hypot(self.x-self.enemy_x,self.y-self.enemy_y);scale=min(1,110*dt/max(.001,distance))
            nx=self.enemy_x+(self.x-self.enemy_x)*scale;ny=self.enemy_y+(self.y-self.enemy_y)*scale
            if self.walk(nx,self.enemy_y):self.enemy_x=nx
            if self.walk(self.enemy_x,ny):self.enemy_y=ny
            if math.hypot(self.x-self.enemy_x,self.y-self.enemy_y)<=55:self.alive=False;self.health=0;self.paused=True
            else:
                self.timer=max(0,self.timer-dt)
                if self.timer==0 and self.task_count==1:self.advance()

    def fixed_action(self,now,command,frames):
        gap=max(0,now-self.budget_last);self.budget_last=now
        if command in ('pause','resume','retry'):
            self.input_credit=0.;self.tick(self.last,command);return
        if gap>1:
            self.input_credit=0.;self.paused=True;return
        if self.paused or not self.alive or self.complete:return
        step_time=1/60
        self.input_credit=min(.5,self.input_credit+gap)
        count=min(len(frames),int((self.input_credit+1e-9)/step_time))
        for index,frame in enumerate(frames[:count]):
            old_step=self.step
            self.tick(self.last+step_time,command if index==count-1 else 'move',frame['x'],frame['y'])
            self.input_ack=frame['seq'];self.input_credit=max(0,self.input_credit-step_time)
            if self.step!=old_step or self.paused or not self.alive or self.complete:
                self.input_ack=frames[-1]['seq'];self.input_credit=0.;break
        if count==0 and command in ('attack','interact'):
            self.tick(self.last,command)

    def snapshot(self,revision):
        return {**{k:getattr(self,k) for k in ('runtime_id','step','phase','x','y','enemy_x','enemy_y','target_x','target_y','health','identity','alive','task_count','timer','paused','complete','bot_health','loot','health_pack','seq','input_ack')},'motion_version':2,'learned_steps':list(self.learned),'progress_revision':revision,'tutorial_version':'1.0'}

class GroupTutorial(TutorialSimulation):
    rules_version='fd07-v1'
    danger_version=0
    @classmethod
    def config(cls):
        return {'rules_version':cls.rules_version,'motion_version':2,'stage_ids':['G01','G02','G03'],'move_speed':cls.MOVE_SPEED,'identity_warning_seconds':cls.WARNING_SECONDS,'stone_seconds':cls.STONE_SECONDS,'survival_seconds':cls.SURVIVAL_SECONDS}
    def __init__(self,role,now,replay=False):
        record=role.get('fd07_tutorial')
        if record and (not isinstance(record,dict) or record.get('tutorial_version')!='fd07-v1' or record.get('stage_id') not in ('G01','G02','G03') or record.get('status') not in ('not_started','in_progress','completed','skipped') or type(record.get('revision')) is not int or record['revision']<0):raise ValueError('CHECKPOINT_UNKNOWN')
        replay=replay or bool(record and record['status'] in ('completed','skipped'))
        stage='G01' if replay or not record else record['stage_id']
        step={'G01':1,'G02':3,'G03':6}[stage]
        self.map_opened=False;self.submitted=False;self.record_revision=record['revision'] if record else 0
        super().__init__({'training_step':step,'learned_steps':list(range(1,step))},now,replay)
    @property
    def stage_id(self):return 'G01' if self.step<=2 else 'G02' if self.step<=5 else 'G03'
    def reset(self):
        super().reset()
        self.danger_phase='idle';self.danger_timer=0.;self.danger_aim_x=-1.;self.danger_aim_y=0.
        if self.step==6:
            self.task_count=0;self.submitted=False;self.phase='collect';self.target_x,self.target_y=750.,700.
    def advance(self):
        if self.step==1 and not self.map_opened:return
        if self.step==4 and self.phase=='stone':
            self.phase='heal';self.timer=0;self.target_x,self.target_y=self.enemy_x-55,self.enemy_y;return
        super().advance()
    def tick(self,now,command,x=0,y=0):
        old_step=self.step;old_phase=self.phase
        if command=='map' and not self.paused and self.alive:
            self.map_opened=True;self.paused=True;self.input_credit=0.;self.budget_last=now;return
        if self.step==6 and not self.submitted:self.timer=float(self.SURVIVAL_SECONDS)
        super().tick(now,command,x,y)
        if self.paused or not self.alive or self.complete or self.step!=old_step:return
        if self.step==4 and old_phase=='heal' and command=='interact' and math.hypot(self.x-self.target_x,self.y-self.target_y)<=110:
            self.health=3;self.health_pack=False;self.advance()
        if self.step==6 and command=='interact' and math.hypot(self.x-self.target_x,self.y-self.target_y)<=110:
            if self.phase=='collect':self.task_count=1;self.phase='submit';self.target_x,self.target_y=1250.,700.
            elif self.phase=='submit':self.submitted=True;self.phase='survive';self.timer=float(self.SURVIVAL_SECONDS)
    def fixed_action(self,now,command,frames):
        # Map is a UI intent; it need not wait for a movement frame budget.
        if command=='map' and not self.paused and self.alive:
            self.map_opened=True;self.paused=True;self.input_credit=0.;self.budget_last=now;return
        super().fixed_action(now,command,frames)
    def snapshot(self,revision):
        return {**super().snapshot(revision),'rules_version':self.rules_version,'stage_id':self.stage_id,'map_opened':self.map_opened,'submitted':self.submitted,'training_config':self.config(),
                'danger_version':self.danger_version,'danger_phase':self.danger_phase,'danger_timer':self.danger_timer,
                'danger_aim_x':self.danger_aim_x,'danger_aim_y':self.danger_aim_y,'danger_radius':95 if self.step==5 else 55,'danger_degrees':100}

    def danger_line_clear(self):
        # Segment vs physical obstacle rectangles; do not use actor-radius inflation for sight.
        dx,dy=self.x-self.enemy_x,self.y-self.enemy_y
        for left,top,width,height in self.OBSTACLES:
            lo,hi=0.,1.
            for origin,delta,minimum,maximum in ((self.enemy_x,dx,left,left+width),(self.enemy_y,dy,top,top+height)):
                if abs(delta)<1e-9:
                    if origin<minimum or origin>maximum:lo,hi=1.,0.;break
                else:
                    a,b=(minimum-origin)/delta,(maximum-origin)/delta
                    lo=max(lo,min(a,b));hi=min(hi,max(a,b))
            if lo<=hi:return False
        return True

    def directional_danger(self,dt):
        radius=95 if self.step==5 else 55
        if self.danger_phase!='idle':
            self.danger_timer=max(0.,self.danger_timer-dt)
            if self.danger_timer>1e-8:return
            if self.danger_phase=='telegraph':
                dx,dy=self.x-self.enemy_x,self.y-self.enemy_y;distance=math.hypot(dx,dy)
                if distance<=radius and (distance<1e-9 or (dx*self.danger_aim_x+dy*self.danger_aim_y)/distance>=math.cos(math.radians(50))) and self.danger_line_clear():
                    self.alive=False;self.health=0;self.paused=True
                self.danger_phase='recover';self.danger_timer=1.2
            else:self.danger_phase='idle'
            return
        if self.step==5:
            desired=700+210*math.sin(self.simulation_time*.7)
            # Resume patrol without jumping to the path's advanced phase after windup.
            self.enemy_y+=max(-147*dt,min(147*dt,desired-self.enemy_y))
        else:
            distance=math.hypot(self.x-self.enemy_x,self.y-self.enemy_y);scale=min(1,110*dt/max(.001,distance))
            nx=self.enemy_x+(self.x-self.enemy_x)*scale;ny=self.enemy_y+(self.y-self.enemy_y)*scale
            if self.walk(nx,self.enemy_y):self.enemy_x=nx
            if self.walk(self.enemy_x,ny):self.enemy_y=ny
        dx,dy=self.x-self.enemy_x,self.y-self.enemy_y;distance=math.hypot(dx,dy)
        if distance>1e-9:self.danger_aim_x=dx/distance;self.danger_aim_y=dy/distance
        if distance<=radius and self.danger_line_clear():
            if distance>1e-9:self.danger_aim_x=dx/distance;self.danger_aim_y=dy/distance
            self.danger_phase='telegraph';self.danger_timer=.8

def routing_tutorial(role):
    record=role.get('fd07_tutorial')
    # A newly persisted, unstarted record must not reinterpret legacy completed saves.
    return None if isinstance(record,dict) and record.get('status')=='not_started' and record.get('revision')==0 and role.get('onboarding_checkpoint') else record

def tutorial_complete(role):
    record=routing_tutorial(role)
    return record.get('status') in ('completed','skipped') if isinstance(record,dict) else role.get('onboarding_state')=='completed'

class LocalServer(ThreadingHTTPServer):
    def __init__(self, address=('127.0.0.1', 8787), state_path=None):
        super().__init__(address, Handler)
        self.sessions = {}
        self.roles = {}
        self.profiles = {}
        self.leases = {}
        self.mutations = {}
        self.accounts={}
        self.auth_sessions={}
        self.access_sessions={}
        self.refresh_sessions={}
        self.current_sessions={}
        self.agreements={}
        self.server_selections={}
        self.auth_clock=time.time
        desktop_path=os.environ.get('CR_DESKTOP_ACCOUNTS_DB')
        self.desktop_accounts=DesktopAccounts(desktop_path,open_registration=os.environ.get("CR_DESKTOP_OPEN_REGISTRATION")=="1") if desktop_path else None
        self.runtimes={}
        self.clock=time.monotonic
        self.db=sqlite3.connect(state_path or ':memory:',check_same_thread=False)
        self.db.execute('CREATE TABLE IF NOT EXISTS state (id INTEGER PRIMARY KEY, body TEXT NOT NULL)')
        row=self.db.execute('SELECT body FROM state WHERE id=1').fetchone()
        if row:
            saved=json.loads(row[0]);self.roles={tuple(k):v for k,v in saved['roles']};self.mutations={tuple(k):v for k,v in saved['mutations']}
            self.agreements=saved.get('agreements',{})
            self.server_selections=saved.get('server_selections',{})
        self.lock = RLock()
        self.room_bridge=None
        try:
            self.profiles={(account,world):json.loads(body) for account,world,body in self.db.execute('SELECT account_id,world_id,body FROM world_profiles')} if self.db.execute("SELECT name FROM sqlite_master WHERE type='table' AND name='world_profiles'").fetchone() else {}
            self.persist()
            self.result_inbox=ResultInbox(self.db)
            self.contribution_eligibility=ContributionEligibility(self.db)
            self.development_settlement=DevelopmentSettlement(self.db)
            formal_path=os.environ.get('CR_FORMAL_SERVER_CONFIG')
            formal_servers=json.loads(Path(formal_path).read_text(encoding='utf-8')) if formal_path else {}
            self.formal_world=FormalWorldStore(self.db,formal_servers)
            self.codex_stories=CodexStories(self.db,json.loads(os.environ.get('CR_CODEX_PUBLISHED_VERSIONS','[]')))
            cosmetic_path=os.environ.get("CR_COSMETIC_CATALOG")
            self.cosmetics=Cosmetics(self.db,json.loads(Path(cosmetic_path).read_text(encoding="utf-8")) if cosmetic_path else None)
            era_path=os.environ.get('CR_WORLD_ERA_CONFIG')
            if era_path:
                for world,config in json.loads(Path(era_path).read_text(encoding='utf-8')).items():self.formal_world.configure_eras(world,config)
            self.room_owner=hashlib.sha256((socket.gethostname()+'|'+str(Path(state_path).resolve()) if state_path else secrets.token_hex(16)).encode()).hexdigest()
            self.db.execute('CREATE TABLE IF NOT EXISTS owned_room_matches(match TEXT PRIMARY KEY, owner TEXT NOT NULL)')
            self.db.commit()
            self.recover_owned_rooms()
            self.announcements=Announcements(self.db)
            self.profile_settings=ProfileSettings(self.db)
            self.feedback=FeedbackStore(self.db)
            self.wishes=Wishes(self.db)
            self.account_deletion=AccountDeletion(self.db)
            self.account_notifications=AccountNotifications(self.db)
            self.match_operations=MatchOperations(self.db)
            self.development_settlement.recover()
            self.room_bridge=configured_bridge(self.receive_results)
        except Exception:
            self.db.close();super().server_close();raise


    def auth_error(self,token):
        sid=self.access_sessions.get(token)
        if sid:
            record=self.auth_sessions.get(sid)
            if not record or record['revoked']:return 'SESSION_EXPIRED'
            if self.current_sessions.get(record['account'])!=sid:return 'SESSION_REPLACED'
        return None if self.sessions.get(token,0)>self.auth_clock() else 'SESSION_EXPIRED'

    def issue_access(self,sid):
        record=self.auth_sessions[sid];now=self.auth_clock()
        access=secrets.token_urlsafe(32);refresh=secrets.token_urlsafe(48)
        self.sessions[access]=min(now+900,record['expires']);self.accounts[access]=record['account'];self.access_sessions[access]=sid
        self.refresh_sessions[hashlib.sha256(refresh.encode()).hexdigest()]=sid
        return {'token':access,'access_token':access,'refresh_token':refresh,'session_id':sid,'expires_in':int(self.sessions[access]-now),'refresh_expires_in':int(record['expires']-now),'account_id':record['account'],'mode':record.get('mode','local-test'),
                'account_state':'active','required_action':'select_server','agreement_versions':copy.deepcopy(self.agreements.get(record['account'],{})),
                'active_match':None,'match_status_available':False}

    @staticmethod
    def role_record(account,name,avatar):
        world='development-main'
        player='player-'+hashlib.sha256((account+'|'+world).encode()).hexdigest()[:24]
        return {'role_id':'local-role-'+secrets.token_hex(12),'server_id':'local-1','world_id':world,'player_id':player,
                'display_name':name,'level':1,'appearance_id':avatar,'base_avatar_id':avatar,'outfit_id':'local-initial',
                'appearance':{'outfit_id':'local-initial'},'revision':1,'created_at':datetime.now(timezone.utc).isoformat().replace('+00:00','Z'),
                'onboarding_state':'not_started','onboarding_checkpoint':'tutorial_intro',
                'fd07_tutorial':{'player_id':player,'tutorial_version':'fd07-v1','stage_id':'G01','status':'not_started','revision':0,'updated_at':None}}

    def world_roles(self,account,world):
        return [r for (owner,_),roles in self.roles.items() if owner==account for r in roles if r.get('world_id')==world]

    def visible_servers(self,account,mode):
        template=server_catalog()
        entries=[] if mode=='wechat-mini' else [template]
        for server,world in self.formal_world.servers.items():
            if mode!='wechat-mini':
                try:self.formal_world.profile(account,server)
                except ValueError:continue
            entries.append({**template,'server_id':server,'world_id':world,'name':server})
        return entries

    def resume_server(self,account):
        selected=self.server_selections.get(account,{}).get('last_server_id')
        if not selected:return None
        if selected in self.formal_world.servers:
            try:profile=self.formal_world.profile(account,selected)
            except ValueError as error:
                if str(error)=='PROFILE_NOT_FOUND':return None
                raise
            player=profile['player_id']
            active=self.db.execute("SELECT s.match FROM fw_eligibility e JOIN fw_starts s ON s.match=e.match WHERE e.account=? AND s.state='started' LIMIT 1",(account,)).fetchone()
            if active:return selected
        else:
            roles=self.world_roles(account,'development-main')
            if len(roles)!=1:return None
            player=roles[0]['player_id']
        if not self.room_bridge:return None
        ticket=self.room_bridge.call('current',player=player)
        return selected if ticket and ticket.get('status') in ('waiting','assigned','loading','ready','started') else None

    def persist(self):
        # Keep the legacy snapshot and the world uniqueness index in one transaction.
        profiles=copy.deepcopy(self.profiles);seen=set()
        for (account,server),roles in self.roles.items():
            if server!='local-1':raise sqlite3.IntegrityError('Unknown legacy world mapping')
            for role in roles:
                if not isinstance(role.get('role_id'),str) or not role['role_id'] or role.get('appearance_id') not in ('appearance_female_01','appearance_male_01'):
                    raise sqlite3.IntegrityError('Invalid stored role')
                world='development-main';key=(account,world)
                if key in seen:raise sqlite3.IntegrityError('Multiple roles in one world')
                seen.add(key)
                role.setdefault('world_id',world)
                role.setdefault('player_id','player-'+hashlib.sha256((account+'|'+world).encode()).hexdigest()[:24])
                role.setdefault('base_avatar_id',role['appearance_id']);role.setdefault('appearance',{'outfit_id':role.get('outfit_id','local-initial')})
                role.setdefault('revision',1);role.setdefault('created_at',None)
                if role['world_id']!=world:raise sqlite3.IntegrityError('Stored world conflict')
                if key not in profiles:
                    profiles[key]={'player_id':role['player_id'],'world_id':world,'role_id':role['role_id'],'revision':1,
                                   'created_at':role['created_at'],'default_entitlements':['local-initial']}
                profile=profiles[key]
                if profile['role_id']!=role['role_id'] or profile['player_id']!=role['player_id']:raise sqlite3.IntegrityError('Stored profile conflict')
        if set(profiles)!=seen:raise sqlite3.IntegrityError('Missing role for existing profile')
        body=json.dumps({'roles':list(self.roles.items()),'mutations':list(self.mutations.items()),'agreements':self.agreements,'server_selections':self.server_selections},ensure_ascii=False)
        with self.db:
            self.db.execute('BEGIN')
            self.db.execute('CREATE TABLE IF NOT EXISTS world_profiles (account_id TEXT NOT NULL, world_id TEXT NOT NULL, role_id TEXT NOT NULL UNIQUE, player_id TEXT NOT NULL UNIQUE, body TEXT NOT NULL, PRIMARY KEY(account_id,world_id))')
            for (account,world),profile in profiles.items():
                saved=self.db.execute('INSERT INTO world_profiles VALUES(?,?,?,?,?) ON CONFLICT(account_id,world_id) DO UPDATE SET body=excluded.body WHERE world_profiles.role_id=excluded.role_id AND world_profiles.player_id=excluded.player_id',
                                      (account,world,profile['role_id'],profile['player_id'],json.dumps(profile,ensure_ascii=False)))
                if saved.rowcount!=1:raise sqlite3.IntegrityError('Concurrent world profile conflict')
            self.db.execute('INSERT OR REPLACE INTO state VALUES (1,?)',(body,))
        self.profiles=profiles

    def receive_results(self,event):
        with self.lock:
            if event.get('world_id')!='development-main':
                if event.get('event')=='match.started':
                    with self.db:self.db.execute('INSERT OR IGNORE INTO owned_room_matches VALUES(?,?)',(event['match_id'],self.room_owner))
                    self.formal_world.started(event)
                else:self.formal_world.commit(event)
                return
            if event['event']=='match.started':self.development_settlement.started(event)
            else:self.result_inbox.receive(event)
            self.development_settlement.commit(event['match_id'])

    def recover_owned_rooms(self):
        with self.lock:
            matches=self.db.execute("SELECT s.match FROM fw_starts s JOIN owned_room_matches o ON o.match=s.match WHERE o.owner=? AND s.state='started'",(self.room_owner,)).fetchall()
            for (match,) in matches:self.formal_world.abort(match)

    def service_actions(self):
        bridge=self.room_bridge
        if bridge:
            try:bridge.recover_exited(self.recover_owned_rooms)
            except (sqlite3.Error,OSError,ValueError,RoomError):pass  # No compensation on uncertain storage; retry.

    def server_close(self):
        if self.room_bridge:self.room_bridge.close()
        super().server_close();self.db.close()

def lobby_features():
    return [{'module':module,'enabled':module=='global_composite_rank','reason':reason} for module,reason in (
        ('character_outfit','装扮保存与可用外观服务尚未接入。'),('inventory','背包物品与库存服务尚未接入。'),
        ('civilization_codex','文明图鉴内容与解锁记录尚未接入。'),('notice','公告发布服务尚未接入。'),
        ('settings','当前仅开放新手训练入口，其他设置待接入。'),('global_composite_rank','已接入周榜、历史周及本人名次，内测与正式成绩隔离。'))]

def lobby_summary(kind,role_id):
    ranking=kind=='ranking';path=os.environ.get('CR_RANKING_SNAPSHOT' if ranking else 'CR_CAMPAIGN_SNAPSHOT')
    limit=4194304 if ranking else 65536;value=None
    if path:
        try:
            with open(path,encoding='utf-8') as source:content=source.read(limit+1)
            if len(content)<=limit:
                raw=json.loads(content);value=ranking_preview(raw,role_id) if ranking else raw if valid_campaign(raw) else None
        except (ValueError,OSError):pass
    return {'kind':'ready','ranking' if ranking else 'campaign':value} if value is not None else {'kind':'unavailable','message':'排行数据暂不可用，请稍后重试。' if ranking else '全服活动数据尚未配置或暂不可用。'}

class Handler(BaseHTTPRequestHandler):
    def development_ranking_roles(self):
        # Growth profiles hold identity links; display data belongs to the role.
        result={}
        for (account,world),profile in self.server.profiles.items():
            if world!='development-main':continue
            roles=self.server.world_roles(account,world)
            if len(roles)!=1 or roles[0].get('role_id')!=profile['role_id'] or roles[0].get('player_id')!=profile['player_id']:
                raise ValueError('PROFILE_NOT_FOUND')
            result[profile['player_id']]=roles[0]
        return result

    def live_lobby_summary(self,kind,role_id):
        try:return self._live_lobby_summary(kind,role_id)
        except (sqlite3.Error,ValueError,KeyError,TypeError):return {'kind':'unavailable','message':'模块数据暂不可用，请重试。'}

    def _live_lobby_summary(self,kind,role_id):
        variable='CR_RANKING_SNAPSHOT' if kind=='ranking' else 'CR_CAMPAIGN_SNAPSHOT'
        if os.environ.get(variable):return lobby_summary(kind,role_id)
        profiles=self.development_ranking_roles()
        own=next((p for p in profiles.values() if p['role_id']==role_id),None)
        if own is None:return {'kind':'unavailable','message':'角色档案暂不可用。'}
        stamp=datetime.now(timezone.utc).isoformat().replace('+00:00','Z')
        if kind=='ranking':
            data=self.server.development_settlement.weekly_ranking(profiles,own['player_id'])
            def row(entry):return dict(role_id=profiles[entry['player_id']]['role_id'],name=entry['display_name'],rank=entry['rank'],score=entry['total_score'])
            revision=self.server.db.execute('SELECT COALESCE(MAX(rowid),0) FROM development_results').fetchone()[0]
            return {'kind':'ready','ranking':dict(scope='global',data_scope='development',rank_board_id='development-best10',season_id=data['week_key'],revision=revision,as_of=stamp,rows=[row(e) for e in data['entries'][:3]],self=row(data['self']) if data['self'] else None)}
        titles=['开天','补天与逐日','文明曙光','春秋战国','秦汉','三国','隋唐宋','元明清','近现代']
        campaign=dict(scope='global',data_scope='development',campaign_id='development-stages-v1',world_id='development-main',current_era_name='开天（内测）',current=0,target=0,revision=1,as_of=stamp,release_state='configuration_required',next_zone_name=titles[1],next_story_preview='后续内容待审核发布',opened_maps=['M001'],recent_contribution=0,stages=[dict(zone_id=f'E{i:03}',title=title,state='published' if i==0 else 'configuration_required',category='myth' if i<2 else 'history') for i,title in enumerate(titles)])
        return {'kind':'ready','campaign':campaign}
    def room_socket(self):
        bridge=self.server.room_bridge
        if not bridge or bridge.process.poll() is not None:return self.auth_reply(503,code='MATCH_SERVICE_UNAVAILABLE')
        if self.headers.get('Upgrade','').lower()!='websocket' or self.headers.get('Sec-WebSocket-Version')!='13':return self.auth_reply(400,code='WEBSOCKET_REQUIRED')
        # Node validates the WebSocket handshake and the short-lived grant. Forward only
        # standard handshake headers; never forward cookies or API authorization.
        names=('Upgrade','Connection','Sec-WebSocket-Key','Sec-WebSocket-Version')
        try:
            with socket.create_connection(('127.0.0.1',bridge.port),timeout=5) as upstream:
                headers='\r\n'.join(name+': '+self.headers.get(name,'') for name in names)
                upstream.sendall(('GET /room HTTP/1.1\r\nHost: 127.0.0.1\r\n'+headers+'\r\n\r\n').encode('ascii'))
                upstream.settimeout(10);self.connection.settimeout(10)
                while bridge.process.poll() is None:
                    ready,_,_=select.select([upstream,self.connection],[],[],10)
                    for source in ready:
                        chunk=source.recv(65536)
                        if not chunk:return
                        (self.connection if source is upstream else upstream).sendall(chunk)
        except (OSError,ValueError):pass
        finally:self.close_connection=True

    def match_request(self,method,data):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
        # Recheck admission even for clients holding a ticket issued before maintenance.
        if method=='POST' and (self.path=='/v1/match/tickets' or re.fullmatch(r'/v1/matches/[a-f0-9-]{36}/ready',self.path)):
            try:
                if bootstrap_config()['maintenance']['enabled']:
                    return self.auth_reply(503,code='SERVER_MAINTENANCE')
            except (OSError,ValueError,TypeError):
                return self.auth_reply(503,code='BOOTSTRAP_UNAVAILABLE')
        selected=self.server.server_selections.get(account,{}).get('last_server_id')
        formal=selected in self.server.formal_world.servers
        if formal:
            try:
                saved_profile=self.server.formal_world.profile(account,selected)
                role={**saved_profile['profile'],'player_id':saved_profile['player_id'],'world_id':saved_profile['world_id']}
                if role.get('base_avatar_id') not in ('appearance_female_01','appearance_male_01') or not isinstance(role.get('appearance'),dict):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
            except ValueError:return self.auth_reply(404,code='ROLE_NOT_FOUND')
        else:
            roles=self.server.world_roles(account,'development-main');profile=self.server.profiles.get((account,'development-main'))
            if not roles:return self.auth_reply(404,code='ROLE_NOT_FOUND')
            if len(roles)!=1 or not profile or profile.get('player_id')!=roles[0].get('player_id') or profile.get('role_id')!=roles[0]['role_id']:return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
            role=roles[0]
        bridge=self.server.room_bridge
        player=role['player_id'];path=urlsplit(self.path).path
        if re.fullmatch(r'/v1/matches/[a-f0-9-]{36}/result',path) and method=='GET':
            try:
                if formal:
                    committed=self.server.formal_world.result(path.split('/')[-2],player)
                    if committed:return self.auth_reply(200,dict(state='committed',scope='formal',result=committed))
                saved=None if formal else self.server.result_inbox.read(path.split('/')[-2],player)
                settled=self.server.development_settlement.read(path.split('/')[-2],player) if saved else None
            except sqlite3.Error:return self.auth_reply(503,code='RESULT_STORE_UNAVAILABLE')
            if saved:
                if settled:saved.update(state='committed',scope='development',phase='committed',result=settled)
                return self.auth_reply(200,saved)
        if not bridge:return self.auth_reply(503,code='MATCH_SERVICE_UNAVAILABLE')
        try:
            if re.fullmatch(r'/v1/match/operations/[a-f0-9]{32}',path) and method=='GET':result=self.server.match_operations.read(player,path.rsplit('/',1)[1],bridge)
            elif path=='/v1/match/current' and method=='GET':result=bridge.call('current',player=player)
            elif re.fullmatch(r'/v1/matches/[a-f0-9-]{36}/result',path) and method=='GET':result=bridge.call('result',player=player,match=path.split('/')[-2])
            elif path=='/v1/match/tickets' and method=='POST':
                if not isinstance(data,dict) or set(data) not in ({'map_id','content_version','protocol_version'},{'map_id','content_version','protocol_version','operation_id','source_navigation_id'}):return self.auth_reply(400,code='INVALID_ARGUMENT')
                durable='operation_id' in data
                if durable and not all(MatchOperations.valid_id(data[k]) for k in ('operation_id','source_navigation_id')):return self.auth_reply(400,code='INVALID_ARGUMENT')
                if not tutorial_complete(role):return self.auth_reply(409,code='TUTORIAL_REQUIRED')
                if formal:
                    try:opened=self.server.formal_world.world_progress(account,role['world_id'])['opened_maps']
                    except (ValueError,sqlite3.Error):return self.auth_reply(503,code='WORLD_CONTENT_UNAVAILABLE')
                    if data.get('map_id') not in opened:return self.auth_reply(409,code='MAP_NOT_OPEN')
                config=bootstrap_config();catalog=server_catalog()
                if catalog['status'] not in ('normal','busy'):return self.auth_reply(409,code='SERVER_UNAVAILABLE')
                content_version=config['manifest_version']
                if content_version!='local-bundled-v1':
                    try:
                        version=config['manifest_version']
                        if not re.fullmatch(r'[A-Za-z0-9_-][A-Za-z0-9_.-]{0,127}',version):raise ValueError()
                        manifest_path=Path(os.environ['CR_CONTENT_MANIFEST_DIR'])/(version+'.json')
                        if manifest_path.is_symlink() or manifest_path.stat().st_size>4*1024*1024:raise ValueError()
                        manifest=json.loads(manifest_path.read_text(encoding='utf-8'))
                        if manifest['manifest_version']!=version or manifest['rules_version']!='fd1-baseline-1' or manifest['protocol_version']!='local-test-v0':raise ValueError()
                        content_version=manifest['content_version']
                        if not isinstance(content_version,str) or not re.fullmatch(r'[A-Za-z0-9_.-]{1,128}',content_version):raise ValueError()
                        if not any(r.get('group')=='map:M001' and r.get('required') is True for r in manifest['resources']):raise ValueError()
                    except (OSError,ValueError,KeyError,TypeError,AttributeError):return self.auth_reply(503,code='CONTENT_NOT_READY')
                if {k:data[k] for k in ('map_id','content_version','protocol_version')}!={'map_id':'M001','content_version':content_version,'protocol_version':'local-test-v0'}:return self.auth_reply(409,code='MATCH_VERSION_UNSUPPORTED')
                wardrobe=self.server.cosmetics.appearance(self.cosmetic_context(account))
                outfit=wardrobe['slots']['outfit']
                role={**role,'appearance':{**role['appearance'],'outfit_id':outfit,**{k:v for k,v in wardrobe['slots'].items() if k!='outfit' and v is not None}}}
                request=dict(pool={'worldId':role['world_id'],'mapId':'M001','clientCompatibility':'editor-development-1','protocolVersion':'local-test-v0','rulesVersion':'fd1-baseline-1','contentVersion':content_version},appearance={'base_avatar_id':role['base_avatar_id'],**role['appearance'],'display_name':role['display_name']})
                try:result=self.server.match_operations.begin(player,data,bridge,request) if durable else bridge.call('create',player=player,**request)
                except ValueError as error:return self.auth_reply(409,code=str(error))
            elif re.fullmatch(r'/v1/match/tickets/[a-f0-9-]{36}',path) and method in ('GET','DELETE'):
                result=bridge.call('read' if method=='GET' else 'cancel',player=player,ticket=path.rsplit('/',1)[1])
            elif re.fullmatch(r'/v1/matches/[a-f0-9-]{36}/(ready|leave|reconnect)',path) and method=='POST':
                match,action=path.split('/')[-2:]
                if action=='ready':
                    fields={'map_id','protocol_version','rules_version','content_version','map_version','gameplay_version'}
                    if not isinstance(data,dict) or set(data)!=fields or any(not isinstance(data[k],str) or len(data[k])>128 for k in fields):return self.auth_reply(400,code='INVALID_ARGUMENT')
                    versions={camel:data[snake] for camel,snake in [('mapId','map_id'),('protocolVersion','protocol_version'),('rulesVersion','rules_version'),('contentVersion','content_version')]}
                    result=bridge.call('ready',player=player,match=match,versions=versions,map_version=data['map_version'],gameplay_version=data['gameplay_version'])
                elif action=='reconnect':
                    if data!={}:return self.auth_reply(400,code='INVALID_ARGUMENT')
                    result=bridge.call('reconnect',player=player,match=match)
                else:
                    if not isinstance(data,dict) or not {'reason'}<=set(data)<={'reason','confirm_abandon'} or ('confirm_abandon' in data and not isinstance(data['confirm_abandon'],bool)) or not isinstance(data['reason'],str) or not 1<=len(data['reason'])<=128:return self.auth_reply(400,code='INVALID_ARGUMENT')
                    result=bridge.call('leave',player=player,match=match,confirm_abandon=data.get('confirm_abandon',False))
            else:return self.auth_reply(404,code='NOT_FOUND')
            return self.auth_reply(200,result)
        except RoomError as error:
            code=str(error);return self.auth_reply(503 if code=='MATCH_SERVICE_UNAVAILABLE' else 404 if code in ('TICKET_NOT_FOUND','ROOM_NOT_FOUND') else 409,code=code)
        except sqlite3.Error:return self.auth_reply(503,code='MATCH_OPERATION_STORE_UNAVAILABLE')
        except (ValueError,OSError,TypeError):return self.auth_reply(503,code='MATCH_SERVICE_UNAVAILABLE')

    def log_message(self, *args):
        pass  # Do not log authorization headers or credentials.

    def reply(self, status, data):
        body = json.dumps(data, ensure_ascii=False).encode('utf-8')
        self.send_response(status)
        self.send_header('Content-Type', 'application/json; charset=utf-8')
        self.send_header('Content-Length', str(len(body)))
        self.send_header('Cache-Control', 'no-store')
        self.end_headers()
        self.wfile.write(body)

    def deletion_request(self,method,data=None):
        account=self.session_token()
        if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
        if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
        try:
            store=self.server.account_deletion
            if method=='GET':value=store.get(account,time.time())
            elif method=='DELETE':
                if data not in (None,{}):return self.auth_reply(400,code='INVALID_ARGUMENT')
                value=store.cancel(account,time.time())
            else:
                token=self.headers.get('Authorization','').removeprefix('Bearer ')
                if self.server.auth_sessions.get(self.server.access_sessions.get(token),{}).get('mode')=='wechat-mini':
                    current=store.current()
                    if not current or wechat_configuration()['agreement_versions']['privacy']!=current['version']:return self.auth_reply(503,code='DELETION_POLICY_UNAVAILABLE')
                value=store.submit(account,data,time.time())
            return self.auth_reply(200,value)
        except ValueError as e:return self.auth_reply(400 if str(e)=='INVALID_ARGUMENT' else 404 if str(e)=='DELETION_REQUEST_NOT_FOUND' else 503 if str(e)=='DELETION_POLICY_UNAVAILABLE' else 409,code=str(e))
        except (sqlite3.Error,OSError,KeyError):return self.auth_reply(503,code='DELETION_UNAVAILABLE')

    def codex_request(self,data=None):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        path=urlsplit(self.path).path;query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
        try:
            c=self.cosmetic_context(account);store=self.server.codex_stories
            if path=='/v1/profile/codex':
                if set(query)-{'category','cursor','limit'} or any(len(v)!=1 for v in query.values()):raise ValueError('INVALID_ARGUMENT')
                category=query.get('category',[None])[0]
                if category is not None and category not in ('MYTH','RELIC','LITERATURE','ORIGINAL'):raise ValueError('INVALID_ARGUMENT')
                if any(k in query and not re.fullmatch(r'[0-9]{1,6}',query[k][0]) for k in ('cursor','limit')):raise ValueError('INVALID_ARGUMENT')
                result=store.page(c,category,int(query.get('cursor',['0'])[0]),int(query.get('limit',['20'])[0]))
            else:
                if query:raise ValueError('INVALID_ARGUMENT')
                key=path.split('/')[-2] if data is not None else path.split('/')[-1]
                if path=='/v1/profile/spirits':result=store.spirits(c)
                elif '/story-triggers/' in path:result=store.ack_trigger(c,key,data)
                else:result=store.detail(c,key) if data is None else store.ack(c,key,data)
            return self.auth_reply(200,result)
        except ValueError as e:return self.auth_reply(400 if str(e)=='INVALID_ARGUMENT' else 404 if str(e) in ('ROLE_NOT_FOUND','CODEX_NOT_FOUND','STORY_TRIGGER_NOT_FOUND') else 409,code=str(e))
        except (sqlite3.Error,KeyError,TypeError):return self.auth_reply(503,code='CODEX_UNAVAILABLE')

    def cosmetic_context(self,account):
        selected=self.server.server_selections.get(account,{}).get('last_server_id')
        if selected in self.server.formal_world.servers:
            p=self.server.formal_world.identity_profile(account,selected);r=p['profile']
            return dict(world=p['world_id'],player=p['player_id'],role=r.get('role_id',p['player_id']),name=r['display_name'],avatar=r['base_avatar_id'],owned=r.get('owned_outfits',r.get('entitlements',[])),slots={'head':None,'outfit':r['appearance'].get('outfit_id','local-initial'),'back':None},revision=p['revision'])
        if self.server.auth_sessions.get(self.server.access_sessions.get(self.headers.get('Authorization','').removeprefix('Bearer ')),{}).get('mode')=='wechat-mini':raise ValueError('FORMAL_WORLD_UNAVAILABLE')
        roles=self.server.world_roles(account,'development-main');p=self.server.profiles.get((account,'development-main'))
        if len(roles)!=1 or not p or p.get('player_id')!=roles[0].get('player_id'):raise ValueError('ROLE_NOT_FOUND')
        r=roles[0]
        return dict(world='development-main',player=r['player_id'],role=r['role_id'],name=r['display_name'],avatar=r['base_avatar_id'],owned=p['default_entitlements'],slots=r.get('appearance_slots',{'head':None,'outfit':r['appearance']['outfit_id'],'back':None}),revision=r.get('appearance_revision',1))

    def shop_request(self,data=None):
        account=self.session_token()
        if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
        try:
            c=self.cosmetic_context(account);query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
            if data is None:
                if set(query)-{'cursor','limit'} or any(len(v)!=1 or not re.fullmatch(r'[0-9]{1,8}',v[0]) for v in query.values()):raise ValueError('INVALID_ARGUMENT')
                result=self.server.cosmetics.offers(c,int(query.get('cursor',['0'])[0]),int(query.get('limit',['20'])[0]))
            else:
                if query:raise ValueError('INVALID_ARGUMENT')
                result=self.server.cosmetics.purchase(c,data)
            return self.auth_reply(200,result)
        except ValueError as e:return self.auth_reply(400 if str(e)=='INVALID_ARGUMENT' else 503 if str(e) in ('WALLET_UNAVAILABLE','FORMAL_WORLD_UNAVAILABLE') else 404 if str(e)=='ROLE_NOT_FOUND' else 409,code=str(e))
        except (sqlite3.Error,KeyError,TypeError):return self.auth_reply(503,code='SHOP_UNAVAILABLE')

    def appearance_request(self,data=None):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
        try:
            c=self.cosmetic_context(account)
            if c['world']!='development-main' or self.server.cosmetics.has_saved(c) or data is not None and isinstance(data,dict) and isinstance(data.get('slots'),dict) and data['slots'].get('outfit')!='local-initial':
                return self.auth_reply(200,self.server.cosmetics.appearance(c) if data is None else self.server.cosmetics.save(c,data))
        except ValueError as e:return self.auth_reply(404 if str(e)=='ROLE_NOT_FOUND' else 400 if str(e)=='INVALID_ARGUMENT' else 409,code=str(e))
        except (sqlite3.Error,KeyError,TypeError,AttributeError):return self.auth_reply(503,code='APPEARANCE_UNAVAILABLE')
        roles=self.server.world_roles(account,'development-main');profile=self.server.profiles.get((account,'development-main'))
        if not roles:return self.auth_reply(404,code='ROLE_NOT_FOUND')
        if len(roles)!=1 or not profile or profile.get('role_id')!=roles[0]['role_id'] or profile.get('player_id')!=roles[0].get('player_id'):return self.auth_reply(503,code='APPEARANCE_UNAVAILABLE')
        role=roles[0];allowed={'head':None,'outfit':'local-initial','back':None}
        if not isinstance(role.get('appearance'),dict):return self.auth_reply(503,code='APPEARANCE_UNAVAILABLE')
        slots=role.get('appearance_slots',{'head':None,'outfit':role.get('appearance',{}).get('outfit_id'),'back':None});revision=role.get('appearance_revision',1)
        owned=profile.get('default_entitlements')
        if slots!=allowed or owned!=['local-initial'] or type(revision) is not int or not 1<=revision<=2147483647:return self.auth_reply(503,code='APPEARANCE_UNAVAILABLE')
        if data is not None:
            if not isinstance(data,dict) or set(data)!={'slots','expected_revision'} or type(data['expected_revision']) is not int or not 1<=data['expected_revision']<=2147483647 or not isinstance(data['slots'],dict) or set(data['slots'])!=set(allowed):return self.auth_reply(400,code='INVALID_ARGUMENT')
            if data['expected_revision']!=revision:return self.auth_reply(409,code='REVISION_CONFLICT')
            if data['slots']!=allowed:return self.auth_reply(409,code='APPEARANCE_INCOMPATIBLE')
            if 'appearance_slots' not in role or 'appearance_revision' not in role:
                before=copy.deepcopy(role)
                try:
                    role['appearance_slots']=dict(allowed);role['appearance_revision']=revision;self.server.persist()
                except (OSError,sqlite3.Error):
                    role.clear();role.update(before);return self.auth_reply(503,code='SAVE_FAILED')
        return self.auth_reply(200,{'scope':'development','role_id':role['role_id'],'player_id':role['player_id'],'base_avatar_id':role['base_avatar_id'],'slots':slots,'revision':revision,'entitlements':sorted(set(owned)|set(self.server.cosmetics.owned(c))),'owned_items':list(self.server.cosmetics.owned(c).values())})

    def settings_request(self, data=None):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
        try:
            result=self.server.profile_settings.read(account) if data is None else self.server.profile_settings.patch(account,data)
            return self.auth_reply(200,result)
        except VersionConflict:return self.auth_reply(409,code='VERSION_CONFLICT')
        except ValueError:return self.auth_reply(400,code='INVALID_ARGUMENT')
        except (sqlite3.Error,RuntimeError):return self.auth_reply(503,code='SETTINGS_UNAVAILABLE')

    def do_PATCH(self):
        if urlsplit(self.path).path!='/v1/profile/settings':return self.auth_reply(404,code='NOT_FOUND')
        data=self.body()
        if data is None:return self.auth_reply(400,code='INVALID_ARGUMENT')
        with self.server.lock:return self.settings_request(data)

    def do_PUT(self):
        if urlsplit(self.path).path!='/v1/profile/appearance':return self.auth_reply(404,code='NOT_FOUND')
        data=self.body()
        if data is None:return self.auth_reply(400,code='INVALID_ARGUMENT')
        with self.server.lock:return self.appearance_request(data)

    def announcement_request(self,method,data):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
        try:
            if method=='GET':
                if set(query)-{'client_build','cursor'} or any(len(v)!=1 for v in query.values()):return self.auth_reply(400,code='INVALID_ARGUMENT')
                build=query.get('client_build',['1'])[0];cursor=query.get('cursor',[None])[0]
                if not re.fullmatch(r'[0-9]{1,10}',build) or not 1<=int(build)<=2147483647 or cursor=='':return self.auth_reply(400,code='INVALID_ARGUMENT')
                if cursor is not None and not re.fullmatch(r'[a-f0-9]{24}:[0-9]{1,3}',cursor):return self.auth_reply(400,code='INVALID_ARGUMENT')
                try:result=self.server.announcements.page(account,int(build),time.time(),cursor)
                except LookupError:return self.auth_reply(409,code='CURSOR_EXPIRED')
            else:
                parts=urlsplit(self.path).path.split('/')
                if query or len(parts)!=5 or parts[4]!='read' or not re.fullmatch(r'[A-Za-z0-9_-]{1,64}',parts[3]) or not isinstance(data,dict) or set(data)!={'version','client_build'} or any(type(data[k]) is not int or not 1<=data[k]<=2147483647 for k in data):return self.auth_reply(400,code='INVALID_ARGUMENT')
                try:result=self.server.announcements.mark_read(account,parts[3],data['version'],data['client_build'],time.time())
                except LookupError:return self.auth_reply(409,code='ANNOUNCEMENT_CHANGED')
                if result is None:return self.auth_reply(404,code='ANNOUNCEMENT_NOT_FOUND')
            return self.auth_reply(200,result)
        except (OSError,sqlite3.Error,ValueError,TypeError,KeyError,OverflowError):return self.auth_reply(503,code='ANNOUNCEMENTS_UNAVAILABLE')

    def notification_request(self,method,data):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
        if method=='GET' and 'scope' in query:
            if set(query)-{'scope','cursor'} or query['scope']!=['account'] or 'cursor' in query and (len(query['cursor'])!=1 or not re.fullmatch('[0-9]{1,18}',query['cursor'][0]) or int(query['cursor'][0])<=0):return self.auth_reply(400,code='INVALID_ARGUMENT')
            try:return self.auth_reply(200,self.server.account_notifications.page(account,self.cosmetic_context(account),int(query['cursor'][0]) if 'cursor' in query else None))
            except (ValueError,sqlite3.Error,KeyError,TypeError):return self.auth_reply(503,code='NOTIFICATION_UNAVAILABLE')
        if method=='POST' and data=={} and not query:
            parts=urlsplit(self.path).path.split('/')
            if len(parts)==5 and parts[4]=='read':
                try:receipt=self.server.account_notifications.read(account,parts[3])
                except sqlite3.Error:return self.auth_reply(503,code='NOTIFICATION_UNAVAILABLE')
                if receipt:return self.auth_reply(200,receipt)
        roles=self.server.world_roles(account,'development-main');profile=self.server.profiles.get((account,'development-main'))
        if not roles:return self.auth_reply(404,code='ROLE_NOT_FOUND')
        if len(roles)!=1 or not profile or profile.get('role_id')!=roles[0]['role_id'] or profile.get('player_id')!=roles[0].get('player_id'):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
        player=roles[0]['player_id'];query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
        try:
            if method=='GET':
                if set(query)-{'cursor'} or ('cursor' in query and (len(query['cursor'])!=1 or not query['cursor'][0].isascii() or not query['cursor'][0].isdigit() or not 0<int(query['cursor'][0])<9223372036854775808)):return self.auth_reply(400,code='INVALID_ARGUMENT')
                return self.auth_reply(200,self.server.development_settlement.notifications(player,int(query['cursor'][0]) if 'cursor' in query else None))
            parts=urlsplit(self.path).path.split('/')
            if query or data!={} or len(parts)!=5 or parts[4]!='read' or len(parts[3])!=36:return self.auth_reply(400,code='INVALID_ARGUMENT')
            result=self.server.development_settlement.read_notification(player,parts[3])
            return self.auth_reply(200,result) if result else self.auth_reply(404,code='NOTIFICATION_NOT_FOUND')
        except (sqlite3.Error,ValueError,TypeError,KeyError):return self.auth_reply(503,code='NOTIFICATION_UNAVAILABLE')

    def formal_ranking_request(self):
        account=self.session_token()
        if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
        try:
            query=parse_qs(urlsplit(self.path).query,keep_blank_values=True)
            if set(query)-{'week_key','cursor','limit'} or any(len(v)!=1 for v in query.values()):raise ValueError('INVALID_ARGUMENT')
            server=self.server.server_selections.get(account,{}).get('last_server_id')
            if (not server and (account,'development-main') in self.server.profiles) or self.server.server_selections.get(account,{}).get('last_world_id')=='development-main':
                profiles=self.development_ranking_roles()
                own=self.server.profiles.get((account,'development-main'))
                if own is None:return self.auth_reply(404,code='PROFILE_NOT_FOUND')
                return self.auth_reply(200,self.server.development_settlement.weekly_ranking(profiles,own['player_id'],query.get('week_key',[None])[0],int(query.get('cursor',['0'])[0]),int(query.get('limit',['20'])[0])))
            result=self.server.formal_world.leaderboard(account,server,query.get('week_key',[None])[0],int(query.get('cursor',['0'])[0]),int(query.get('limit',['20'])[0]))
            return self.auth_reply(200,result)
        except ValueError as error:
            code=str(error)
            if code not in ('FORMAL_WORLD_UNAVAILABLE','PROFILE_NOT_FOUND','INVALID_WEEK','INVALID_ARGUMENT'):code='INVALID_ARGUMENT'
            return self.auth_reply(503 if code=='FORMAL_WORLD_UNAVAILABLE' else 404 if code=='PROFILE_NOT_FOUND' else 400,code=code)
        except (sqlite3.Error,KeyError,TypeError):return self.auth_reply(503,code='RANKING_UNAVAILABLE')

    def do_GET(self):
        if self.path=='/v1/auth/policies':
            try:return self.auth_reply(200,wechat_public_policies())
            except WechatAuthError as error:return self.auth_reply(error.status,code=error.code)
        with self.server.lock:
            if self.formal_flow_request():return
            if self.formal_roles_request():return
            if self.development_identity_guard():return
        if urlsplit(self.path).path=='/v1/account/deletion-request':
            with self.server.lock:return self.deletion_request('GET')
        if urlsplit(self.path).path=='/v1/shop/offers':
            with self.server.lock:return self.shop_request()
        if re.fullmatch(r'/v1/worlds/[A-Za-z0-9_-]{1,128}',urlsplit(self.path).path):
            with self.server.lock:
                account=self.session_token()
                if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
                if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
                try:return self.auth_reply(200,self.server.formal_world.world_progress(account,urlsplit(self.path).path.rsplit('/',1)[1]))
                except ValueError as error:return self.auth_reply(404 if str(error) in ('WORLD_NOT_FOUND','PROFILE_NOT_FOUND') else 503,code=str(error))
                except sqlite3.Error:return self.auth_reply(503,code='WORLD_UNAVAILABLE')
        if urlsplit(self.path).path=='/v1/profile/world':
            with self.server.lock:
                account=self.session_token()
                if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
                if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
                try:return self.auth_reply(200,self.server.formal_world.profile(account,self.server.server_selections.get(account,{}).get('last_server_id')))
                except ValueError as error:return self.auth_reply(404 if str(error)=='PROFILE_NOT_FOUND' else 503,code=str(error))
                except sqlite3.Error:return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
        if urlsplit(self.path).path=='/v1/leaderboards/overall':
            with self.server.lock:return self.formal_ranking_request()
        if urlsplit(self.path).path=='/v1/profile/settings':
            with self.server.lock:return self.settings_request()
        if urlsplit(self.path).path in ('/v1/profile/codex','/v1/profile/spirits') or re.fullmatch(r'/v1/content/codex/[A-Za-z0-9_-]+',urlsplit(self.path).path):
            with self.server.lock:return self.codex_request()
        if urlsplit(self.path).path=='/v1/profile/appearance':
            with self.server.lock:return self.appearance_request()
        if urlsplit(self.path).path=='/v1/announcements':
            with self.server.lock:return self.announcement_request('GET',None)
        if urlsplit(self.path).path=='/v1/notifications':
            with self.server.lock:return self.notification_request('GET',None)
        if self.path=='/room':return self.room_socket()
        if urlsplit(self.path).path.startswith(('/v1/match/','/v1/matches/')):
            with self.server.lock:return self.match_request('GET',None)
        if urlsplit(self.path).path=='/v1/lobby':
            with self.server.lock:
                account=self.session_token()
                if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
                if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
                roles=self.server.world_roles(account,'development-main');profile=self.server.profiles.get((account,'development-main'))
                if not roles:return self.auth_reply(404,code='ROLE_NOT_FOUND')
                if len(roles)!=1 or not profile or profile.get('role_id')!=roles[0]['role_id'] or profile.get('player_id')!=roles[0].get('player_id'):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
                role=roles[0]
                if not tutorial_complete(role) and role.get('fd07_tutorial',{}).get('status')!='in_progress':return self.auth_reply(409,code='TUTORIAL_REQUIRED')
                view=copy.deepcopy(role)
                if isinstance(routing_tutorial(role),dict):view['onboarding_completion_kind']=role['fd07_tutorial']['status']
                try:development_summary=self.server.development_settlement.lobby_summary(role['player_id'])
                except (sqlite3.Error,ValueError,TypeError,KeyError):development_summary={'available':False,'scope':'development'}
                try:development_notifications={**self.server.development_settlement.notifications(role['player_id']),'available':True}
                except (sqlite3.Error,ValueError,TypeError,KeyError):development_notifications={'available':False,'scope':'development'}
                return self.auth_reply(200,{'server_id':role['server_id'],'profile':view,'wallet':None,'wallet_available':False,
                    'development_summary':development_summary,
                    'development_notifications':development_notifications,
                    'development_map':{**MAP_SUMMARY,'scope':'development','room_preview_available':bool(self.server.room_bridge and self.server.room_bridge.process.poll() is None)},
                    'selected_map_id':None,'available_maps':[],'maps_available':False,'world_summary':self.live_lobby_summary('campaign',role['role_id']),
                    'leaderboard_summary':self.live_lobby_summary('ranking',role['role_id']),'unread_count':None,'notifications_available':False,
                    'pending_results':[],'results_available':False,'match_status_available':False,
                    'match_access':{'allowed':False,'world_eligible_remaining':None,'block_reason':'MATCH_SERVICE_UNAVAILABLE'},
                    'can_skip':role.get('can_skip',True),'training_available':True,'progress_revision':role.get('progress_revision',0),
                    'features':lobby_features(),'matching_available':False,
                    'room_preview_available':bool(self.server.room_bridge and self.server.room_bridge.process.poll() is None)})

        if urlsplit(self.path).path=='/v1/tutorial':
            with self.server.lock:
                if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
                return self.tutorial_progress(None)
        path=urlsplit(self.path).path
        if path=='/v1/profile/roles' or path.startswith('/v1/profile/roles/'):
            with self.server.lock:
                account=self.session_token()
                if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
                if path=='/v1/profile/roles':
                    try:
                        query=parse_qs(urlsplit(self.path).query,keep_blank_values=True,max_num_fields=1)
                        if set(query)!={'world_id'} or len(query['world_id'])!=1:raise ValueError()
                    except ValueError:return self.auth_reply(400,code='INVALID_ARGUMENT')
                    world=query['world_id'][0]
                    if world!='development-main':return self.auth_reply(404,code='WORLD_NOT_FOUND')
                    return self.auth_reply(200,{'world_id':world,'profile':self.server.profiles.get((account,world)), 'roles':self.server.world_roles(account,world)})
                if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
                role=next((r for r in self.server.world_roles(account,'development-main') if r['role_id']==path.removeprefix('/v1/profile/roles/')),None)
                if not role:return self.auth_reply(404,code='ROLE_NOT_FOUND')
                return self.auth_reply(200,{'world_id':role['world_id'],'profile':self.server.profiles[(account,role['world_id'])],'role':role})
        if self.path=='/v1/servers':
            with self.server.lock:
                account=self.session_token()
                if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')) or 'SESSION_EXPIRED')
                try:
                    sid=self.server.access_sessions.get(self.headers.get('Authorization','').removeprefix('Bearer '))
                    entries=self.server.visible_servers(account,self.server.auth_sessions.get(sid,{}).get('mode','local-test'))
                except (OSError,ValueError,TypeError):return self.auth_reply(503,code='SERVER_CATALOG_UNAVAILABLE')
                last=self.server.server_selections.get(account,{})
                try:resume=self.server.resume_server(account)
                except (ValueError,RuntimeError,RoomError,sqlite3.Error):return self.auth_reply(503,code='MATCH_STATUS_UNAVAILABLE')
                return self.auth_reply(200,{'servers':entries,'last_server_id':last.get('last_server_id',''),'last_world_id':last.get('last_world_id',''),'resume_server_id':resume})
        if urlsplit(self.path).path == '/v1/content/manifest':
            request_id='content-'+secrets.token_hex(8)
            def error(status,code):return self.reply(status,{'request_id':request_id,'code':code,'message_key':'error.'+code.lower(),'retry_after_ms':0})
            try:
                query=parse_qs(urlsplit(self.path).query,keep_blank_values=True,max_num_fields=1)
                version=query['version'][0]
                if set(query)!={'version'} or len(query['version'])!=1 or not re.fullmatch(r'[A-Za-z0-9_.-]{1,128}',version) or version in ('.','..'):raise ValueError()
            except (ValueError,KeyError,IndexError):return error(400,'INVALID_ARGUMENT')
            directory=os.environ.get('CR_CONTENT_MANIFEST_DIR')
            if not directory:return error(503,'CONTENT_NOT_READY')
            try:
                root=Path(directory).resolve(strict=True)
                file=root/(version+'.json')
                if file.is_symlink():raise ValueError()
                if not file.exists():return error(404,'CONTENT_NOT_FOUND')
                if file.resolve().parent!=root:raise ValueError()
                with file.open('rb') as stream:raw=stream.read(4*1024*1024+1)
                if len(raw)>4*1024*1024:raise ValueError()
                data=json.loads(raw)
                if not isinstance(data,dict) or data.get('manifest_version')!=version or not isinstance(data.get('resources'),list) or not isinstance(data.get('signature'),dict):raise ValueError()
                signature=data['signature']
                if signature.get('algorithm')!='RSA-SHA256-PKCS1' or not isinstance(signature.get('value'),str) or not signature['value'] or not isinstance(signature.get('key_id'),str):raise ValueError()
            except (OSError,ValueError,TypeError):return error(503,'CONTENT_MANIFEST_INVALID')
            return self.reply(200,{'request_id':request_id,'server_time':datetime.now(timezone.utc).isoformat().replace('+00:00','Z'),'data':data})
        if urlsplit(self.path).path == '/v1/bootstrap':
            request_id='boot-'+secrets.token_hex(8)
            def error(status,code):return self.reply(status,{'request_id':request_id,'code':code,'message_key':'error.'+code.lower(),'retry_after_ms':0})
            try:
                query=parse_qs(urlsplit(self.path).query,keep_blank_values=True,max_num_fields=5)
                keys={'platform','channel','client_build','protocol_version','locale'}
                if set(query)!=keys or any(len(v)!=1 or not 1<=len(v[0])<=128 for v in query.values()):raise ValueError()
                args={k:v[0] for k,v in query.items()}
                if not args['client_build'].isascii() or not args['client_build'].isdigit() or not 1<=int(args['client_build'])<=2147483647:raise ValueError()
            except ValueError:return error(400,'INVALID_ARGUMENT')
            try:config=bootstrap_config()
            except (OSError,ValueError,TypeError):return error(503,'BOOTSTRAP_UNAVAILABLE')
            supported=args['platform'] in ('tuanjie-editor','tuanjie-player') and args['channel']=='development' and args['protocol_version']=='local-test-v0' and args['locale']=='zh-CN'
            formal=args['channel']=='wechat'
            agreements=[{'id':'terms','version':'local-test-v1'},{'id':'privacy','version':'local-test-v1'}]
            if formal:
                supported=args['platform']=='wechat-minigame' and args['protocol_version']=='local-test-v0' and args['locale']=='zh-CN'
                try:approved=wechat_public_policies()['agreement_versions']
                except WechatAuthError as exc:return error(exc.status,exc.code)
                if any(v=='local-test-v1' for v in approved.values()):return error(503,'PLATFORM_AUTH_CONFIG_INVALID')
                if config['manifest_version']=='local-bundled-v1':return error(503,'CONTENT_MANIFEST_UNAVAILABLE')
                agreements=[{'id':key,'version':approved[key]} for key in ('terms','privacy')]
            now=datetime.now(timezone.utc).isoformat().replace('+00:00','Z')
            data={k:config[k] for k in ('maintenance','min_client_build','recommended_client_build','manifest_version')}
            data.update(feature_flags={'supported_environment':supported,'development_environment':not formal,'bundled_resources_allowed':not formal and config['bundled_resources_allowed'],'matching_available':False},required_agreements=agreements,server_time=now)
            return self.reply(200,{'request_id':request_id,'server_time':now,'data':data})
        if self.path == '/health':
            return self.reply(200, {'mode': 'local-test', 'protocol': 0,
                'room_available':bool(self.server.room_bridge and self.server.room_bridge.process.poll() is None)})
        if self.path == '/policies':
            try:deletion_policy=self.server.account_deletion.current()
            except ValueError:return self.auth_reply(503,code='DELETION_POLICY_UNAVAILABLE')
            return self.reply(200, {'is_production_document': False, 'allow_publish': False, 'version': 'local-test-v1', 'terms': '本地测试用户协议：仅用于验证勾选、登录和选服流程；不创建正式账号，不发放奖励。', 'privacy_version':deletion_policy['version'] if deletion_policy else 'local-test-v1', 'privacy': deletion_policy['privacy_text'] if deletion_policy else '本地测试隐私说明：不读取微信身份；测试凭证仅存于本机服务内存，重启即失效。'})
        if self.path == '/servers':
            token = self.headers.get('Authorization', '').removeprefix('Bearer ')
            with self.server.lock:
                error=self.server.auth_error(token)
            if error:
                return self.reply(401, {'error': 'SESSION_REPLACED' if error=='SESSION_REPLACED' else 'session_expired'})
            return self.reply(200, {'servers': [{'id': 'local-1', 'name': '本地联调服', 'status': 'api-only'}]})
        self.reply(404, {'error': 'not_found'})

    def is_wechat(self):
        token=self.headers.get('Authorization','').removeprefix('Bearer ')
        return self.server.auth_sessions.get(self.server.access_sessions.get(token),{}).get('mode')=='wechat-mini'

    def formal_identity(self,account):
        server=self.server.server_selections.get(account,{}).get('last_server_id')
        saved=self.server.formal_world.identity_profile(account,server)
        role=copy.deepcopy(saved['profile'])
        if role.get('player_id')!=saved['player_id'] or role.get('world_id')!=saved['world_id']:raise ValueError('PROFILE_UNAVAILABLE')
        role['appearance_id']=role['base_avatar_id']
        return server,saved,role

    def save_formal_tutorial(self,account,server,saved,role,receipt=None):
        # Only tutorial-owned fields can change. Preserve concurrent wallet/appearance state.
        fields=('fd07_tutorial','progress_revision')
        with self.server.db:
            self.server.db.execute('BEGIN IMMEDIATE')
            row=self.server.db.execute('SELECT revision,body FROM fw_profiles WHERE account=? AND world=?',(account,saved['world_id'])).fetchone()
            if not row or row[0]!=saved['revision']:raise sqlite3.IntegrityError('Profile revision changed')
            body=json.loads(row[1]);changed=False
            for field in fields:
                if field in role and body.get(field)!=role[field]:body[field]=role[field];changed=True
            if changed:self.server.db.execute('UPDATE fw_profiles SET body=?,revision=revision+1 WHERE account=? AND world=?',(json.dumps(body,ensure_ascii=False),account,saved['world_id']))
            if receipt:
                op,payload,response=receipt
                self.server.db.execute('INSERT INTO fw_mutations VALUES(?,?,?,?,?)',(account,saved['world_id'],op,payload,json.dumps(response,ensure_ascii=False)))

    def formal_flow_request(self,data=None):
        path=urlsplit(self.path).path
        supported=path in ('/v1/lobby','/tutorial/open','/v1/tutorial','/v1/tutorial/start','/v1/tutorial/progress','/v1/tutorial/skip') or path.startswith('/training/')
        if not supported or not self.is_wechat():return False
        def reply(status,value=None,code=None):
            if path.startswith('/v1/'):self.auth_reply(status,value,code)
            else:self.reply(status,{'error':code} if code else value)
            return True
        account=self.session_token()
        if not account:return reply(401,code='SESSION_EXPIRED')
        try:
            server,saved,role=self.formal_identity(account)
            if urlsplit(self.path).query:return reply(400,code='INVALID_ARGUMENT')
            if path.startswith('/v1/tutorial'):
                self.tutorial_progress(data);return True
            if path=='/v1/lobby':return reply(200,self.formal_lobby(account,server,saved,role))
            if data is None or data.get('server_id')!=server or data.get('role_id')!=role['role_id']:return reply(404,code='ROLE_NOT_FOUND')
            if path=='/tutorial/open':
                view={**role,'server_id':server,'onboarding_completion_kind':role.get('fd07_tutorial',{}).get('status','not_started')}
                return reply(200,dict(role=view,can_skip=role.get('can_skip',True),training_available=True,progress_revision=role.get('progress_revision',0),matching_available=False))
            if data.get('tutorial_version')!='1.0' or data.get('rules_version')!='fd07-v1':return reply(409,code='VERSION_CHANGED')
            scope=(account,server,role['role_id']);mid=data.get('mutation_id')
            key=scope+('training-save',mid) if isinstance(mid,str) else None
            op='training:'+server+':'+role['role_id']+':'+mid if key else None
            if op:
                prior=self.server.db.execute('SELECT payload,response FROM fw_mutations WHERE account=? AND world=? AND op=?',(account,saved['world_id'],op)).fetchone()
                if prior:self.server.mutations[key]=(prior[0],json.loads(prior[1]))
            before=copy.deepcopy(role)
            try:
                code,result=self.training(data,account,server,role)
                receipt=self.server.mutations.get(key) if key else None
                if code==200 and (role!=before or receipt and not prior):
                    self.save_formal_tutorial(account,server,saved,role,(op,*receipt) if receipt and not prior else None)
            except (sqlite3.Error,OSError):
                self.server.runtimes.pop(scope,None)
                return reply(503,code='SAVE_FAILED')
            finally:
                if key:self.server.mutations.pop(key,None)
            return reply(code,result)
        except ValueError as error:return reply(503 if str(error) in ('FORMAL_WORLD_UNAVAILABLE','PROFILE_UNAVAILABLE') else 404,code=str(error))
        except (sqlite3.Error,OSError,KeyError,TypeError):return reply(503,code='PROFILE_UNAVAILABLE')

    def formal_lobby(self,account,server,saved,role):
        if not tutorial_complete(role) and role.get('fd07_tutorial',{}).get('status')!='in_progress':raise ValueError('TUTORIAL_REQUIRED')
        summary=None
        try:
            if not self.server.db.execute('SELECT 1 FROM fw_wallets WHERE player=?',(saved['player_id'],)).fetchone():raise ValueError('WALLET_UNAVAILABLE')
            wallet=self.server.formal_world.profile(account,server)
            summary=dict(available=True,scope='formal',balance=wallet['collection_coin_balance'],codex_ids=wallet['codex_unlocked'],results=[])
        except (ValueError,sqlite3.Error,OSError):pass
        results=[]
        for (body,) in self.server.db.execute('SELECT body FROM fw_results WHERE player=? ORDER BY rowid DESC LIMIT 20',(saved['player_id'],)):
            result=json.loads(body)
            results.append({**{k:result[k] for k in ('match_id','outcome','score','collection_coin_delta')},'state':'committed'})
        if summary is not None:summary['results']=results
        opened=False
        try:opened='M001' in self.server.formal_world.world_progress(account,saved['world_id'])['opened_maps']
        except (ValueError,sqlite3.Error):pass
        ready=opened and bool(self.server.room_bridge and self.server.room_bridge.process.poll() is None)
        view={**role,'server_id':server,'revision':saved['revision'],'onboarding_completion_kind':role.get('fd07_tutorial',{}).get('status','not_started')}
        return dict(scope='formal',server_id=server,profile=view,wallet={'collection_coin':summary['balance'],'revision':saved['revision']} if summary else None,wallet_available=summary is not None,
            development_summary=summary,development_notifications=None,development_map={**MAP_SUMMARY,'scope':'formal','room_preview_available':ready},
            selected_map_id='M001' if opened else None,available_maps=[{**MAP_SUMMARY,'scope':'formal'}] if opened else [],world_summary=None,leaderboard_summary=None,pending_results=results,
            match_access={'allowed':False,'block_reason':'SERVER_CHECK_REQUIRED'},matching_available=False,room_preview_available=ready,
            can_skip=role.get('can_skip',True),training_available=True,progress_revision=role.get('progress_revision',0),features=lobby_features())

    def formal_roles_request(self, data=None):
        path=urlsplit(self.path).path
        if path!='/v1/profile/roles' and not path.startswith('/v1/profile/roles/'):return False
        token=self.headers.get('Authorization','').removeprefix('Bearer ')
        if self.server.auth_sessions.get(self.server.access_sessions.get(token),{}).get('mode')!='wechat-mini':return False
        def respond(status,value=None,code=None):
            self.auth_reply(status,value,code);return True
        account=self.session_token()
        if not account:return respond(401,code=self.server.auth_error(token) or 'SESSION_EXPIRED')
        server=self.server.server_selections.get(account,{}).get('last_server_id')
        if server not in self.server.formal_world.servers:return respond(503,code='FORMAL_WORLD_UNAVAILABLE')
        world=self.server.formal_world.world(server)
        try:
            if data is None:
                if path=='/v1/profile/roles':
                    query=parse_qs(urlsplit(self.path).query,keep_blank_values=True,max_num_fields=1)
                    if set(query)!={'world_id'} or len(query['world_id'])!=1:return respond(400,code='INVALID_ARGUMENT')
                    if query['world_id'][0]!=world:return respond(404,code='WORLD_NOT_FOUND')
                elif urlsplit(self.path).query:return respond(400,code='INVALID_ARGUMENT')
                try:saved=self.server.formal_world.identity_profile(account,server)
                except ValueError as error:
                    if str(error)!='PROFILE_NOT_FOUND':raise
                    return respond(200,{'world_id':world,'profile':None,'roles':[]}) if path=='/v1/profile/roles' else respond(404,code='ROLE_NOT_FOUND')
                role=saved['profile'];profile={**saved,'role_id':role['role_id']}
                if path=='/v1/profile/roles':return respond(200,{'world_id':world,'profile':profile,'roles':[role]})
                if path!='/v1/profile/roles/'+role['role_id']:return respond(404,code='ROLE_NOT_FOUND')
                return respond(200,{'world_id':world,'profile':profile,'role':role})
            if path!='/v1/profile/roles' or urlsplit(self.path).query:return respond(400,code='INVALID_ARGUMENT')
            fields={'world_id','display_name','base_avatar_id'}
            if set(data) not in (fields,fields|{'mutation_id'}) or any(not isinstance(v,str) for v in data.values()):return respond(400,code='INVALID_ARGUMENT')
            if 'mutation_id' in data and not 1<=len(data['mutation_id'])<=64:return respond(400,code='INVALID_ARGUMENT')
            if data['world_id']!=world:return respond(404,code='WORLD_NOT_FOUND')
            if server_catalog()['status'] not in ('normal','busy'):return respond(409,code='SERVER_UNAVAILABLE')
            name,error=self.nickname(data['display_name'])
            if error:return respond(400,code=error)
            if data['base_avatar_id'] not in ('appearance_female_01','appearance_male_01'):return respond(400,code='APPEARANCE_UNAVAILABLE')
            if not os.environ.get('CR_NICKNAME_RULES'):return respond(503,code='NAME_REVIEW_UNAVAILABLE')
            if not nickname_allowed(name):return respond(400,code='NAME_REJECTED')
            return respond(200,self.server.formal_world.create_initial_role(account,server,name,data['base_avatar_id']))
        except NicknameRulesUnavailable:return respond(503,code='NAME_REVIEW_UNAVAILABLE')
        except (OSError,sqlite3.Error):return respond(503,code='PROFILE_UNAVAILABLE')
        except (ValueError,TypeError,KeyError):return respond(400,code='INVALID_ARGUMENT')

    def development_identity_guard(self):
        """Reject platform identities before entering development-only profile handlers."""
        path=urlsplit(self.path).path
        restricted=(path in ('/characters','/v1/profile/roles','/v1/tutorial') or
                    path.startswith(('/character/','/training/','/tutorial/','/lobby/','/v1/profile/roles/','/v1/tutorial/')))
        if not restricted:return False
        token=self.headers.get('Authorization','').removeprefix('Bearer ')
        session=self.server.auth_sessions.get(self.server.access_sessions.get(token),{})
        if session.get('mode')!='wechat-mini':return False
        error=self.server.auth_error(token)
        code=error or 'FORMAL_WORLD_UNAVAILABLE'
        status=401 if error else 503
        if path.startswith('/v1/'):self.auth_reply(status,code=code)
        else:self.reply(status,{'error':code})
        return True

    def session_token(self):
        token=self.headers.get('Authorization', '').removeprefix('Bearer ')
        with self.server.lock:
            if self.server.auth_error(token): return None
        return self.server.accounts.get(token,token)

    def body(self):
        try:
            length=int(self.headers.get('Content-Length','0'))
            if not 0<length<=4096: return None
            self.connection.settimeout(8)
            value=json.loads(self.rfile.read(length))
            return value if isinstance(value,dict) else None
        except (ValueError,OSError): return None

    @staticmethod
    def nickname(value):
        if not isinstance(value,str):return None,'NAME_CHARACTERS'
        name=unicodedata.normalize('NFKC',value).strip()
        if not 2<=len(name)<=10:return None,'NAME_LENGTH' if name else 'NAME_EMPTY'
        if not all(unicodedata.category(c).startswith('L') or unicodedata.category(c)=='Nd' for c in name):return None,'NAME_CHARACTERS'
        return name,None

    def context(self,token,server_id):
        roles=self.server.roles.get((token,server_id),[])
        return {'world_id':'development-main','profile_version':1,'profile':self.server.profiles.get((token,'development-main')),'context_version':'local-context-'+str(len(roles)),'role_capacity':1,'can_create':len(roles)<1,'roles':roles,
          'allowed_appearances':['appearance_female_01','appearance_male_01'],'defaults':{'appearance_id':'appearance_female_01','min_name_length':2,'max_name_length':10}}

    def do_POST(self):
        data=self.body()
        if data is None:return self.reply(400,{'error':'invalid_body'})
        # Session replacement and a business mutation must not interleave.
        with self.server.lock:
            try:return self.dispatch_post(data)
            except NicknameRulesUnavailable:
                return self.auth_reply(503,code='NAME_REVIEW_UNAVAILABLE') if self.path.startswith('/v1/') else self.reply(503,{'error':'NAME_REVIEW_UNAVAILABLE'})

    def auth_reply(self,status,data=None,code=None):
        value={'request_id':'auth-'+secrets.token_hex(8)}
        if code:value.update(code=code,message_key='error.'+code.lower(),retry_after_ms=0)
        else:value.update(server_time=datetime.now(timezone.utc).isoformat().replace('+00:00','Z'),data=data)
        return self.reply(status,value)

    def do_DELETE(self):
        if urlsplit(self.path).path=='/v1/account/deletion-request':
            data=self.body() if self.headers.get('Content-Length','0')!='0' else None
            if data is None and self.headers.get('Content-Length','0')!='0':return self.auth_reply(400,code='INVALID_ARGUMENT')
            with self.server.lock:return self.deletion_request('DELETE',data)
        if urlsplit(self.path).path.startswith(('/v1/match/','/v1/matches/')):
            with self.server.lock:return self.match_request('DELETE',None)
        if self.path!='/v1/auth/session':return self.reply(404,{'error':'not_found'})
        token=self.headers.get('Authorization','').removeprefix('Bearer ')
        with self.server.lock:
            sid=self.server.access_sessions.get(token)
            record=self.server.auth_sessions.get(sid)
            if not record:return self.auth_reply(401,code='SESSION_EXPIRED')
            record['revoked']=True
            return self.auth_reply(200,{'logged_out':True})

    def create_role(self,account,name_value,avatar,context_version=None):
        name,error=self.nickname(name_value)
        if not error and avatar not in ('appearance_female_01','appearance_male_01'):error='APPEARANCE_UNAVAILABLE'
        if not error and (self.server.roles.get((account,'local-1')) or (account,'development-main') in self.server.profiles):error='ROLE_LIMIT'
        if not error and context_version is not None and context_version!=self.context(account,'local-1')['context_version']:error='CONTEXT_CHANGED'
        if not error and not nickname_allowed(name):error='NAME_REJECTED'
        if error:return {'kind':'rejected','error':{'code':error,'retryable':error=='CONTEXT_CHANGED','outcome_unknown':False}}
        role=self.server.role_record(account,name,avatar)
        self.server.roles.setdefault((account,'local-1'),[]).append(role)
        return {'kind':'created','role':role,'context_version':'local-context-1'}

    def tutorial_progress(self,data):
        account=self.session_token()
        if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
        formal=self.is_wechat()
        if formal:
            server,saved,role=self.formal_identity(account)
        else:
            roles=self.server.world_roles(account,'development-main')
            if not roles:return self.auth_reply(404,code='ROLE_NOT_FOUND')
            if len(roles)!=1:return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
            role=roles[0];profile=self.server.profiles.get((account,'development-main'))
            if not profile or profile.get('role_id')!=role['role_id'] or profile.get('player_id')!=role.get('player_id'):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
        value=copy.deepcopy(role.get('fd07_tutorial',{'player_id':role['player_id'],'tutorial_version':'fd07-v1','stage_id':'G01','status':'not_started','revision':0,'updated_at':None}))
        if not isinstance(value,dict) or value.get('player_id')!=role['player_id'] or value.get('tutorial_version')!='fd07-v1' or value.get('stage_id') not in ('G01','G02','G03') or value.get('status') not in ('not_started','in_progress','completed','skipped') or type(value.get('revision')) is not int or value['revision']<0 or value['status']=='completed' and value['stage_id']!='G03':return self.auth_reply(503,code='TUTORIAL_STATE_UNAVAILABLE')
        if value['status']=='not_started':
            if value['stage_id']!='G01' or value['revision']!=0 or value.get('updated_at') is not None:return self.auth_reply(503,code='TUTORIAL_STATE_UNAVAILABLE')
        elif value['revision']<1 or not isinstance(value.get('updated_at'),str) or not value['updated_at']:return self.auth_reply(503,code='TUTORIAL_STATE_UNAVAILABLE')
        if data is None:return self.auth_reply(200,{**value,'training_config':GroupTutorial.config()})
        fields={'tutorial_version','stage_id','status','expected_revision'} if self.path=='/v1/tutorial/progress' else {'tutorial_version'}
        if set(data)!=fields:return self.auth_reply(400,code='INVALID_ARGUMENT')
        if data['tutorial_version']!='fd07-v1':return self.auth_reply(409,code='TUTORIAL_VERSION_UNSUPPORTED')
        if self.path=='/v1/tutorial/progress':
            if data['status']!='completed' or data['stage_id'] not in ('G01','G02','G03') or type(data['expected_revision']) is not int or data['expected_revision']<0:return self.auth_reply(400,code='INVALID_ARGUMENT')
            if data['expected_revision']!=value['revision']:return self.auth_reply(409,code='REVISION_CONFLICT')
            if value['status']!='in_progress' or data['stage_id']!=value['stage_id']:return self.auth_reply(409,code='STAGE_ORDER_INVALID')
            if value['stage_id']=='G03':value['status']='completed'
            else:value['stage_id']='G02' if value['stage_id']=='G01' else 'G03'
        elif self.path=='/v1/tutorial/start':
            if value['status']!='not_started':return self.auth_reply(200,{**value,'training_config':GroupTutorial.config()})
            value['status']='in_progress'
        else:
            if value['status'] in ('completed','skipped'):return self.auth_reply(200,{**value,'training_config':GroupTutorial.config()})
            if not role.get('can_skip',True):return self.auth_reply(409,code='SKIP_NOT_ALLOWED')
            value['status']='skipped'
        value['revision']+=1;value['updated_at']=datetime.now(timezone.utc).isoformat().replace('+00:00','Z')
        old=copy.deepcopy(role.get('fd07_tutorial'));had='fd07_tutorial' in role;role['fd07_tutorial']=value
        try:
            if formal:self.save_formal_tutorial(account,server,saved,role)
            else:self.server.persist()
        except (sqlite3.Error,OSError):
            if had:role['fd07_tutorial']=old
            else:role.pop('fd07_tutorial',None)
            return self.auth_reply(503,code='SAVE_FAILED')
        return self.auth_reply(200,{**value,'training_config':GroupTutorial.config()})

    def dispatch_post(self,data):
        if self.formal_flow_request(data):return
        if self.formal_roles_request(data):return
        if self.development_identity_guard():return
        if urlsplit(self.path).path=='/v1/account/deletion-request':return self.deletion_request('POST',data)
        if urlsplit(self.path).path=='/v1/wishes':
            account=self.session_token()
            if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
            if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
            try:
                if isinstance(data,dict) and 'match_id' in data:
                    c=self.cosmetic_context(account)
                    sql='SELECT 1 FROM result_inbox WHERE match_id=? AND player_id=?' if c['world']=='development-main' else 'SELECT 1 FROM fw_results WHERE match=? AND player=?'
                    if not isinstance(data['match_id'],str) or not self.server.db.execute(sql,(data['match_id'],c['player'])).fetchone():return self.auth_reply(400,code='INVALID_ARGUMENT')
                return self.auth_reply(200,self.server.wishes.submit(account,self.headers.get('Idempotency-Key'),data,time.time()))
            except ValueError as e:return self.auth_reply(429 if str(e)=='WISH_DAILY_LIMIT' else 409 if str(e)=='IDEMPOTENCY_CONFLICT' else 400,code=str(e))
            except sqlite3.Error:return self.auth_reply(503,code='WISH_UNAVAILABLE')

        if urlsplit(self.path).path=='/v1/shop/purchases':return self.shop_request(data)
        if urlsplit(self.path).path=='/v1/feedback':
            account=self.session_token()
            if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
            if urlsplit(self.path).query:return self.auth_reply(400,code='INVALID_ARGUMENT')
            credential=self.headers.get('Authorization','').removeprefix('Bearer ')
            if credential and credential in json.dumps(data):return self.auth_reply(400,code='INVALID_ARGUMENT')
            try:return self.auth_reply(200,self.server.feedback.submit(account,self.headers.get('Idempotency-Key'),data))
            except FeedbackConflict:return self.auth_reply(409,code='IDEMPOTENCY_CONFLICT')
            except ValueError:return self.auth_reply(400,code='INVALID_ARGUMENT')
            except sqlite3.Error:return self.auth_reply(503,code='FEEDBACK_UNAVAILABLE')
        if re.fullmatch(r'/v1/profile/(?:codex|story-triggers)/[A-Za-z0-9_-]+/ack',urlsplit(self.path).path):return self.codex_request(data)
        if urlsplit(self.path).path.startswith('/v1/announcements/'):return self.announcement_request('POST',data)
        if urlsplit(self.path).path.startswith('/v1/notifications/'):return self.notification_request('POST',data)
        if urlsplit(self.path).path.startswith(('/v1/match/','/v1/matches/')):return self.match_request('POST',data)
        if self.path in ('/v1/tutorial/start','/v1/tutorial/progress','/v1/tutorial/skip'):return self.tutorial_progress(data)

        if self.path=='/v1/sessions/enter':
            account=self.session_token()
            if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
            fields={'server_id','role_id','client_build','manifest_version','protocol_version'}
            if set(data) not in (fields,fields|{'recovery_match_id'}) or ('recovery_match_id' in data and (not isinstance(data['recovery_match_id'],str) or not re.fullmatch(r'[a-f0-9-]{36}',data['recovery_match_id']))) or type(data.get('client_build')) is not int or not 1<=data['client_build']<=2147483647 or any(not isinstance(data[k],str) or not 1<=len(data[k])<=128 for k in fields-{'client_build'}):return self.auth_reply(400,code='INVALID_ARGUMENT')
            try:config=bootstrap_config();entry=server_catalog()
            except (OSError,ValueError,TypeError):return self.auth_reply(503,code='BOOTSTRAP_UNAVAILABLE')
            formal=data['server_id'] in self.server.formal_world.servers
            sid=self.server.access_sessions.get(self.headers.get('Authorization','').removeprefix('Bearer '))
            if not formal and self.server.auth_sessions.get(sid,{}).get('mode')=='wechat-mini':return self.auth_reply(404,code='SERVER_NOT_FOUND')
            saved_profile=None
            if formal:
                try:saved_profile=self.server.formal_world.identity_profile(account,data['server_id'])
                except ValueError as error:return self.auth_reply(404,code='PROFILE_NOT_FOUND') if str(error)=='PROFILE_NOT_FOUND' else self.auth_reply(503,code='PROFILE_UNAVAILABLE')
                except (sqlite3.Error,OSError,TypeError,KeyError):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
                entry={**entry,'server_id':data['server_id'],'world_id':saved_profile['world_id']}
            if data['server_id']!=entry['server_id']:return self.auth_reply(404,code='SERVER_NOT_FOUND')
            if entry['status'] not in ('normal','busy'):return self.auth_reply(409,code='SERVER_UNAVAILABLE')
            if formal:
                role=saved_profile['profile']
                if not isinstance(role,dict) or role.get('role_id')!=data['role_id']:return self.auth_reply(404,code='ROLE_NOT_FOUND')
                role={**role,'world_id':saved_profile['world_id'],'player_id':saved_profile['player_id']}
                profile={**saved_profile,'role_id':role['role_id']}
            else:
                role=next((r for r in self.server.roles.get((account,data['server_id']),[]) if r['role_id']==data['role_id']),None)
                if not role:return self.auth_reply(404,code='ROLE_NOT_FOUND')
                profile=self.server.profiles.get((account,entry['world_id']))
            if not profile or profile.get('role_id')!=role['role_id'] or profile.get('player_id')!=role.get('player_id') or role.get('world_id')!=entry['world_id'] or profile.get('world_id')!=entry['world_id'] or type(profile.get('revision')) is not int or profile['revision']<1 or not isinstance(role.get('display_name'),str) or not isinstance(role.get('appearance'),dict):return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
            current=None;recovery=None;match_known=False
            if self.server.room_bridge:
                try:
                    status=self.server.room_bridge.call('entry',player=role['player_id'])
                    current=status['active'];match_known=True
                    if formal and current is None and self.server.db.execute("SELECT 1 FROM fw_eligibility e JOIN fw_starts s ON s.match=e.match WHERE e.account=? AND s.state='started' LIMIT 1",(account,)).fetchone():return self.auth_reply(503,code='MATCH_STATUS_UNAVAILABLE')
                    if current and current.get('world_id')!=entry['world_id']:return self.auth_reply(409,code='ACTIVE_MATCH_CONFLICT')
                    if data.get('recovery_match_id'):
                        try:recovery=self.server.room_bridge.call('entry',player=role['player_id'],match=data['recovery_match_id'])['recovery']
                        except RoomError as error:
                            if str(error)!='ROOM_NOT_FOUND':raise
                            saved=self.server.formal_world.result(data['recovery_match_id'],role['player_id']) if formal else self.server.result_inbox.read(data['recovery_match_id'],role['player_id'])
                            if saved:recovery={'status':'finished','match_id':data['recovery_match_id'],'world_id':entry['world_id']}
                        if recovery and recovery.get('world_id')!=entry['world_id']:return self.auth_reply(409,code='ACTIVE_MATCH_CONFLICT')
                except (RoomError,OSError,ValueError,KeyError,TypeError,sqlite3.Error):return self.auth_reply(503,code='MATCH_STATUS_UNAVAILABLE')
            if (formal or data.get('recovery_match_id')) and not match_known:return self.auth_reply(503,code='MATCH_STATUS_UNAVAILABLE')
            minimum=max(entry['min_client_build'],config['min_client_build'])
            resource_compatible=data['manifest_version']==config['manifest_version'];previous_match_absent=False
            if not resource_compatible and self.server.room_bridge:
                try:
                    previous_match_absent=current is None or current.get('status') in ('finished','abandoned','cancelled','expired','failed','inactive')
                    previous=data['manifest_version']
                    if previous=='local-bundled-v1':previous_content=previous
                    else:
                        if not re.fullmatch(r'[A-Za-z0-9_-][A-Za-z0-9_.-]{0,127}',previous):raise ValueError()
                        file=Path(os.environ['CR_CONTENT_MANIFEST_DIR'])/(previous+'.json')
                        if file.is_symlink() or file.stat().st_size>4*1024*1024:raise ValueError()
                        release=json.loads(file.read_text(encoding='utf-8'))
                        if release['manifest_version']!=previous or release['protocol_version']!=data['protocol_version'] or release['rules_version']!='fd1-baseline-1':raise ValueError()
                        previous_content=release['content_version']
                    resource_compatible=bool(current and current.get('status') in ('waiting','assigned','loading','ready','started') and current.get('content_version')==previous_content and current.get('protocol_version')==data['protocol_version'] and current.get('rules_version')=='fd1-baseline-1')
                except (OSError,ValueError,KeyError,TypeError,AttributeError,RuntimeError):resource_compatible=False
            if data['client_build']<minimum or not resource_compatible or data['protocol_version']!='local-test-v0':
                return self.auth_reply(200,{'entry_state':'update_required','required_client_build':minimum,'manifest_version':config['manifest_version'],'protocol_version':'local-test-v0','previous_match_absent':previous_match_absent})
            record=routing_tutorial(role)
            state=('completed' if record.get('status') in ('completed','skipped') else record.get('status')) if isinstance(record,dict) else role.get('onboarding_state')
            checkpoint=record.get('stage_id') if isinstance(record,dict) else role.get('onboarding_checkpoint')
            if state not in ('not_started','in_progress','completed') or not isinstance(checkpoint,str) or not checkpoint:return self.auth_reply(503,code='PROFILE_UNAVAILABLE')
            destination='lobby' if state=='completed' else 'tutorial'
            if recovery and recovery.get('status')=='finished':destination='result'
            if current and (current.get('status') in ('waiting','assigned','loading','ready') or current.get('status')=='started' and current.get('alive') is True):destination='reconnect'
            summary=None
            try:
                if formal:
                    wallet_profile=self.server.formal_world.profile(account,data['server_id'])
                    rows=self.server.db.execute('SELECT match,body FROM fw_outbox WHERE player=? ORDER BY rowid DESC LIMIT 20',(role['player_id'],)).fetchall()
                    summary={'balance':wallet_profile['collection_coin_balance'],'codex_ids':wallet_profile['codex_unlocked'],'results':[{'match_id':m,'state':'committed',**json.loads(body)['result']} for m,body in rows]}
                else:
                    summary=self.server.development_settlement.lobby_summary(role['player_id'])
                    read={r[0] for r in self.server.db.execute('SELECT match_id FROM development_notification_reads WHERE player_id=?',(role['player_id'],))}
                    summary['results']=[r for r in summary['results'] if r['state']=='pending' or r['match_id'] not in read]
                    for result in summary['results']:
                        if result['state']=='pending':result['collection_coin_delta']=None
            except (sqlite3.Error,OSError,ValueError,TypeError,KeyError):summary=None
            return self.auth_reply(200,{'entry_state':destination,'profile_revision':profile['revision'],
                'player_snapshot':{'role_id':role['role_id'],'player_id':role['player_id'],'world_id':role['world_id'],'display_name':role['display_name'],'appearance':role['appearance'],
                                   'coins':summary['balance'] if summary else None,'wallet_available':summary is not None,'codex_summary':summary['codex_ids'] if summary else None,'codex_available':summary is not None},
                'tutorial_state':{'state':state,'checkpoint_id':checkpoint,'revision':role.get('progress_revision',0)},
                'selected_server':{k:entry[k] for k in ('server_id','world_id')},'active_match':current,'pending_results':summary['results'] if summary else [],
                'recovery_match_id':recovery['match_id'] if destination=='result' else None,
                'match_status_available':match_known,'results_available':summary is not None,'matching_available':False})
        if self.path=='/v1/profile/roles':
            account=self.session_token()
            if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')))
            if set(data) not in ({'world_id','display_name','base_avatar_id'},{'world_id','display_name','base_avatar_id','mutation_id'}) or any(not isinstance(v,str) for v in data.values()):return self.auth_reply(400,code='INVALID_ARGUMENT')
            if 'mutation_id' not in data:data={**data,'mutation_id':hashlib.sha256(json.dumps(data,sort_keys=True,ensure_ascii=True).encode()).hexdigest()}
            if not 1<=len(data['mutation_id'])<=64:return self.auth_reply(400,code='INVALID_ARGUMENT')
            if data['world_id']!='development-main':return self.auth_reply(404,code='WORLD_NOT_FOUND')
            try:entry=server_catalog()
            except (OSError,ValueError,TypeError):return self.auth_reply(503,code='SERVER_CATALOG_UNAVAILABLE')
            if entry['status'] not in ('normal','busy'):return self.auth_reply(409,code='SERVER_UNAVAILABLE')
            key=(account,data['world_id'],self.path,data['mutation_id']);payload=json.dumps(data,sort_keys=True,ensure_ascii=False)
            prior=self.server.mutations.get(key)
            if prior:
                if prior[0]!=payload:return self.auth_reply(409,code='MUTATION_PAYLOAD_MISMATCH')
                return self.auth_reply(200,prior[1])
            before_roles=copy.deepcopy(self.server.roles);before_mutations=copy.deepcopy(self.server.mutations)
            result=self.create_role(account,data['display_name'],data['base_avatar_id'])
            if result['kind']=='created':
                role=result['role'];result['profile']={'player_id':role['player_id'],'world_id':role['world_id'],'role_id':role['role_id'],'revision':1,'created_at':role['created_at'],'default_entitlements':['local-initial']}
            self.server.mutations[key]=(payload,copy.deepcopy(result))
            try:self.server.persist()
            except (sqlite3.Error,OSError):
                self.server.roles=before_roles;self.server.mutations=before_mutations
                return self.auth_reply(503,code='SAVE_FAILED')
            return self.auth_reply(200,result)

        if self.path=='/v1/servers/enter':
            account=self.session_token()
            if not account:return self.auth_reply(401,code=self.server.auth_error(self.headers.get('Authorization','').removeprefix('Bearer ')) or 'SESSION_EXPIRED')
            if set(data)!={'server_id','client_build'} or type(data.get('client_build')) is not int or not 1<=data['client_build']<=2147483647:return self.auth_reply(400,code='INVALID_ARGUMENT')
            try:
                sid=self.server.access_sessions.get(self.headers.get('Authorization','').removeprefix('Bearer '))
                entries=self.server.visible_servers(account,self.server.auth_sessions.get(sid,{}).get('mode','local-test'))
            except (OSError,ValueError,TypeError):return self.auth_reply(503,code='SERVER_CATALOG_UNAVAILABLE')
            entry=next((e for e in entries if e['server_id']==data['server_id']),None)
            if entry is None:return self.auth_reply(404,code='SERVER_NOT_FOUND')
            if entry['status'] not in ('normal','busy'):return self.auth_reply(409,code='SERVER_UNAVAILABLE')
            if data['client_build']<entry['min_client_build']:return self.auth_reply(409,code='CLIENT_UPGRADE_REQUIRED')
            try:resume=self.server.resume_server(account)
            except (ValueError,RuntimeError,RoomError,sqlite3.Error):return self.auth_reply(503,code='MATCH_STATUS_UNAVAILABLE')
            if resume and resume!=entry['server_id']:return self.auth_reply(409,code='ACTIVE_MATCH_REQUIRES_RETURN')
            old=self.server.server_selections.get(account)
            self.server.server_selections[account]={'account_id':account,'last_server_id':entry['server_id'],'last_world_id':entry['world_id'],'updated_at':datetime.now(timezone.utc).isoformat().replace('+00:00','Z')}
            try:self.server.persist()
            except (sqlite3.Error,OSError):
                if old is None:self.server.server_selections.pop(account,None)
                else:self.server.server_selections[account]=old
                return self.auth_reply(503,code='SAVE_FAILED')
            return self.auth_reply(200,{k:entry[k] for k in ('server_id','world_id')})
        if self.path in ('/dev/login','/v1/auth/desktop/register','/v1/auth/desktop/login','/v1/auth/refresh','/v1/auth/mini-session','/characters','/character/enter','/lobby/prepare'):
            try:maintenance=bootstrap_config()['maintenance']['enabled']
            except (OSError,ValueError,TypeError):return self.auth_reply(503,code='BOOTSTRAP_UNAVAILABLE') if self.path.startswith('/v1/auth/') else self.reply(503,{'error':'BOOTSTRAP_UNAVAILABLE'})
            if maintenance:return self.auth_reply(503,code='SERVER_MAINTENANCE') if self.path.startswith('/v1/auth/') else self.reply(503,{'error':'SERVER_MAINTENANCE'})
        if self.path in ('/character/context','/characters','/character/enter'):
            try:entry=server_catalog()
            except (OSError,ValueError,TypeError):return self.reply(503,{'error':'SERVER_CATALOG_UNAVAILABLE'})
            if entry['status'] not in ('normal','busy'):return self.reply(409,{'error':'SERVER_UNAVAILABLE'})
        if self.path in ('/v1/auth/desktop/register','/v1/auth/desktop/login'):
            if self.server.desktop_accounts is None:return self.auth_reply(503,code='DESKTOP_AUTH_UNAVAILABLE')
            if data.get('agreement_version')!='desktop-private-v1':return self.auth_reply(409,code='AGREEMENT_REQUIRED')
            try:
                source=self.client_address[0]
                if source in ('127.0.0.1','::1'):
                    forwarded=self.headers.get('X-Forwarded-For','').split(',')[-1].strip()
                    try:source=str(ipaddress.ip_address(forwarded))
                    except ValueError:pass
                if self.path.endswith('/register'):
                    account=self.server.desktop_accounts.register(data.get('username'),data.get('password'),data.get('invite_code'),source)
                else:
                    account=self.server.desktop_accounts.login(data.get('username'),data.get('password'),source)
            except AccountError as exc:
                code=str(exc)
                return self.auth_reply(429 if code=='RATE_LIMITED' else 401 if code=='INVALID_CREDENTIALS' else 400,code=code)
            except (sqlite3.Error,OSError):return self.auth_reply(503,code='DESKTOP_AUTH_UNAVAILABLE')
            with self.server.lock:
                if sum(r['expires']>self.server.auth_clock() for r in self.server.auth_sessions.values())>=1000:return self.auth_reply(429,code='SESSION_LIMIT')
                old=self.server.agreements.get(account)
                self.server.agreements[account]={'terms':'local-test-v1','privacy':'local-test-v1'}
                try:self.server.persist()
                except (sqlite3.Error,OSError):
                    if old is None:self.server.agreements.pop(account,None)
                    else:self.server.agreements[account]=old
                    return self.auth_reply(503,code='SAVE_FAILED')
                sid=secrets.token_urlsafe(24)
                self.server.auth_sessions[sid]={'account':account,'expires':self.server.auth_clock()+604800,'revoked':False,'mode':'local-test'}
                self.server.current_sessions[account]=sid
                return self.auth_reply(200,self.server.issue_access(sid))
        if self.path=='/v1/auth/mini-session':
            try:
                config=wechat_configuration()
                if type(data.get('client_build')) is not int or data['client_build']<1:return self.auth_reply(400,code='INVALID_ARGUMENT')
                if data['client_build']<bootstrap_config()['min_client_build']:return self.auth_reply(409,code='CLIENT_UPDATE_REQUIRED')
                if data.get('agreement_versions')!=config['agreement_versions']:return self.auth_reply(409,code='AGREEMENT_REQUIRED')
                if sum(r['expires']>self.server.auth_clock() for r in self.server.auth_sessions.values())>=1000:return self.auth_reply(429,code='SESSION_LIMIT')
                account=wechat_exchange(config,data.get('platform_code'))
            except WechatAuthError as error:return self.auth_reply(error.status,code=error.code)
            old=self.server.agreements.get(account)
            self.server.agreements[account]=copy.deepcopy(config['agreement_versions'])
            try:self.server.persist()
            except (sqlite3.Error,OSError):
                if old is None:self.server.agreements.pop(account,None)
                else:self.server.agreements[account]=old
                return self.auth_reply(503,code='SAVE_FAILED')
            sid=secrets.token_urlsafe(24)
            self.server.auth_sessions[sid]={'account':account,'expires':self.server.auth_clock()+604800,'revoked':False,'mode':'wechat-mini'}
            self.server.current_sessions[account]=sid
            return self.auth_reply(200,self.server.issue_access(sid))
        if self.path=='/v1/auth/refresh':
            token=data.get('refresh_token')
            if not isinstance(token,str) or not 1<=len(token)<=256:return self.auth_reply(401,code='SESSION_EXPIRED')
            digest=hashlib.sha256(token.encode()).hexdigest();sid=self.server.refresh_sessions.get(digest);record=self.server.auth_sessions.get(sid)
            if not record or record['revoked'] or record['expires']<=self.server.auth_clock():return self.auth_reply(401,code='SESSION_EXPIRED')
            if self.server.current_sessions.get(record['account'])!=sid:return self.auth_reply(401,code='SESSION_REPLACED')
            del self.server.refresh_sessions[digest]
            return self.auth_reply(200,self.server.issue_access(sid))
        if self.path=='/v1/account/agreements':
            account=self.session_token()
            if not account:return self.auth_reply(401,code='SESSION_EXPIRED')
            accepted={'terms':'local-test-v1','privacy':'local-test-v1'}
            sid=self.server.access_sessions.get(self.headers.get('Authorization','').removeprefix('Bearer '))
            if self.server.auth_sessions.get(sid,{}).get('mode')=='wechat-mini':
                try:accepted=wechat_configuration()['agreement_versions']
                except WechatAuthError as error:return self.auth_reply(error.status,code=error.code)
            if data.get('agreement_versions')!=accepted:return self.auth_reply(409,code='AGREEMENT_REQUIRED')
            old=self.server.agreements.get(account);self.server.agreements[account]=accepted
            try:self.server.persist()
            except (sqlite3.Error,OSError):
                if old is None:self.server.agreements.pop(account,None)
                else:self.server.agreements[account]=old
                return self.auth_reply(503,code='SAVE_FAILED')
            return self.auth_reply(200,{'agreement_versions':accepted})
        bearer=self.headers.get('Authorization','').removeprefix('Bearer ')
        if bearer and self.server.auth_error(bearer)=='SESSION_REPLACED':return self.reply(401,{'error':'SESSION_REPLACED'})
        if self.path.startswith('/training/'):
            account=self.session_token()
            if account is None:return self.reply(401,{'error':'AUTH_EXPIRED'})
            if data.get('tutorial_version')!='1.0' or data.get('rules_version','legacy-six') not in ('legacy-six','fd07-v1'):return self.reply(409,{'error':'VERSION_CHANGED'})
            server_id=data.get('server_id');role_id=data.get('role_id')
            if not isinstance(server_id,str) or not isinstance(role_id,str):return self.reply(400,{'error':'invalid_body'})
            with self.server.lock:
                role=next((r for r in self.server.roles.get((account,server_id),[]) if r['role_id']==role_id),None)
                if not role:return self.reply(404,{'error':'ROLE_NOT_FOUND'})
                before_roles=copy.deepcopy(self.server.roles);before_mutations=copy.deepcopy(self.server.mutations)
                try:
                    code,result=self.training(data,account,server_id,role)
                    if self.server.roles!=before_roles or self.server.mutations!=before_mutations:self.server.persist()
                except (sqlite3.Error,OSError):
                    self.server.roles=before_roles;self.server.mutations=before_mutations;self.server.runtimes.pop((account,server_id,role_id),None)
                    return self.reply(503,{'error':'SAVE_FAILED'})
                return self.reply(code,result)
        if self.path in ('/tutorial/open','/tutorial/skip','/tutorial/status','/lobby/open','/lobby/prepare','/lobby/campaign','/lobby/ranking'):
            token=self.session_token()
            if not token:return self.reply(401,{'error':'session_expired'})
            server_id=data.get('server_id');role_id=data.get('role_id')
            if not isinstance(server_id,str) or not isinstance(role_id,str):return self.reply(400,{'error':'invalid_body'})
            with self.server.lock:
                role=next((r for r in self.server.roles.get((token,server_id),[]) if r['role_id']==role_id),None)
                if role is None:return self.reply(404,{'error':'ROLE_NOT_FOUND'})
                if self.path in ('/lobby/prepare','/lobby/campaign','/lobby/ranking'):
                    if not tutorial_complete(role):return self.reply(409,{'error':'tutorial_required'})
                    if any(not isinstance(data.get(k),str) or not 1<=len(data[k])<=64 for k in ('page_instance_id','request_id')):return self.reply(400,{'error':'invalid_scope'})
                    scope={k:data[k] for k in ('server_id','role_id','page_instance_id','request_id')}
                    if self.path=='/lobby/prepare':return self.reply(200,{**scope,'kind':'blocked','code':'MODE_LOCKED','message':'正式匹配服务尚未接入。'})
                    return self.reply(200,{**scope,**self.live_lobby_summary('ranking' if self.path=='/lobby/ranking' else 'campaign',role_id)})
                view_role=copy.deepcopy(role)
                if isinstance(routing_tutorial(role),dict):view_role['onboarding_completion_kind']=role['fd07_tutorial']['status']
                snapshot={'role':view_role,'can_skip':role.get('can_skip',True),'training_available':True,'progress_revision':role.get('progress_revision',0),'completion_kind':role.get('onboarding_completion_kind',''),'matching_available':False}
                if self.path=='/tutorial/open':return self.reply(200,snapshot)
                if self.path=='/lobby/open':
                    if not tutorial_complete(role) and role.get('fd07_tutorial',{}).get('status')!='in_progress':return self.reply(409,{'error':'tutorial_required'})
                    snapshot['features']=lobby_features()
                    return self.reply(200,snapshot)
                mid=data.get('mutation_id')
                if not isinstance(mid,str) or not 1<=len(mid)<=64:return self.reply(400,{'error':'invalid_mutation'})
                key=(token,server_id,role_id,'tutorial-skip',mid)
                prior=self.server.mutations.get(key)
                if self.path=='/tutorial/status':return self.reply(200,{'kind':'committed','result':prior[1]} if prior else {'kind':'not_received'})
                payload=json.dumps(data,sort_keys=True,ensure_ascii=False)
                if prior:
                    if payload!=prior[0]:return self.reply(409,{'error':'mutation_payload_mismatch'})
                    return self.reply(200,prior[1])
                if not role.get('can_skip',True):return self.reply(409,{'error':'SKIP_NOT_ALLOWED'})
                if type(data.get('expected_revision')) is not int or data['expected_revision']!=role.get('progress_revision',0):return self.reply(409,{'error':'REVISION_CONFLICT'})
                role['onboarding_state']='completed'
                if role.get('onboarding_completion_kind')!='finished':role['onboarding_completion_kind']='skipped'
                role['progress_revision']=role.get('progress_revision',0)+1
                result={'kind':'committed','completion_kind':role['onboarding_completion_kind'],'progress_revision':role['progress_revision']}
                self.server.mutations[key]=(payload,result)
                self.server.persist()
                return self.reply(200,result)
        if self.path=='/character/context':
            token=self.session_token();server_id=data.get('server_id')
            if not token:return self.reply(401,{'error':'session_expired'})
            if server_id!='local-1':return self.reply(404,{'error':'server_not_found'})
            handle=secrets.token_urlsafe(24)
            with self.server.lock:
                self.server.leases[handle]=(token,server_id,time.time()+600)
                result=copy.deepcopy(self.context(token,server_id))
            result.update(session_handle=handle,recovery_version=1,account_scope=token)
            return self.reply(200,result)
        if self.path=='/character/operation-status':
            account=self.session_token()
            if not account:return self.reply(401,{'error':'session_expired'})
            server_id=data.get('server_id');operation=data.get('operation');mutation=data.get('mutation_id')
            if server_id!='local-1':return self.reply(404,{'error':'server_not_found'})
            if operation not in ('create','enter') or not isinstance(mutation,str) or not 1<=len(mutation)<=64:return self.reply(400,{'error':'invalid_operation'})
            path='/characters' if operation=='create' else '/character/enter'
            with self.server.lock:
                prior=self.server.mutations.get((account,server_id,path,mutation))
                result={'kind':'committed','result':copy.deepcopy(prior[1])} if prior else {'kind':'not_received'}
            return self.reply(200,{**result,'server_id':server_id,'operation':operation,'mutation_id':mutation})
        if self.path in ('/characters','/character/enter'):
            token=self.session_token()
            if not token:return self.reply(401,{'error':'session_expired'})
            handle=data.get('session_handle');server_id=data.get('server_id')
            if not isinstance(handle,str) or server_id!='local-1':return self.reply(400,{'error':'invalid_scope'})
            mutation=data.get('mutation_id')
            if not isinstance(mutation,str) or not 1<=len(mutation)<=64:return self.reply(400,{'error':'invalid_mutation'})
            version=data.get('recovery_version')
            if version is not None and (type(version) is not int or version!=1):return self.reply(400,{'error':'invalid_recovery_version'})
            fields=('context_version','appearance_id','normalized_name') if self.path=='/characters' else ('role_id',)
            if version==1 and any(not isinstance(data.get(field),str) for field in fields):return self.reply(400,{'error':'invalid_business_payload'})
            business={k:data[k] for k in ('server_id','recovery_version','mutation_id')+fields} if version==1 else data
            key=(token,server_id,self.path,mutation);payload=json.dumps(business,sort_keys=True,ensure_ascii=False)
            with self.server.lock:
                lease=self.server.leases.get(handle)
                if not lease or lease!=(token,server_id,lease[2]) or lease[2]<=time.time():return self.reply(409,{'error':'SESSION_EXPIRED'})
                prior=self.server.mutations.get(key)
                if prior:
                    if prior[0]!=payload:return self.reply(409,{'error':'mutation_payload_mismatch'})
                    return self.reply(200,prior[1])
                before_roles=copy.deepcopy(self.server.roles);before_mutations=copy.deepcopy(self.server.mutations)
                roles=self.server.roles.setdefault((token,server_id),[])
                if self.path=='/characters':
                    result=self.create_role(token,data.get('normalized_name',''),data.get('appearance_id'),data['context_version'] if version==1 else None)
                else:
                    role=next((r for r in roles if r['role_id']==data.get('role_id')),None)
                    result={'kind':'entered','entry':{'server_id':server_id,'role_id':role['role_id'],'destination':'tutorial' if role['onboarding_state']!='completed' else 'lobby','checkpoint_id':role['onboarding_checkpoint'],'navigation_id':'local-nav-'+secrets.token_hex(5)}} if role else {'kind':'rejected','error':{'code':'ROLE_NOT_FOUND','retryable':False,'outcome_unknown':False}}
                self.server.mutations[key]=(payload,copy.deepcopy(result))
                try:self.server.persist()
                except (sqlite3.Error,OSError):
                    self.server.roles=before_roles;self.server.mutations=before_mutations
                    return self.reply(503,{'error':'SAVE_FAILED'})
                return self.reply(200,result)
        if self.path != '/dev/login':return self.reply(404, {'error': 'not_found'})
        if data.get('acknowledge_test_mode') is not True:return self.reply(400, {'error': 'test_ack_required'})
        if data.get('policy_version') != 'local-test-v1':
            return self.reply(409, {'error': 'policy_version_changed'})
        token = secrets.token_urlsafe(32)
        resume=data.get('resume_key')
        if resume is not None and (not isinstance(resume,str) or len(resume)!=64 or any(c not in '0123456789abcdef' for c in resume)):return self.reply(400,{'error':'invalid_resume_key'})
        account=hashlib.sha256(resume.encode()).hexdigest() if resume else token
        with self.server.lock:
            now = self.server.auth_clock()
            # Keep expired access metadata for logout/replacement until its session expires.
            expired={sid for sid,r in self.server.auth_sessions.items() if r['expires']<=now}
            for sid in expired:self.server.auth_sessions.pop(sid,None)
            self.server.current_sessions={k:v for k,v in self.server.current_sessions.items() if v not in expired}
            self.server.refresh_sessions={k:v for k,v in self.server.refresh_sessions.items() if v not in expired}
            for access,sid in list(self.server.access_sessions.items()):
                if sid in expired:
                    self.server.access_sessions.pop(access,None);self.server.sessions.pop(access,None);self.server.accounts.pop(access,None)
            if len(self.server.auth_sessions) >= 1000:
                return self.reply(429, {'error': 'session_limit'})
            old_agreements=self.server.agreements.get(account)
            self.server.agreements[account]={'terms':'local-test-v1','privacy':'local-test-v1'}
            try:self.server.persist()
            except (sqlite3.Error,OSError):
                if old_agreements is None:self.server.agreements.pop(account,None)
                else:self.server.agreements[account]=old_agreements
                return self.reply(503,{'error':'SAVE_FAILED'})
            sid=secrets.token_urlsafe(24)
            self.server.auth_sessions[sid]={'account':account,'expires':now+604800,'revoked':False}
            self.server.current_sessions[account]=sid
            result=self.server.issue_access(sid)
        self.reply(200,result)

    def save_group(self,role,runtime,status):
        previous=role.get('fd07_tutorial',{})
        if previous.get('status') in ('completed','skipped'):return
        revision=previous.get('revision',0)+1
        role['fd07_tutorial']={'player_id':role['player_id'],'tutorial_version':'fd07-v1','stage_id':runtime.stage_id,'status':status,'revision':revision,'updated_at':datetime.now(timezone.utc).isoformat().replace('+00:00','Z')}
        runtime.record_revision=revision;role['progress_revision']=role.get('progress_revision',0)+1

    def training(self,data,account,server_id,role):
        scope=(account,server_id,role['role_id']);current=self.server.runtimes.get(scope)
        if self.path=='/training/open':
            danger_version=data.get('danger_version',0)
            if type(danger_version) is not int or danger_version not in (0,1) or (danger_version==1 and data.get('rules_version')!='fd07-v1'):return 409,{'error':'VERSION_CHANGED'}
            open_id=data.get('open_id')
            if not isinstance(open_id,str) or not 1<=len(open_id)<=64:return 400,{'error':'invalid_open_id'}
            if not current or current[0]!=open_id:
                try:runtime=(GroupTutorial if data.get('rules_version')=='fd07-v1' else TutorialSimulation)(role,self.server.clock(),data.get('replay') is True)
                except ValueError:return 409,{'error':'CHECKPOINT_UNKNOWN'}
                runtime.danger_version=danger_version
                self.server.runtimes[scope]=(open_id,runtime)
            else:runtime=current[1]
            if getattr(runtime,'danger_version',0)!=danger_version:return 409,{'error':'VERSION_CHANGED'}
            if getattr(runtime,'rules_version','legacy-six')!=data.get('rules_version','legacy-six'):return 409,{'error':'VERSION_CHANGED'}
            if isinstance(runtime,GroupTutorial) and not runtime.replay and ('fd07_tutorial' not in role or role['fd07_tutorial'].get('status')=='not_started'):
                self.save_group(role,runtime,'in_progress')
            return 200,runtime.snapshot(role.get('progress_revision',0))
        mid=data.get('mutation_id');key=scope+('training-save',mid) if isinstance(mid,str) else None
        if self.path=='/training/status':
            if key is None:return 400,{'error':'invalid_mutation'}
            prior=self.server.mutations.get(key)
            return 200,{'kind':'committed','result':prior[1]} if prior else {'kind':'not_received'}
        if self.path=='/training/save':
            if key is None or not 1<=len(mid)<=64:return 400,{'error':'invalid_mutation'}
            payload=json.dumps(data,sort_keys=True,ensure_ascii=False);prior=self.server.mutations.get(key)
            if prior:return (200,prior[1]) if prior[0]==payload else (409,{'error':'mutation_payload_mismatch'})
        if not current or data.get('runtime_id')!=current[1].runtime_id:return 409,{'error':'ENTRY_EXPIRED'}
        runtime=current[1]
        grouped=isinstance(runtime,GroupTutorial)
        if getattr(runtime,'rules_version','legacy-six')!=data.get('rules_version','legacy-six'):return 409,{'error':'VERSION_CHANGED'}
        if grouped and not runtime.replay and role.get('fd07_tutorial',{}).get('revision',0)!=runtime.record_revision:return 409,{'error':'REVISION_CONFLICT'}
        if self.path=='/training/action':
            if getattr(runtime,'danger_version',0)!=data.get('danger_version',0):return 409,{'error':'VERSION_CHANGED'}
            seq=data.get('seq');command=data.get('command');x=data.get('x',0);y=data.get('y',0)
            if type(seq) is not int or command not in (('move','interact','attack','pause','resume','retry','map') if grouped else ('move','interact','attack','pause','resume','retry')) or type(x) not in (int,float) or type(y) not in (int,float) or not math.isfinite(x) or not math.isfinite(y):return 400,{'error':'invalid_intent'}
            payload=json.dumps(data,sort_keys=True)
            if seq==runtime.seq and payload==runtime.previous_payload:return 200,runtime.previous_reply
            if seq!=runtime.seq+1:return 409,{'error':'SEQUENCE_CONFLICT'}
            version=data.get('motion_version',1);frames=data.get('inputs')
            if type(version) is not int or version not in (1,2):return 400,{'error':'invalid_motion_version'}
            if version==2:
                if not isinstance(frames,list) or len(frames)>30:return 400,{'error':'invalid_inputs'}
                for index,frame in enumerate(frames):
                    if not isinstance(frame,dict) or type(frame.get('seq')) is not int or frame['seq']!=runtime.input_ack+index+1:return 400,{'error':'invalid_input_sequence'}
                    if any(type(frame.get(axis)) not in (int,float) or not math.isfinite(frame[axis]) for axis in ('x','y')):return 400,{'error':'invalid_input_vector'}
            previous_stage=runtime.stage_id if grouped else None
            previous_learned=list(runtime.learned)
            if version==2:runtime.fixed_action(self.server.clock(),command,frames)
            else:runtime.tick(self.server.clock(),command,x,y)
            runtime.seq=seq
            if grouped:
                if not runtime.replay and (previous_stage!=runtime.stage_id or runtime.complete):self.save_group(role,runtime,'completed' if runtime.complete else 'in_progress')
            elif previous_learned!=runtime.learned:
                if not runtime.replay:
                    role['learned_steps']=list(runtime.learned);role['training_step']=runtime.step;role['onboarding_checkpoint']='tutorial_step_'+str(runtime.step)
                    if role.get('onboarding_state')!='completed':role['onboarding_state']='in_progress'
                    role['progress_revision']=role.get('progress_revision',0)+1
            result=runtime.snapshot(role.get('progress_revision',0));runtime.previous_payload=payload;runtime.previous_reply=copy.deepcopy(result)
            return 200,result
        if self.path=='/training/save':
            kind=data.get('kind')
            if kind not in ('checkpoint','finished','skipped'):return 400,{'error':'invalid_kind'}
            if kind=='skipped' and not role.get('can_skip',True):return 409,{'error':'SKIP_NOT_ALLOWED'}
            if type(data.get('expected_revision')) is not int or data.get('expected_revision')!=role.get('progress_revision',0):return 409,{'error':'REVISION_CONFLICT'}
            if kind=='finished' and not runtime.complete:return 409,{'error':'TRAINING_NOT_FINISHED'}
            runtime.paused=True
            if grouped:
                if not runtime.replay and kind=='skipped':self.save_group(role,runtime,'skipped')
                result={'kind':'committed','completion_kind':role.get('fd07_tutorial',{}).get('status',''),'progress_revision':role.get('progress_revision',0),'learned_steps':list(runtime.learned)}
                self.server.mutations[key]=(payload,copy.deepcopy(result));return 200,result
            if not runtime.replay or kind=='finished':role['learned_steps']=list(runtime.learned);role['training_step']=runtime.step
            if kind in ('finished','skipped'):
                role['onboarding_state']='completed'
                if role.get('onboarding_completion_kind')!='finished':role['onboarding_completion_kind']=kind
            elif role.get('onboarding_state')!='completed':role['onboarding_state']='in_progress'
            role['progress_revision']=role.get('progress_revision',0)+1
            result={'kind':'committed','completion_kind':role.get('onboarding_completion_kind',''),'progress_revision':role['progress_revision'],'learned_steps':role.get('learned_steps',[])}
            self.server.mutations[key]=(payload,copy.deepcopy(result));return 200,result
        return 404,{'error':'not_found'}

if __name__ == '__main__':
    print('Local test API: http://127.0.0.1:8787 (Ctrl+C to stop)', flush=True)
    with LocalServer(state_path=os.environ.get('CR_TEST_STATE')) as server:
        server.serve_forever()
