import copy
import json
import sqlite3
import unittest
from operations import Operations,Fault
from operations_validation import validate,ROOT
from test_operations import config
from cosmetics import DEMO,validate_catalog,Cosmetics
from announcements import validate_items


class PreflightTests(unittest.TestCase):
    def setUp(self):
        self.map=json.loads((ROOT/'tools/protocols/map-movement-v1.json').read_text(encoding='utf-8'))
        self.codex=json.loads((ROOT/'tools/protocols/codex-catalog-v1.json').read_text(encoding='utf-8'))['entries'][5]

    def test_map_uses_navigation_and_never_ready(self):
        result=validate(dict(kind='map',payload=self.map))
        self.assertTrue(result['structural_valid'])
        self.assertFalse(result['release_ready'])
        self.assertIn('COLLISION_BUNDLE_NOT_VERIFIED',result['release_blockers'])
        self.map['obstacles']=[dict(x=5000,y=5000,w=2000,h=2000)]
        self.assertFalse(validate(dict(kind='map',payload=self.map))['structural_valid'])

    def test_announcement_shared_runtime_validation(self):
        item=dict(announcement_id='notice',title='公告',body='正文',priority=10,starts_at='2026-10-12T00:00:00Z',ends_at='2026-10-13T00:00:00Z',min_client_build=1,version=1)
        self.assertTrue(validate(dict(kind='announcement',payload=item))['structural_valid'])
        for key,value in [('ends_at',item['starts_at']),('min_client_build',True),('priority',101),('body',''),('starts_at','2026-10-12T00:00:00')]:
            bad=dict(item,**{key:value})
            with self.assertRaises(ValueError):validate_items([bad])
            self.assertFalse(validate(dict(kind='announcement',payload=bad))['structural_valid'])

    def test_offer_shared_runtime_validation(self):
        for item in DEMO:
            result=validate(dict(kind='offer',payload=item))
            self.assertTrue(result['structural_valid']);self.assertFalse(result['release_ready'])
            self.assertIn('OFFER_VERSION_HISTORY_NOT_VERIFIED',result['release_blockers'])
        for key,value in [('price','-1'),('price','01'),('asset_id','unmade'),('base_avatars',[]),('slot','head'),('offer_version',True)]:
            bad=dict(DEMO[0],**{key:value})
            with self.assertRaises(ValueError):validate_catalog({'development-main':[bad]})
            self.assertFalse(validate(dict(kind='offer',payload=bad))['structural_valid'])

    def test_rule_exact_current_implementation_only(self):
        rules=json.loads((ROOT/'tools/protocols/fd1-rules-v1.json').read_text(encoding='utf-8'))
        self.assertTrue(validate(dict(kind='rule',payload=rules))['structural_valid'])
        rules['constants']['MinimumReadyHumans']=True
        self.assertFalse(validate(dict(kind='rule',payload=rules))['structural_valid'])

        rules['constants']['MinimumReadyHumans']=0
        self.assertFalse(validate(dict(kind='rule',payload=rules))['structural_valid'])

    def test_offer_history_worlds_and_readonly(self):
        game=sqlite3.connect(':memory:');admin=sqlite3.connect(':memory:')
        try:
            Cosmetics(game,{'world1':[dict(DEMO[0],offer_version=2)]})
            game.execute('PRAGMA query_only=ON');changes=game.total_changes
            ops=Operations(admin,config(),game);actor=ops.authenticate('editor'*40)
            def check(offer,world=None):
                row=ops.mutate(actor,'POST','/internal/v1/content/drafts',dict(expected_revision=0,reason='test',content=dict(kind='offer',title='test',payload=offer)),'create')
                data=dict(expected_revision=1,reason='test')
                if world is not None:data['world_id']=world
                return ops.mutate(actor,'POST','/internal/v1/content/drafts/'+row['id']+'/validate',data,'check')
            for offer in [DEMO[0],dict(DEMO[0],offer_version=2,price='21')]:
                result=check(offer,'world1')
                self.assertIn('OFFER_VERSION_CONFLICT',result['release_blockers'])
                self.assertTrue(result['version_history_checked'])
            for offer,world in [(dict(DEMO[0],offer_version=2,active=False),'world1'),(dict(DEMO[0],offer_version=3,price='21'),'world1'),(DEMO[0],'world2')]:
                result=check(offer,world)
                self.assertTrue(result['version_history_checked'])
                self.assertNotIn('OFFER_VERSION_HISTORY_NOT_VERIFIED',result['release_blockers'])
                self.assertFalse(result['release_ready'])
            self.assertFalse(check(DEMO[0])['version_history_checked'])
            ops.game_db=None
            self.assertFalse(check(DEMO[0],'world1')['version_history_checked'])
            self.assertEqual(changes,game.total_changes)
        finally:game.close();admin.close()

    def test_map_rejects_unsafe_constants_and_types(self):
        for key,value in [('radius',-1),('width',False),('obstacles',[{}]*257),('decorative_doors',[None]),('map_version','')]:
            payload=copy.deepcopy(self.map);payload[key]=value
            self.assertFalse(validate(dict(kind='map',payload=payload))['structural_valid'])

    def test_codex_classification_sources_cards_review(self):
        self.codex['sources']=['合成测试来源，非正式文化审核']
        self.assertTrue(validate(dict(kind='codex',payload=self.codex))['structural_valid'])
        for key,value in [('category','RELIC'),('sources',[]),('cards',[]),('review_state','approved'),('category_note','')]:
            payload=copy.deepcopy(self.codex);payload[key]=value
            self.assertFalse(validate(dict(kind='codex',payload=payload))['structural_valid'])
        self.assertEqual(validate(dict(kind='boss',payload={'ability':'arbitrary'}))['errors'],['VALIDATOR_UNAVAILABLE'])

    def test_workflow_permission_revision_audit_and_no_state_change(self):
        db=sqlite3.connect(':memory:');ops=Operations(db,config())
        try:
            actor=ops.authenticate('editor'*40)
            row=ops.mutate(actor,'POST','/internal/v1/content/drafts',dict(expected_revision=0,reason='测试',content=dict(kind='codex',title='文化检查',payload=self.codex)),'create')
            path='/internal/v1/content/drafts/'+row['id']+'/validate'
            data=dict(expected_revision=1,reason='测试')
            result=ops.mutate(actor,'POST',path,data,'validate')
            self.assertFalse(result['release_ready']);self.assertEqual(ops.row(row['id']),row)
            self.assertEqual(db.execute('SELECT count(*) FROM ops_audit').fetchone()[0],2)
            for role in ('support','auditor'):
                with self.assertRaises(Fault) as c:ops.mutate(ops.authenticate(role*40),'POST',path,data,'denied')
                self.assertEqual(c.exception.status,403)
            with self.assertRaises(Fault) as c:ops.mutate(actor,'POST',path,dict(data,expected_revision=0),'stale')
            self.assertEqual(c.exception.status,409)
            db.execute("CREATE TRIGGER fail BEFORE INSERT ON ops_audit BEGIN SELECT RAISE(ABORT,'test'); END")
            with self.assertRaises(sqlite3.Error):ops.mutate(actor,'POST',path,data,'failed')
            self.assertEqual(ops.row(row['id']),row)
        finally:db.close()


if __name__=='__main__':unittest.main()
