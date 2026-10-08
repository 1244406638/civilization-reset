import copy
import importlib.util
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('rules_generator', ROOT / 'tools/codegen/generate_rules.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class RulesGenerationTests(unittest.TestCase):
    def setUp(self):
        self.schema = json.loads((ROOT / 'tools/protocols/fd1-rules-v1.json').read_text(encoding='utf-8'))

    def test_generated_files_match_source(self):
        for name, content in module.generate(self.schema).items():
            self.assertEqual((ROOT / name).read_text(encoding='utf-8'), content)

    def test_reject_invalid_time_and_duplicate_events(self):
        for second in (-1, 301, True, 1.5):
            schema = copy.deepcopy(self.schema)
            schema['events'][1]['second'] = second
            with self.assertRaises(ValueError): module.generate(schema)
        schema = copy.deepcopy(self.schema)
        schema['events'].insert(1, schema['events'][0])
        with self.assertRaises(ValueError): module.generate(schema)

    def test_missing_freeze_and_invalid_constants_fail_generation(self):
        schema = copy.deepcopy(self.schema)
        schema['events'].pop()
        with self.assertRaises(ValueError): module.generate(schema)
        for bad in (0, -1, True, 20.5):
            schema = copy.deepcopy(self.schema)
            schema['constants']['TickRate'] = bad
            with self.assertRaises(ValueError): module.generate(schema)

    def test_round_content_rejects_duplicate_nodes_and_variants(self):
        schema = copy.deepcopy(self.schema)
        schema['round_content']['nodes'][1] = schema['round_content']['nodes'][0]
        with self.assertRaises(ValueError): module.generate(schema)
        schema = copy.deepcopy(self.schema)
        schema['round_content']['relic_variants'][1] = 'RV01'
        with self.assertRaises(ValueError): module.generate(schema)


if __name__ == '__main__': unittest.main()
