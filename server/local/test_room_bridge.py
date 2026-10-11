import os
from pathlib import Path
import unittest
from room_bridge import RoomBridge,RoomError

@unittest.skipUnless(os.environ.get('CR_ROOM_NODE'),'set CR_ROOM_NODE to the pinned Node executable')
class RoomBridgeTests(unittest.TestCase):
    def start(self):return RoomBridge(os.environ['CR_ROOM_NODE'],Path(__file__).resolve().parents[1]/'room/host.ts')
    def test_result_handoff_retries_without_blocking_rpc(self):
        import tempfile,time,sqlite3,threading
        attempts=[];completed=threading.Event()
        def receive(event):
            attempts.append(event)
            if len(attempts)<3:raise sqlite3.OperationalError('injected failure')
            completed.set()
        source="""const r=require('node:readline').createInterface({input:process.stdin});let saved=false;
setInterval(()=>{if(!saved)process.stdout.write(JSON.stringify({event:'results.frozen',match_id:'test'})+'\\n');},50);
r.on('line',line=>{const c=JSON.parse(line);if(c.op==='results_saved')saved=true;process.stdout.write(JSON.stringify({id:c.id,data:{port:1,saved}})+'\\n');});"""
        with tempfile.TemporaryDirectory() as root:
            script=Path(root)/'handoff.cjs';script.write_text(source,encoding='utf-8')
            bridge=RoomBridge(os.environ['CR_ROOM_NODE'],script,receive)
            try:
                for _ in range(5):self.assertEqual(bridge.call('health')['port'],1)
                self.assertTrue(completed.wait(3));self.assertGreaterEqual(len(attempts),3)
                deadline=time.monotonic()+2
                while not bridge.call('health')['saved'] and time.monotonic()<deadline:time.sleep(.02)
                self.assertTrue(bridge.call('health')['saved'])
                time.sleep(.2)  # Retained retries already queued before the acknowledgement must drain.
                count=len(attempts);time.sleep(.2);self.assertEqual(len(attempts),count)
            finally:bridge.close()

    def test_exit_drains_results_before_recovery_and_retries_storage(self):
        import sqlite3
        bridge=self.start();seen=[];attempts=[]
        try:
            bridge.recover_exited(lambda:seen.append('premature'))
            self.assertEqual(seen,[])
            bridge.close();self.assertTrue(bridge.reader_done.wait(2))
            bridge.events.put(dict(event='results.frozen',match_id='m'))
            def receive(event):
                attempts.append(event)
                if len(attempts)==1:raise sqlite3.OperationalError('injected')
                seen.append('committed')
            bridge.result_handler=receive
            with self.assertRaises(sqlite3.OperationalError):bridge.recover_exited(lambda:seen.append('abort'))
            self.assertFalse(bridge.exit_recovered);self.assertEqual(seen,[])
            bridge.recover_exited(lambda:seen.append('abort'))
            bridge.recover_exited(lambda:seen.append('duplicate'))
            self.assertEqual(seen,['committed','abort'])
        finally:bridge.close()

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
