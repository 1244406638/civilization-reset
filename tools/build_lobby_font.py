"""Subset the official Noto Sans CJK SC static fonts for the lobby (OFL)."""
import argparse,hashlib,json,uuid
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont

parser=argparse.ArgumentParser();parser.add_argument('source',type=Path);args=parser.parse_args()
root=Path(__file__).resolve().parents[1]
target=root/'client/Assets/Resources/GameUI'
text=''.join(p.read_text(encoding='utf-8-sig') for p in (root/'client/Assets/Game/UI').glob('*.cs'))
text+=(root/'client/Assets/Resources/UI06/states.json').read_text(encoding='utf-8')
evidence={}
for weight in ('Regular','Bold'):
    source=args.source/(weight+'.otf');font=TTFont(source)
    family=font['name'].getDebugName(1)
    if 'Noto Sans CJK SC' not in family:raise ValueError('Unexpected source family: '+family)
    selected=subset.Subsetter();selected.populate(text=text,unicodes=range(0x4e00,0xa000));selected.subset(font)
    dest=target/('LobbyChinese'+weight+'.otf');font.save(dest)
    meta=Path(str(dest)+'.meta')
    if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTrueTypeFontImporter:\n  serializedVersion: 4\n  fontSize: 16\n  includeFontData: 1\n',encoding='utf-8')
    evidence[weight]={'family':family,'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'output_sha256':hashlib.sha256(dest.read_bytes()).hexdigest()}
(root/'.artifacts/ui06-font-evidence.json').write_text(json.dumps(evidence,indent=2),encoding='utf-8')
print('Lobby CJK regular and bold fonts built; basic CJK characters retained for role names.')
