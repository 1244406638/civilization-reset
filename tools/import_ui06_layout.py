"""Import UI06 independent PNGs and layout metadata, excluding preview images."""
import argparse,json,shutil,uuid
import xml.etree.ElementTree as ET
from pathlib import Path

p=argparse.ArgumentParser();p.add_argument('source',type=Path);args=p.parse_args()
root=Path(__file__).resolve().parents[1]
target=root/'client/Assets/Resources/UI06';target.mkdir(exist_ok=True)
layout=json.loads((args.source/'layout_ui06.json').read_text(encoding='utf-8-sig'))
states=[]
for name,state in layout['states'].items():
    source=args.source/'source'/(Path(state['preview']).stem+'.svg')
    text_nodes=list(ET.parse(source).getroot().iter('{http://www.w3.org/2000/svg}text'))
    nodes=[]
    for n in sorted(state['nodes'],key=lambda n:n['z']):
        color='#143F69';anchor_x=0
        if n['type']=='text':
            matches=[t for t in text_nodes if ''.join(t.itertext())==n['text'] and abs(float(t.attrib['y'])-n['baseline_y'])<.02]
            if len(matches)!=1:raise ValueError('Ambiguous SVG text: '+name+'/'+n['id'])
            color=matches[0].attrib.get('fill','#143F69')
            anchor_x=float(matches[0].attrib['x'])
        nodes.append(dict(id=n['id'],type=n['type'],rect=n['rect_xywh'],hit=n.get('hit',n.get('hit_rect',n['rect_xywh'])),baseline=n.get('baseline_y',0),color=color,
            asset=Path(n['asset']).stem if n.get('asset') else '',text=n.get('text',''),size=n.get('font_size',27),
            event=n.get('event',''),svg=n.get('svg',''),anchorX=anchor_x,center='text_center_x' in n))
    states.append(dict(name=name,nodes=nodes))
(target/'states.json').write_text(json.dumps(dict(states=states),ensure_ascii=False,indent=2),encoding='utf-8')
for image in (args.source/'assets').glob('*.png'):shutil.copy2(image,target/image.name)
for path in target.iterdir():
    if path.suffix=='.meta':continue
    meta=Path(str(path)+'.meta')
    if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n',encoding='utf-8')
print('Imported',len(states),'UI06 layouts and',len(list(target.glob('*.png'))),'PNGs')
