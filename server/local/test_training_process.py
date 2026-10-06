"""Run the HTTP recovery contract against an abruptly terminated server process."""
import multiprocessing
import os
import tempfile
import unittest

import test_api
from app import LocalServer


def serve(connection, database):
    with LocalServer(('127.0.0.1', 0), database) as server:
        connection.send(server.server_port)
        connection.close()
        server.serve_forever()


class TrainingProcessRecoveryTests(unittest.TestCase):
    request = test_api.ApiTests.request
    login = test_api.CharacterRecoveryTests.login
    create_payload = test_api.CharacterRecoveryTests.create_payload
    test_committed_after_kill = test_api.CharacterRecoveryTests.test_training_http_restart_recovery
    test_unsent_after_kill = test_api.CharacterRecoveryTests.test_training_unsent_save_restart

    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.path = os.path.join(self.directory.name, 'training.sqlite3')
        self.process = None
        self.addCleanup(self.stop_server)
        self.start_server()

    def start_server(self):
        context = multiprocessing.get_context('spawn')
        parent, child = context.Pipe(duplex=False)
        self.process = context.Process(target=serve, args=(child, self.path))
        try:
            self.process.start()
            child.close()
            self.assertTrue(parent.poll(10), 'Test server did not announce a port')
            self.base = 'http://127.0.0.1:' + str(parent.recv())
        finally:
            parent.close()
            child.close()

    def stop_server(self):
        if self.process is None:
            return
        process = self.process
        if process.is_alive():
            process.kill()  # Only the process created by this test; no graceful flush.
        process.join(10)
        self.assertFalse(process.is_alive(), 'Test process failed to terminate')
        self.assertIsNotNone(process.exitcode)
        process.close()
        self.process = None


if __name__ == '__main__':
    unittest.main()
