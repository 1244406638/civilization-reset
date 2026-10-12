"""FD10 development layout from the sole protocol source."""
import json
import math
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[2]

def generate(config):
    if (config['columns'],config['rows'],config['room_size'])!=(4,3,18000):raise ValueError('Unsupported topology')
    if (config['width'],config['height'],config['door_width'])!=(72000,54000,3000):raise ValueError('Unsupported map')
    walls=[];rooms=[];links=[];spawns=[];hiding=[]
    def wall(x,y,w,h):walls.append(dict(x=x,y=y,w=w,h=h))
    width,height=config['width'],config['height'];size=config['room_size'];thick=config['wall_width'];half=config['door_width']//2
    wall(0,0,width,thick);wall(0,height-thick,width,thick);wall(0,0,thick,height);wall(width-thick,0,thick,height)
    for row in range(3):
        for col in range(4):
            label=chr(65+row*4+col);x=col*size;y=row*size
            rooms.append(dict(id=label,x=x,y=y,w=size,h=size))
            for dx,dy in [(6000,6000),(12000,6000),(6000,12000),(12000,12000)]:spawns.append(dict(x=x+dx,y=y+dy))
            for index,(dx,dy) in enumerate([(3000,3000),(15000,3000),(3000,15000),(15000,15000)]):hiding.append(dict(id=label+'-'+str(index+1),x=x+dx,y=y+dy))
            if col<3:
                wall(x+size-thick//2,y,thick,size//2-half);wall(x+size-thick//2,y+size//2+half,thick,size//2-half)
                links.append(dict(a=label,b=chr(ord(label)+1),x=x+size,y=y+size//2))
            if row<2:
                wall(x,y+size-thick//2,size//2-half,thick);wall(x+size//2+half,y+size-thick//2,size//2-half,thick)
                links.append(dict(a=label,b=chr(ord(label)+4),x=x+size//2,y=y+size))
    spawns.extend([dict(x=9000,y=6000),dict(x=63000,y=48000)])
    obstacles=config['obstacles']
    if not isinstance(obstacles,list):raise ValueError('Invalid obstacles')
    for obstacle in obstacles:
        if not isinstance(obstacle,dict) or set(obstacle)!={'x','y','w','h'}:raise ValueError('Invalid obstacle shape')
        if any(type(v) not in (int,float) or not math.isfinite(v) for v in obstacle.values()):raise ValueError('Invalid obstacle coordinate')
        if obstacle['w']<=0 or obstacle['h']<=0 or obstacle['x']<0 or obstacle['y']<0 or obstacle['x']+obstacle['w']>width or obstacle['y']+obstacle['h']>height:raise ValueError('Invalid obstacle bounds')
    collision=walls+obstacles
    def walkable(x,y):
        radius=config['radius']
        return radius<=x<=width-radius and radius<=y<=height-radius and not any((x-max(w['x'],min(x,w['x']+w['w'])))**2+(y-max(w['y'],min(y,w['y']+w['h'])))**2<radius**2 for w in collision)
    # Public/survey nodes and every possible submission room use its centre.
    # Protect candidates too: submission rooms are selected from the match seed.
    objective_points=[dict(x=r['x']+size//2,y=r['y']+size//2) for r in rooms]
    for point in objective_points:
        if not walkable(point['x'],point['y']):raise ValueError('Obstacle blocks objective point')
    for point in spawns+hiding:
        if not walkable(point['x'],point['y']):raise ValueError('Obstacle blocks spawn or hiding point')
    # Keep the entire three-grid doorway clear, not just its centre.
    for link in links:
        vertical=ord(link['b'])-ord(link['a'])==1
        corridor=dict(x=link['x']-(thick/2 if vertical else half),y=link['y']-(half if vertical else thick/2),w=thick if vertical else half*2,h=half*2 if vertical else thick)
        if any(o['x']<corridor['x']+corridor['w'] and o['x']+o['w']>corridor['x'] and o['y']<corridor['y']+corridor['h'] and o['y']+o['h']>corridor['y'] for o in obstacles):raise ValueError('Obstacle narrows doorway')
    visited=set();pending=[(spawns[0]['x'],spawns[0]['y'])]
    while pending:
        x,y=pending.pop()
        if (x,y) in visited or not walkable(x,y):continue
        visited.add((x,y))
        for dx,dy in ((1000,0),(-1000,0),(0,1000),(0,-1000)):
            # Sample each edge more finely than the feet diameter, catching thin walls.
            if all(walkable(x+dx*i/5,y+dy*i/5) for i in range(1,6)):pending.append((x+dx,y+dy))
    if any((p['x'],p['y']) not in visited for p in spawns+hiding+links+objective_points):raise ValueError('Map points disconnected')
    decorations=config.get('decorative_doors',[])
    ids=set()
    protected=spawns+hiding+[dict(x=r['x']+size/2,y=r['y']+size/2) for r in rooms]
    for door in decorations:
        if set(door)!={'id','kind','x','y'} or door['kind']!='decoration' or not isinstance(door['id'],str) or not door['id'].startswith('DEV-DOOR-') or door['id'] in ids:raise ValueError('Invalid decorative door identity')
        ids.add(door['id'])
        x,y=door['x'],door['y']
        if any(type(v) not in (int,float) or not math.isfinite(v) for v in (x,y)):raise ValueError('Invalid decorative door position')
        if not (1500<x<width-1500 and 1500<y<height-1500):raise ValueError('Decorative door outside safe interior')
        if any(w['x']-1500<x<w['x']+w['w']+1500 and w['y']-1500<y<w['y']+w['h']+1500 for w in walls+config['obstacles']):raise ValueError('Decorative door near structural wall')
        if any(math.hypot(x-p['x'],y-p['y'])<2000 for p in protected):raise ValueError('Decorative door overlaps protected point')
    result=dict(config,rooms=rooms,links=links,spawns=spawns,hiding=hiding,walls=walls+config['obstacles'])
    body=json.dumps(result,ensure_ascii=False,separators=(',',':'))
    summary={k:config[k] for k in ('map_id','map_version','width','height','columns','rows')}
    summary.update(room_count=len(rooms),link_count=len(links))
    return {'server/local/map_summary_generated.py':'# Generated by tools/codegen/generate_map.py. Do not edit.\nMAP_SUMMARY = '+repr(summary)+'\n',
            'server/shared/map-generated.ts':'// Generated by tools/codegen/generate_map.py. Do not edit.\nexport const RoomMap = '+body+';\n',
            'client/Assets/Resources/RoomMap.json':body+'\n'}

if __name__=='__main__':
    for name,content in generate(json.loads((ROOT/'tools/protocols/map-movement-v1.json').read_text())).items():
        path=ROOT/name
        if '--check' in sys.argv:
            if not path.exists() or path.read_text(encoding='utf-8')!=content:raise SystemExit('Outdated '+name)
        else:path.write_text(content,encoding='utf-8')
    print('FD10 map generation/check PASS')
