"""Isolated QA host: clock control is a local file in a copied host, never an API."""
from pathlib import Path
import os,sys,re
root=Path(__file__).resolve().parents[2]
folder=root/'.artifacts';folder.mkdir(exist_ok=True)
clock=folder/'boss-bot-offset.txt';clock.write_text('0')
source=(root/'server/room/host.ts').read_text(encoding='utf-8')
source=re.sub(r"from '(\.\.?/[^']+)'",lambda m:"from '"+(root/'server/room'/m[1]).resolve().as_uri()+"'",source)
source=source.replace("from 'ws'","from '"+(root/'server/node_modules/ws/wrapper.mjs').as_uri()+"'")
import json
old='const clock=()=>performance.now(), epoch=Date.now()-clock();'
assert old in source
source="import {readFileSync} from 'node:fs';\n"+source.replace(old,'let clockOffset=0;const clock=()=>{try{clockOffset=Math.max(clockOffset,Number(readFileSync('+json.dumps(str(clock))+',\'utf8\'))||0);}catch{}return performance.now()+clockOffset;};const epoch=Date.now()-clock();')
host=folder/'boss-bot-host.mts';host.write_text(source,encoding='utf-8')
os.environ['CR_ROOM_NODE']=str(root/'.artifacts/runtime/node-v24.16.0-win-x64/node.exe');os.environ['CR_ROOM_SCRIPT']=str(host)
sys.path.insert(0,str(root/'server/local'))
from app import LocalServer
with LocalServer(('127.0.0.1',18794)) as server:server.serve_forever()
