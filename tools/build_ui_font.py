"""Rebuild regular UI font from a supplied OFL Noto Sans SC variable font."""
from pathlib import Path
import argparse
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

parser=argparse.ArgumentParser()
parser.add_argument('source',type=Path)
args=parser.parse_args()
root=Path(__file__).resolve().parents[1]
texts=[p.read_text(encoding='utf-8-sig') for p in (root/'client/Assets/Game').rglob('*.cs')]
texts += [p.read_text(encoding='utf-8-sig') for p in (root/'client/Assets/Resources').rglob('layout.json')]
texts += [p.read_text(encoding='utf-8-sig') for p in (root/'client/Assets/Resources').rglob('states.json')]
texts += [(root/'server/local/app.py').read_text(encoding='utf-8-sig'), ''.join(chr(i) for i in range(32,127))]
for weight,name in [(400,'PrototypeChinese'),(700,'PrototypeChineseBold')]:
    font=instantiateVariableFont(TTFont(args.source),{'wght':weight},inplace=True)
    selected=subset.Subsetter();selected.populate(text=''.join(texts));selected.subset(font)
    font.save(root/('client/Assets/Resources/GameUI/'+name+'.ttf'))
print('Regular and true bold UI fonts rebuilt from source strings.')
