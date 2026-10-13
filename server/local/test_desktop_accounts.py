import concurrent.futures
import tempfile
import unittest
from pathlib import Path
from desktop_accounts import DesktopAccounts, AccountError


class AccountsTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.now = 1000
        self.path = Path(self.temp.name) / 'accounts.db'
        self.accounts = DesktopAccounts(self.path, lambda: self.now)

    def test_restart_and_case_fold(self):
        account = self.accounts.register('Friend_1', 'long-password', self.accounts.invite())
        restored = DesktopAccounts(self.path, lambda: self.now)
        self.assertEqual(account, restored.login('FRIEND_1', 'long-password', 'peer'))
        self.assertNotIn(b'long-password', self.path.read_bytes())

    def test_invite_single_use_under_concurrency(self):
        invite = self.accounts.invite()
        def register(number):
            try:
                return self.accounts.register('friend_' + str(number), 'long-password', invite)
            except AccountError as error:
                return str(error)
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(register, [1, 2]))
        self.assertEqual(results.count('INVITE_INVALID'), 1)
        self.assertEqual(sum(r.startswith('desktop-') for r in results), 1)

    def test_duplicate_account_does_not_consume_invite(self):
        self.accounts.register('friend', 'long-password', self.accounts.invite())
        invite = self.accounts.invite()
        with self.assertRaisesRegex(AccountError, 'ACCOUNT_EXISTS'):
            self.accounts.register('FRIEND', 'long-password', invite)
        self.assertTrue(self.accounts.register('another', 'long-password', invite).startswith('desktop-'))

    def test_expired_invite(self):
        invite = self.accounts.invite(60)
        self.now += 60
        with self.assertRaisesRegex(AccountError, 'INVITE_INVALID'):
            self.accounts.register('friend', 'long-password', invite)

    def test_failures_persist_and_expire(self):
        self.accounts.register('friend', 'long-password', self.accounts.invite())
        for _ in range(5):
            with self.assertRaisesRegex(AccountError, 'INVALID_CREDENTIALS'):
                self.accounts.login('friend', 'wrong-password', 'peer')
        restored = DesktopAccounts(self.path, lambda: self.now)
        with self.assertRaisesRegex(AccountError, 'RATE_LIMITED'):
            restored.login('friend', 'long-password', 'peer')
        self.now += 900
        self.assertTrue(restored.login('friend', 'long-password', 'peer').startswith('desktop-'))

    def test_source_limits_unknown_accounts(self):
        for i in range(5):
            with self.assertRaisesRegex(AccountError, 'INVALID_CREDENTIALS'):
                self.accounts.login('unknown' + str(i), 'long-password', 'peer')
        with self.assertRaisesRegex(AccountError, 'RATE_LIMITED'):
            self.accounts.login('different', 'long-password', 'peer')


if __name__ == '__main__':
    unittest.main()
