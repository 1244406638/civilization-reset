import copy
import sqlite3
import tempfile
import threading
import unittest
from cosmetics import Cosmetics,DEMO

C=dict(world='development-main',player='p',role='r',name='旅人',avatar='appearance_female_01',owned=['local-initial'],slots=dict(head=None,outfit='local-initial',back=None),revision=1)
BUY=dict(offer_id='demo-star-atlas',offer_version=1)
SAVE=dict(slots=dict(head=None,outfit='star-atlas',back=None),expected_revision=1)
def db(path=':memory:'):
    c=sqlite3.connect(path,timeout=10);c.execute('CREATE TABLE IF NOT EXISTS development_wallets(player_id TEXT PRIMARY KEY,balance TEXT NOT NULL)');c.commit();return c

class CosmeticTests(unittest.TestCase):
    def setUp(self):
        self.db=db();self.s=Cosmetics(self.db);self.db.execute("INSERT INTO development_wallets VALUES('p','50')");self.db.commit()
    def tearDown(self):self.db.close()
    def test_buy_equip_repeat_and_delisting(self):
        before=self.s.appearance(C);self.assertEqual(before['slots']['outfit'],'local-initial')
        with self.assertRaisesRegex(ValueError,'APPEARANCE_INCOMPATIBLE'):self.s.save(C,SAVE)
        bought=self.s.purchase(C,BUY);self.assertEqual(bought['collection_coin'],'30');self.assertEqual(len(bought['transaction_id']),32)
        with self.assertRaisesRegex(ValueError,'ALREADY_OWNED'):self.s.purchase(C,BUY)
        equipped=self.s.save(C,SAVE);self.assertEqual(equipped['revision'],2)
        self.assertEqual(self.s.save(C,dict(SAVE,expected_revision=2))['revision'],2)
        with self.assertRaisesRegex(ValueError,'REVISION_CONFLICT'):self.s.save(C,SAVE)
        self.s.catalog={};self.assertEqual(self.s.offers(C)['items'],[])
        self.assertEqual(self.s.appearance(C)['slots']['outfit'],'star-atlas');self.assertIn('star-atlas',self.s.appearance(C)['entitlements'])
        self.assertEqual(Cosmetics(self.db,{}).appearance(C),self.s.appearance(C))
    def test_errors_do_not_debit(self):
        with self.assertRaisesRegex(ValueError,'OFFER_CHANGED'):self.s.purchase(C,dict(BUY,offer_version=2))
        with self.assertRaisesRegex(ValueError,'APPEARANCE_INCOMPATIBLE'):self.s.purchase(dict(C,avatar='unknown'),BUY)
        self.db.execute("UPDATE development_wallets SET balance='19'");self.db.commit()
        with self.assertRaisesRegex(ValueError,'INSUFFICIENT_BALANCE'):self.s.purchase(C,BUY)
        self.assertEqual(self.s.balance(C),'19');self.assertFalse(self.s.owned(C))
    def test_catalog_versions_and_formal_wallet_isolation(self):
        changed=copy.deepcopy(DEMO);changed[0]['price']='21'
        with self.assertRaisesRegex(ValueError,'CATALOG_VERSION_CONFLICT'):Cosmetics(self.db,{'development-main':changed})
        changed[0]['offer_version']=2;Cosmetics(self.db,{'development-main':changed})
        self.db.execute('CREATE TABLE fw_wallets(player TEXT PRIMARY KEY,balance TEXT NOT NULL)');self.db.execute("INSERT INTO fw_wallets VALUES('p','80')");self.db.commit()
        formal=Cosmetics(self.db,{'formal':DEMO});c=dict(C,world='formal');self.assertEqual(formal.purchase(c,BUY)['collection_coin'],'60')
        self.assertEqual(self.s.balance(C),'50');self.assertNotIn('star-atlas',self.s.appearance(C)['entitlements'])
    def test_failure_rolls_back_wallet_and_entitlement(self):
        self.db.execute("CREATE TRIGGER fail_purchase BEFORE INSERT ON cosmetic_purchases BEGIN SELECT RAISE(ABORT,'test'); END;")
        with self.assertRaises(sqlite3.Error):self.s.purchase(C,BUY)
        self.assertEqual(self.s.balance(C),'50');self.assertFalse(self.s.owned(C))
    def test_scope_and_input_validation(self):
        self.assertEqual(self.s.offers(C,0,2)['next_cursor'],2)
        self.assertEqual(len(self.s.offers(C,2,2)['items']),1)
        for value in (True,-1,21):
            with self.assertRaises(ValueError):self.s.offers(C,0,value)
        for value in ({},dict(BUY,price='0'),dict(BUY,offer_version=True)):
            with self.assertRaises(ValueError):self.s.purchase(C,value)
        self.s.purchase(C,BUY);self.assertFalse(self.s.owned(dict(C,world='other')))
        for value in (['star-atlas'],{},'nonexistent'):
            with self.assertRaises(ValueError):self.s.save(C,dict(SAVE,slots=dict(head=None,outfit=value,back=None)))
    def test_two_connections_charge_once(self):
        with tempfile.TemporaryDirectory() as root:
            path=root+'/shop.db';conn=db(path);Cosmetics(conn);conn.execute("INSERT INTO development_wallets VALUES('p','50')");conn.commit();conn.close();gate=threading.Barrier(2);out=[]
            def buy():
                c=db(path);s=Cosmetics(c);gate.wait()
                try:out.append(s.purchase(C,BUY)['collection_coin'])
                except ValueError as e:out.append(str(e))
                finally:c.close()
            threads=[threading.Thread(target=buy) for _ in range(2)]
            for t in threads:t.start()
            for t in threads:t.join(15);self.assertFalse(t.is_alive())
            self.assertCountEqual(out,['30','ALREADY_OWNED']);c=db(path);self.assertEqual(c.execute('SELECT COUNT(*) FROM cosmetic_purchases').fetchone()[0],1);c.close()

if __name__=='__main__':unittest.main()
