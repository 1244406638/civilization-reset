"""Loopback-only integration fixture. Never deploy; platform exchange is mocked."""
import sys,os,tempfile,hashlib
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'server/local'))
import app
from test_formal_world import era_config
original_receive=app.LocalServer.receive_results
reported=set()
def diagnostic_receive(self,event):
 try:return original_receive(self,event)
 except Exception as error:
  key=(event.get('event'),type(error).__name__,str(error))
  if key not in reported:
   reported.add(key);print('FIXTURE DELIVERY FAILURE',key,'activity_types',[type(f.get('active_ms')).__name__ for f in event.get('contribution',{}).get('facts',[])],flush=True)
  raise
app.LocalServer.receive_results=diagnostic_receive
app.wechat_configuration=lambda:{'agreement_versions':{'terms':'fixture','privacy':'fixture'}}
app.wechat_exchange=lambda config,code:'wx-fixture-'+hashlib.sha256(code.encode()).hexdigest()[:20]
app.nickname_allowed=lambda name:True
os.environ['CR_NICKNAME_RULES']='fixture-only'
with tempfile.TemporaryDirectory() as root:
 with app.LocalServer(('127.0.0.1',18797),state_path=str(Path(root)/'state.sqlite')) as server:
  server.formal_world.servers={'formal-1':'world-formal'}
  server.formal_world.configure_eras('world-formal',era_config())
  print('FORMAL FIXTURE READY',flush=True)
  server.serve_forever()
