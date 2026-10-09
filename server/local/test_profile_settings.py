import json
import sqlite3
import tempfile
import threading
import unittest
from pathlib import Path
from profile_settings import ProfileSettings, VersionConflict, MAX_REVISION


class SettingsTests(unittest.TestCase):
    def setUp(self):
        self.db = sqlite3.connect(':memory:')
        self.store = ProfileSettings(self.db)

    def tearDown(self):
        self.db.close()

    def test_read_partial_noop_and_isolation(self):
        self.assertEqual(self.store.read('a'), {'settings': {}, 'revision': 0})
        self.assertEqual(self.db.execute('SELECT count(*) FROM account_settings').fetchone()[0], 0)
        self.store.patch('a', {'expected_revision': 0, 'changed_fields': {'music_volume': 0}})
        result = self.store.patch('a', {'expected_revision': 1, 'changed_fields': {'quality': 'high'}})
        self.assertEqual(result, {'revision': 2, 'settings': {'music_volume': 0, 'quality': 'high'}})
        self.assertEqual(self.store.patch('a', {'expected_revision': 2, 'changed_fields': {'quality': 'high'}}), result)
        self.assertEqual(self.store.read('b')['settings'], {})
        with self.assertRaises(VersionConflict):
            self.store.patch('a', {'expected_revision': 1, 'changed_fields': {'quality': 'high'}})
        self.assertEqual(self.store.read('a'), result)

    def test_invalid_inputs_atomic(self):
        bad = [None, {}, {'expected_revision': 0}, {'expected_revision': True, 'changed_fields': {'vibration': True}},
               {'expected_revision': -1, 'changed_fields': {'vibration': True}},
               {'expected_revision': 0, 'changed_fields': {}},
               {'expected_revision': 0, 'changed_fields': {'account_id': 'b'}}]
        for key, values in {'music_volume': [True, -1, 2, None, '0.5', float('nan'), float('inf'), 10**1000],
                            'vibration': [0, 1, 'true'], 'quality': ['ultra', None, []],
                            'text_size': ['small'], 'control_layout': ['right']}.items():
            bad.extend({'expected_revision': 0, 'changed_fields': {'effects_volume': .5, key: value}} for value in values)
        for data in bad:
            with self.subTest(data=repr(data)[:120]), self.assertRaises(ValueError):
                self.store.patch('a', data)
            self.assertEqual(self.store.read('a')['revision'], 0)

    def test_all_fields_restart(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'state.sqlite'
            values = {'music_volume': 1, 'effects_volume': .25, 'vibration': False,
                      'quality': 'standard', 'text_size': 'large', 'control_layout': 'left_handed'}
            with sqlite3.connect(path) as db:
                ProfileSettings(db).patch('a', {'expected_revision': 0, 'changed_fields': values})
            db.close()
            with sqlite3.connect(path) as db:
                self.assertEqual(ProfileSettings(db).read('a'), {'settings': values, 'revision': 1})
            db.close()

    def test_write_failure_rolls_back(self):
        self.store.patch('a', {'expected_revision': 0, 'changed_fields': {'vibration': True}})
        self.db.execute("CREATE TRIGGER fail_update BEFORE UPDATE ON account_settings BEGIN SELECT RAISE(ABORT,'test failure'); END")
        with self.assertRaises(sqlite3.Error):
            self.store.patch('a', {'expected_revision': 1, 'changed_fields': {'quality': 'low'}})
        self.assertEqual(self.store.read('a'), {'settings': {'vibration': True}, 'revision': 1})

    def test_corrupt_storage_and_exhaustion(self):
        for body, revision in [('bad', 1), ('{"vibration": 1}', 1), ('{}', -1)]:
            with self.db:
                self.db.execute('INSERT OR REPLACE INTO account_settings VALUES(?,?,?)', ('a', revision, body))
            with self.assertRaises(RuntimeError):
                self.store.read('a')
        with self.db:
            self.db.execute('INSERT OR REPLACE INTO account_settings VALUES(?,?,?)', ('a', MAX_REVISION, '{}'))
        with self.assertRaises(RuntimeError):
            self.store.patch('a', {'expected_revision': MAX_REVISION, 'changed_fields': {'vibration': True}})

    def test_concurrent_connections_one_winner(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'state.sqlite'
            db = sqlite3.connect(path);ProfileSettings(db);db.close()
            barrier = threading.Barrier(2);results = []
            def write(value):
                db = sqlite3.connect(path)
                try:
                    store = ProfileSettings(db);barrier.wait(timeout=5)
                    store.patch('a', {'expected_revision': 0, 'changed_fields': {'vibration': value}})
                    results.append('saved')
                except VersionConflict:
                    results.append('conflict')
                except Exception as exc:
                    results.append(type(exc).__name__)
                finally:
                    db.close()
            threads = [threading.Thread(target=write,args=(value,)) for value in (True,False)]
            for thread in threads:thread.start()
            for thread in threads:thread.join(timeout=10)
            self.assertCountEqual(results, ['saved', 'conflict'])


if __name__ == '__main__':
    unittest.main()
