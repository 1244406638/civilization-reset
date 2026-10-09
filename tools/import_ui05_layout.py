"""Import supplied UI layout metadata (not preview screenshots) for runtime binding."""
import argparse,json
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('source',type=Path);a=p.parse_args()
source=json.loads(a.source.read_text(encoding='utf-8-sig'))
states=[]
for name,state in source['states'].items():
    nodes=[]
    for node in state['nodes']:
        nodes.append(dict(id=node['id'],type=node['type'],rect=node['rect_xywh'],asset=Path(node.get('asset','')).stem if node.get('asset') else '',text=node.get('text',''),size=node.get('font_size',27),event=node.get('event',''),svg=node.get('svg',''),center='text_center_x' in node,baseline=node.get('baseline_y',0),center_x=node.get('text_center_x',0)))
    states.append(dict(name=name,nodes=nodes))
target=Path(__file__).resolve().parents[1]/'client/Assets/Resources/UI05/states.json'
target.write_text(json.dumps(dict(states=states),ensure_ascii=False,indent=2),encoding='utf-8')
print('Imported',len(states),'UI05 state layouts')
