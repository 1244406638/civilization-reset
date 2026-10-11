import unittest,sqlite3,json
from account_notifications import AccountNotifications
class Tests(unittest.TestCase):
 def test_sources_private_and_read_does_not_reward(self):
  db=sqlite3.connect(':memory:');db.executescript('CREATE TABLE development_outbox(match_id,player_id,body);CREATE TABLE fw_outbox(match,player,body);CREATE TABLE fw_era_opened(world,era);CREATE TABLE wishes(account,id,status);CREATE TABLE feedback(account_id,feedback_id);CREATE TABLE wallet(balance);INSERT INTO wallet VALUES(8);');n=AccountNotifications(db)
  db.execute('INSERT INTO development_outbox VALUES(?,?,?)',('match','p',json.dumps({'result':{'score':50,'collection_coin_delta':'8'}})));db.execute("INSERT INTO wishes VALUES('a','w','approved')");db.execute("INSERT INTO feedback VALUES('a','f')");db.commit();n.resolve_feedback('f','已处理，请重试')
  c={'player':'p','world':'development-main'};page=n.page('a',c);self.assertEqual(len(page['items']),3);self.assertEqual(n.page('b',{'player':'q','world':'development-main'})['items'],[])
  key=page['items'][0]['notification_id'];self.assertIsNone(n.read('b',key))
  for _ in range(10):n.read('a',key);n.page('a',c)
  self.assertEqual(db.execute('SELECT balance FROM wallet').fetchone()[0],8);self.assertEqual(db.execute('SELECT count(*) FROM account_notices').fetchone()[0],3)
  db.execute("INSERT INTO fw_era_opened VALUES('main','E005')");db.execute('INSERT INTO fw_outbox VALUES(?,?,?)',('m2','p2',json.dumps({'result':{'score':90,'collection_coin_delta':'2'}})));db.commit();formal=n.page('a',{'player':'p2','world':'main'});self.assertEqual({x['type'] for x in formal['items']},{'result_committed','world_opened','wish_adopted','feedback_resolved'})
if __name__=='__main__':unittest.main()
