"""Pinned Linux x64 runtime for the existing test service; invoked by deploy.ps1 only."""
import base64
import hashlib
import io
from pathlib import Path
import sys
import tarfile
import urllib.request

BASE=Path('/home/ubuntu/civilization-reset-test')
NODE_SHA='d804845d34eddc21dc1092b519d643ef40b1f58ec5dec5c22b1f4bd8fabde6c9'
WS_SHA='Ydggc987+RO0AnWtZ/7Wq9FtNvcrL1b/RO0ud9mWjUPgDrsAAwQSF51sm2hm1XofbU/4jkpGEsLFsZZxU+1DOg=='

def unpack(url,expected,algorithm,target):
    with urllib.request.urlopen(url,timeout=60) as source:data=source.read(100_000_000)
    digest=hashlib.new(algorithm,data).digest()
    if digest!=expected:raise RuntimeError('Runtime archive digest mismatch')
    target.mkdir(parents=True,exist_ok=True)
    with tarfile.open(fileobj=io.BytesIO(data)) as archive:archive.extractall(target,filter='data')

def main():
    stage=Path(sys.argv[1]).resolve()
    if stage.parent.parent!=BASE/'deploy-runs' or stage.name!='stage':raise RuntimeError('Invalid stage')
    runtime=BASE/'runtime'
    node=runtime/'node-v24.16.0-linux-x64'/'bin'/'node'
    if not node.is_file():unpack('https://nodejs.org/dist/v24.16.0/node-v24.16.0-linux-x64.tar.xz',bytes.fromhex(NODE_SHA),'sha256',runtime)
    unpack('https://registry.npmjs.org/ws/-/ws-8.22.0.tgz',base64.b64decode(WS_SHA),'sha512',stage/'node_modules'/'ws-unpack')
    (stage/'node_modules'/'ws-unpack'/'package').rename(stage/'node_modules'/'ws')
    print('Verified Node 24.16.0 / ws 8.22.0 archives')

if __name__=='__main__':main()
