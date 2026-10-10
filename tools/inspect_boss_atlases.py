"""Read-only pixel inspection; generate UV/foot-anchor metadata without modifying image bytes."""
from pathlib import Path
import json
from PIL import Image
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'client/Assets/Resources/BossAnimations'

def inspect(path):
    im = Image.open(path)
    assert im.mode == 'RGBA', path
    a = np.asarray(im.getchannel('A'))
    h, w = a.shape
    solid = a > 128
    sums = solid.sum(axis=1)
    lo, hi = int(h*.42), int(h*.58)
    split = lo + int(np.argmin(sums[lo:hi]))
    assert sums[split] == 0, 'Rows overlap: ' + str(path)
    frames = []
    for top, bottom in [(0, split), (split, h)]:
        cols = solid[top:bottom].sum(axis=0)
        edges = [0]
        for col in range(1, 4):
            lo, hi = int(w*(col/4-.08)), int(w*(col/4+.08))
            gap = lo + int(np.argmin(cols[lo:hi]))
            assert cols[gap] == 0, 'Columns overlap: ' + str(path)
            edges.append(gap)
        edges.append(w)
        for left, right in zip(edges, edges[1:]):
            yy, xx = np.where(solid[top:bottom, left:right])
            assert len(xx) > 500, 'Empty frame'
            x0, x1 = left+int(xx.min()), left+int(xx.max())+1
            y0, y1 = top+int(yy.min()), top+int(yy.max())+1
            # Ground anchor uses the feet, rather than the hands/tail which change silhouette width.
            fy, fx = np.where(solid[max(y0,y1-int((y1-y0)*.40)):y1, x0:x1])
            pivot = float((int(fx.min())+int(fx.max()))/2)
            frames.append(dict(x=x0,y=y0,w=x1-x0,h=y1-y0,pivot_x=pivot,pivot_y=y1-y0))
    return dict(width=w,height=h,reference_height=frames[0]['h'],frames=frames)

if __name__ == '__main__':
    for boss in ['B001','B002','B003','P001']:
        result=inspect(DEST/(boss+'.png'))
        if boss == 'P001':
            result['frames'][3]['faces_right'] = True
        (DEST/(boss+'.json')).write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
        print(boss, '8 separated frames, alpha and foot anchors verified', result['reference_height'])
