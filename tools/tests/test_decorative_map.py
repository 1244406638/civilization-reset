import copy,json,sys,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'tools/codegen'))
from generate_map import generate

class DecorativeMap(unittest.TestCase):
    def setUp(self):self.config=json.loads((ROOT/'tools/protocols/map-movement-v1.json').read_text())
    def test_no_topology_change(self):
        before=copy.deepcopy(self.config);before.pop('decorative_doors')
        a=json.loads(generate(before)['client/Assets/Resources/RoomMap.json']);b=json.loads(generate(self.config)['client/Assets/Resources/RoomMap.json'])
        for k in ['walls','rooms','spawns','hiding','links']:self.assertEqual(a[k],b[k])
        self.assertEqual(len(b['decorative_doors']),12)
    def test_reject_protected_and_invalid(self):
        for patch in [dict(x=9000,y=9000),dict(x=6000,y=6000),dict(x=3000,y=3000),dict(x=18000,y=5000),dict(x=float('nan')),dict(kind='wall')]:
            with self.subTest(patch=patch):
                c=copy.deepcopy(self.config);c['decorative_doors'][0].update(patch)
                with self.assertRaises(ValueError):generate(c)
    def test_accept_reachable_obstacle(self):
        self.config['obstacles']=[dict(x=10000,y=10000,w=500,h=500)]
        result=json.loads(generate(self.config)['client/Assets/Resources/RoomMap.json'])
        self.assertIn(self.config['obstacles'][0],result['walls'])
    def test_reject_bad_obstacles(self):
        for obstacle in [dict(x=5000,y=5000,w=-1,h=100),dict(x=float('nan'),y=5000,w=100,h=100),dict(x=5900,y=5900,w=200,h=200),dict(x=17750,y=7600,w=500,h=100)]:
            with self.subTest(obstacle=obstacle):
                c=copy.deepcopy(self.config);c['obstacles']=[obstacle]
                with self.assertRaises(ValueError):generate(c)
    def test_reject_disconnected_spawn(self):
        c=copy.deepcopy(self.config);c['obstacles']=[dict(x=5000,y=5000,w=2000,h=100),dict(x=5000,y=6900,w=2000,h=100),dict(x=5000,y=5000,w=100,h=2000),dict(x=6900,y=5000,w=100,h=2000)]
        with self.assertRaisesRegex(ValueError,'disconnected'):generate(c)
    def test_reject_duplicate(self):
        self.config['decorative_doors'].append(self.config['decorative_doors'][0])
        with self.assertRaises(ValueError):generate(self.config)
    def test_reject_objective_blocked_in_every_room(self):
        for row in range(3):
            for col in range(4):
                for offset in (0,200):
                    with self.subTest(row=row,col=col,offset=offset):
                        c=copy.deepcopy(self.config)
                        c['obstacles']=[dict(x=col*18000+9000+offset,y=row*18000+8900,w=100,h=200)]
                        with self.assertRaisesRegex(ValueError,'blocks objective'):generate(c)
    def test_reject_walkable_but_enclosed_objective(self):
        c=copy.deepcopy(self.config)
        c['obstacles']=[dict(x=8000,y=8000,w=2000,h=100),dict(x=8000,y=9900,w=2000,h=100),dict(x=8000,y=8000,w=100,h=2000),dict(x=9900,y=8000,w=100,h=2000)]
        with self.assertRaisesRegex(ValueError,'disconnected'):generate(c)
if __name__=='__main__':unittest.main()
