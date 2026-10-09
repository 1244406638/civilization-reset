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
        for change in ({'width':True},{'width':50},{'actor_radius':41},{'obstacles':[]},{'obstacles':[[0,0,4,5],[1400,900,240,240]]},{'background_rect':[0,0,-1,4]},{'extra':1}):
            with self.subTest(change=change),self.assertRaises(ValueError):g.generate({**original,**change})
    def test_legacy_geometry_equivalence(self):
        output=g.generate(json.loads(g.SOURCE.read_text(encoding='utf-8')));namespace={};exec(output[ROOT/'server/local/tutorial_geometry_generated.py'],namespace)
        points=[(x,y) for x in range(0,2401,17) for y in range(0,1601,19)]
        points += [(x,y) for x in (39,40,878,878.01,1142,1378,1662,2360,2361) for y in (39,40,278,278.01,622,878,1162,1560,1561)]
        for x,y in points:
            old=40<=x<=2360 and 40<=y<=1560 and not any(a-22<x<a+w+22 and b-22<y<b+h+22 for a,b,w,h in ((900,300,220,300),(1400,900,240,240)))
            self.assertEqual(namespace['walkable'](x,y),old,(x,y))
        self.assertFalse(namespace['walkable'](float('nan'),700));self.assertFalse(namespace['walkable'](400,float('inf')))
if __name__=='__main__':unittest.main()
