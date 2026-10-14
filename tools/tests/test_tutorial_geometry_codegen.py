import importlib.util
import json
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('generator',ROOT/'tools/codegen/generate_tutorial_geometry.py')
g=importlib.util.module_from_spec(spec);spec.loader.exec_module(g)
class GeometryChecks(unittest.TestCase):
    def test_generated_files_current(self):
        for path,content in g.generate(json.loads(g.SOURCE.read_text(encoding='utf-8'))).items():self.assertEqual(path.read_text(encoding='utf-8'),content)
    def test_invalid_source_rejected(self):
        original=json.loads(g.SOURCE.read_text(encoding='utf-8'))
        for change in ({'width':True},{'width':50},{'actor_radius':41},{'walls':[]},{'obstacles':[[0,0,4,5],[1400,900,240,240]]},{'background_rect':[0,0,-1,4]},{'extra':1}):
            with self.subTest(change=change),self.assertRaises(ValueError):g.generate({**original,**change})
    def test_reference_cross_corridor(self):
        output=g.generate(json.loads(g.SOURCE.read_text(encoding='utf-8')));namespace={};exec(output[ROOT/'server/local/tutorial_geometry_generated.py'],namespace)
        walk=namespace['walkable']
        for p in [(500,400),(1900,400),(500,1300),(1900,1300),(1020,600),(1380,600)]:self.assertFalse(walk(*p),p)
        for p in [(400,700),(750,700),(1250,700),(1750,700),(1200,100),(1200,1500),(1520,970)]:self.assertTrue(walk(*p),p)
        pending=[(400,700)];seen=set(pending)
        while pending:
            x,y=pending.pop()
            for p in [(x+10,y),(x-10,y),(x,y+10),(x,y-10)]:
                if p not in seen and walk(*p):seen.add(p);pending.append(p)
        for p in [(750,700),(1250,700),(1750,700),(1200,100),(1200,1500),(2300,800)]:self.assertIn(p,seen)
        self.assertFalse(walk(float('nan'),700));self.assertFalse(walk(400,float('inf')))
        self.assertTrue(walk(1042,400));self.assertFalse(walk(1041.9,400))
if __name__=='__main__':unittest.main()
