import json
import os
import sqlite3
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from announcements import Announcements

class AnnouncementTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.path=Path(self.temp.name)/'catalog.json'
        self.env=patch.dict(os.environ,{'CR_ANNOUNCEMENTS_CONFIG':str(self.path)});self.env.start()
        self.db=sqlite3.connect(Path(self.temp.name)/'state.sqlite');self.service=Announcements(self.db)
        self.item={'announcement_id':'a','title':'测试公告','body':'<script>alert(1)</script>仅作为文字','priority':10,'starts_at':'2026-01-01T00:00:00Z','ends_at':'2027-01-01T00:00:00Z','min_client_build':1,'version':1}
        self.now=1780000000;self.write([self.item])
    def tearDown(self):self.db.close();self.env.stop();self.temp.cleanup()
    def write(self,items):self.path.write_text(json.dumps(items),encoding='utf-8')
    def test_read_is_owned_idempotent_and_persistent(self):
        self.assertFalse(self.service.page('a',1,self.now)['items'][0]['read'])
        self.service.mark_read('a','a',1,1,self.now);self.service.mark_read('a','a',1,1,self.now)
        self.assertEqual(self.db.execute('SELECT COUNT(*) FROM announcement_reads').fetchone()[0],1)
        self.assertTrue(Announcements(self.db).page('a',1,self.now)['items'][0]['read'])
        self.assertFalse(self.service.page('b',1,self.now)['items'][0]['read'])
        self.write([{**self.item,'version':2}]);self.assertEqual(self.service.page('a',1,self.now)['unread_count'],1)
        with self.assertRaises(LookupError):self.service.mark_read('a','a',1,1,self.now)
    def test_time_and_build(self):
        from announcements import stamp
        self.assertEqual(len(self.service.page('a',1,stamp(self.item['starts_at']))['items']),1)
        self.assertEqual(self.service.page('a',1,stamp(self.item['ends_at']))['items'],[])
        self.write([{**self.item,'min_client_build':2}]);self.assertEqual(self.service.page('a',1,self.now)['items'],[])
        self.assertIsNone(self.service.mark_read('a','a',1,1,self.now))
    def test_pagination_priority_and_expiry(self):
        self.write([{**self.item,'announcement_id':f'n{i:02}','priority':i} for i in range(23)])
        first=self.service.page('a',1,self.now);self.assertEqual(first['items'][0]['announcement_id'],'n22')
        last=self.service.page('a',1,self.now,first['next_cursor']);self.assertEqual(len(last['items']),3);self.assertIsNone(last['next_cursor'])
        self.service.mark_read('a','n22',1,1,self.now);self.assertEqual(len(self.service.page('a',1,self.now,first['next_cursor'])['items']),3)
        self.write([self.item])
        with self.assertRaises(LookupError):self.service.page('a',1,self.now,first['next_cursor'])
    def test_invalid_and_unconfigured(self):
        for value in [[self.item,self.item],[{**self.item,'priority':True}],[{**self.item,'ends_at':'wrong'}],[{**self.item,'body':''}]]:
            self.write(value)
            with self.assertRaises(ValueError):self.service.page('a',1,self.now)
        with patch.dict(os.environ,{'CR_ANNOUNCEMENTS_CONFIG':''}):self.assertFalse(self.service.page('a',1,self.now)['configured'])
    def test_write_failure_rolls_back(self):
        self.db.execute("CREATE TRIGGER fail_read BEFORE INSERT ON announcement_reads BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):self.service.mark_read('a','a',1,1,self.now)
        self.assertEqual(self.service.page('a',1,self.now)['unread_count'],1)

if __name__=="__main__":unittest.main()
