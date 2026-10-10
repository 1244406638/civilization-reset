"""Import supported UI07 views; reuse byte-identical UI06 art, never previews."""
import hashlib
import json
import shutil
import uuid
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'client/Assets/UIReference/UI资源/UI07_Match_v1'
TARGET = ROOT / 'client/Assets/Resources/UI07'
SUPPORTED = ('joining', 'queued', 'queued_male', 'filling', 'locked', 'loading', 'syncing', 'unavailable', 'cancel_confirm', 'help')


def main():
    TARGET.mkdir(exist_ok=True)
    layout = json.loads((SOURCE / 'layout_ui07.json').read_text(encoding='utf-8-sig'))
    states, hashes = [], {}
    for name in SUPPORTED:
        state = layout['states'][name]
        svg = SOURCE / 'source' / (Path(state['preview']).stem + '.svg')
        texts = list(ET.parse(svg).getroot().iter('{http://www.w3.org/2000/svg}text'))
        nodes = []
        for n in sorted(state['nodes'], key=lambda value: value['z']):
            color, anchor = '#143F69', 0
            if n['type'] == 'text':
                matches = [t for t in texts if ''.join(t.itertext()) == n['text'] and abs(float(t.attrib['y']) - n['baseline_y']) < .02]
                if len(matches) != 1:
                    raise ValueError(f'Ambiguous text: {name}/{n["id"]}')
                color, anchor = matches[0].attrib.get('fill', '#143F69'), float(matches[0].attrib['x'])
            asset = ''
            if n.get('asset'):
                source = SOURCE / n['asset']
                digest = hashlib.sha256(source.read_bytes()).hexdigest()
                shared = TARGET.parent / 'UI06' / source.name
                if shared.exists() and hashlib.sha256(shared.read_bytes()).hexdigest() == digest:
                    asset = 'UI06/' + source.stem
                else:
                    shutil.copy2(source, TARGET / source.name)
                    asset = 'UI07/' + source.stem
                hashes[n['asset']] = digest
            nodes.append(dict(id=n['id'], type=n['type'], rect=n['rect_xywh'], hit=n.get('hit', n.get('hit_rect', n['rect_xywh'])),
                              baseline=n.get('baseline_y', 0), color=color, asset=asset, text=n.get('text', ''), size=n.get('font_size', 27),
                              event=n.get('event', ''), svg=n.get('svg', ''), anchorX=anchor, center='text_center_x' in n))
        states.append(dict(name=name, nodes=nodes))
    (TARGET / 'states.json').write_text(json.dumps(dict(states=states), ensure_ascii=False, indent=2), encoding='utf-8')
    for path in [TARGET, *TARGET.iterdir()]:
        if path.suffix == '.meta':
            continue
        meta = Path(str(path) + '.meta')
        if not meta.exists():
            meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n', encoding='utf-8')
    evidence = ROOT / '.artifacts/ui07-asset-hashes.json'
    evidence.parent.mkdir(exist_ok=True)
    evidence.write_text(json.dumps(hashes, indent=2), encoding='utf-8')
    print(f'Imported {len(states)} states; {len(hashes)} referenced images; {len(list(TARGET.glob("*.png")))} new images')


if __name__ == '__main__':
    main()
