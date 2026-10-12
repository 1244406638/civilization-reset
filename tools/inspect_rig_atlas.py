"""Read-only alpha measurement; writes binding metadata, never edits generated pixels."""
import json,pathlib
from PIL import Image
root=pathlib.Path(__file__).resolve().parents[1]
path=root/'client/Assets/Resources/PlayerRig/explorer-front-v1.png'
im=Image.open(path).convert('RGBA'); parts=[]
xs=[0,330,653,978,1242]; ys=[0,357,633,895,1266]
for row in range(4):
 for col in range(4):
  x,y=xs[col],ys[row]; a=im.getchannel('A').crop((x,y,xs[col+1],ys[row+1])); b=a.point(lambda v:255 if v>32 else 0).getbbox()
  assert b
  parts.append(dict(x=x+b[0],y=y+b[1],w=b[2]-b[0],h=b[3]-b[1]))
(path.with_suffix('.json')).write_text(json.dumps(dict(width=im.width,height=im.height,parts=parts),indent=2)+'\n')
print('RIG ATLAS:',len(parts),'measured alpha regions')
