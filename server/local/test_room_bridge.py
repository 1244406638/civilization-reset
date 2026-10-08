import os
from pathlib import Path
import unittest
from room_bridge import RoomBridge,RoomError

@unittest.skipUnless(os.environ.get('CR_ROOM_NODE'),'set CR_ROOM_NODE to the pinned Node executable')
class RoomBridgeTests(unittest.TestCase):
    def start(self):return RoomBridge(os.environ['CR_ROOM_NODE'],Path(__file__).resolve().parents[1]/'room/host.ts')
    def test_child_failure_is_explicit(self):
        bridge=self.start()
        try:
            self.assertGreater(bridge.call('health')['port'],0)
            bridge.process.kill();bridge.process.wait()
            with self.assertRaisesRegex(RoomError,'MATCH_SERVICE_UNAVAILABLE'):bridge.call('current',player='a')
        finally:bridge.close()

    def test_restart_does_not_invent_recovery(self):
        fields={'player':'a','pool':{'worldId':'w','mapId':'M001','clientCompatibility':'editor','protocolVersion':'p','rulesVersion':'r','contentVersion':'c'},'appearance':{}}
        bridge=self.start()
        try:ticket=bridge.call('create',**fields)['ticket_id']
        finally:bridge.close()
        bridge=self.start()
        try:
            self.assertIsNone(bridge.call('current',player='a'))
            with self.assertRaisesRegex(RoomError,'TICKET_NOT_FOUND'):bridge.call('read',player='a',ticket=ticket)
        finally:bridge.close()

if __name__=='__main__':unittest.main()
