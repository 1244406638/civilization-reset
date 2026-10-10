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
    def test_reject_duplicate(self):
        self.config['decorative_doors'].append(self.config['decorative_doors'][0])
        with self.assertRaises(ValueError):generate(self.config)
if __name__=='__main__':unittest.main()
