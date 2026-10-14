import sqlite3,unittest
from codex_stories import CodexStories

class Tests(unittest.TestCase):
 def setUp(self):
  self.db=sqlite3.connect(':memory:');self.db.executescript('CREATE TABLE development_codex(player_id,codex_id,match_id);CREATE TABLE fw_codex(player,entry);CREATE TABLE fw_era_opened(world,era);');self.s=CodexStories(self.db,['C006:fd22-draft-1']);self.c={'world':'main','player':'p'}
 def test_spirit_requires_all_and_never_stats(self):
  self.assertFalse(self.s.spirits(self.c)['items'][0]['unlocked'])
  with self.assertRaisesRegex(ValueError,'CODEX_LOCKED'):self.s.ack(self.c,'C006',{'content_version':'fd22-draft-1'})
  self.db.execute("INSERT INTO fw_codex VALUES('p','C006')");self.db.commit()
  self.s.ack(self.c,'C006',{'content_version':'fd22-draft-1'});self.assertFalse(self.s.spirits(self.c)['items'][0]['unlocked'])
  self.db.execute("INSERT INTO fw_era_opened VALUES('main','E005')");self.db.commit()
  h=self.s.spirits(self.c)['items'][0];self.assertTrue(h['unlocked']);self.assertEqual(h['combat_effects'],[])
  for _ in range(10):self.s.ack(self.c,'C006',{'content_version':'fd22-draft-1'})
  self.assertEqual(self.db.execute('SELECT COUNT(*) FROM codex_read').fetchone()[0],1)
  self.assertTrue(CodexStories(self.db,['C006:fd22-draft-1']).spirits(self.c)['items'][0]['unlocked'])
  self.assertFalse(self.s.spirits({'world':'other','player':'p'})['items'][0]['unlocked'])
  self.assertFalse(self.s.spirits({'world':'main','player':'other'})['items'][0]['unlocked'])
 def test_drafts_do_not_publish_or_issue_spirits(self):
  c={'world':'development-main','player':'p'};self.db.execute("INSERT INTO development_codex VALUES('p','C006','m')");self.db.commit()
  d=self.s.detail(c,'C006');self.assertEqual(len(d['cards']),4);self.assertEqual(d['category'],'LITERATURE');self.assertIn('不是关羽实际出土兵器',d['category_note']);self.assertEqual(d['media'],[])
  self.s.ack(c,'C006',{'content_version':'fd22-draft-1'});self.assertFalse(self.s.spirits(c)['items'][0]['unlocked'])
  with self.assertRaisesRegex(ValueError,'CONTENT_NOT_PUBLISHED'):self.s.ack(self.c,'C001',{'content_version':'fd22-draft-1'})
  with self.assertRaisesRegex(ValueError,'CONTENT_VERSION_CHANGED'):self.s.ack(c,'C006',{'content_version':'old'})
 def test_trigger_idempotency_and_paging(self):
  c={'world':'development-main','player':'p'};self.db.execute("INSERT INTO development_codex VALUES('p','C006','m')");self.db.commit()
  for _ in range(2):self.s.ack_trigger(c,'codex-C006',{'trigger_version':'fd22-draft-1'})
  self.assertEqual(self.db.execute('SELECT COUNT(*) FROM story_read').fetchone()[0],1)
  with self.assertRaisesRegex(ValueError,'STORY_TRIGGER_NOT_FOUND'):self.s.ack_trigger(c,'invented',{'trigger_version':'v'})
  a=self.s.page(c,limit=2);b=self.s.page(c,cursor=int(a['next_cursor']),limit=2);self.assertNotEqual(a['items'][0]['entry_id'],b['items'][0]['entry_id'])
 def test_story_read_restores_without_category_or_spirit_ack(self):
  self.db.execute("INSERT INTO fw_codex VALUES('p','C006')");self.db.execute("INSERT INTO fw_era_opened VALUES('main','E005')");self.db.commit()
  self.assertFalse(self.s.detail(self.c,'C006')['trigger_read'])
  for _ in range(10):self.s.ack_trigger(self.c,'codex-C006',{'trigger_version':'fd22-draft-1'})
  restored=CodexStories(self.db,['C006:fd22-draft-1'])
  self.assertTrue(restored.detail(self.c,'C006')['trigger_read'])
  self.assertFalse(restored.detail(self.c,'C006')['read'])
  self.assertFalse(restored.spirits(self.c)['items'][0]['unlocked'])
  self.assertFalse(restored.detail({'world':'other','player':'p'},'C006')['trigger_read'])
  self.assertFalse(restored.detail({'world':'main','player':'other'},'C006')['trigger_read'])
  self.assertEqual(self.db.execute('SELECT COUNT(*) FROM story_read').fetchone()[0],1)
 def test_story_ack_rejects_unowned_unpublished_and_wrong_version(self):
  with self.assertRaisesRegex(ValueError,'CODEX_LOCKED'):self.s.ack_trigger(self.c,'codex-C006',{'trigger_version':'fd22-draft-1'})
  with self.assertRaisesRegex(ValueError,'CONTENT_NOT_PUBLISHED'):self.s.ack_trigger(self.c,'codex-C001',{'trigger_version':'fd22-draft-1'})
  with self.assertRaises(ValueError):self.s.ack_trigger(self.c,'codex-C006',{'trigger_version':'old'})
  self.assertEqual(self.db.execute('SELECT COUNT(*) FROM story_read').fetchone()[0],0)

if __name__=='__main__':unittest.main()
