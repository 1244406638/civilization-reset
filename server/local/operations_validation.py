"""Read-only structural preflight; never authorizes a release."""
import importlib.util
import json
from announcements import validate_items
from cosmetics import validate_catalog
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def validate(content):
    kind, payload = content['kind'], content['payload']
    errors = []
    blockers = ['RESOURCE_INTEGRITY_NOT_VERIFIED', 'CLIENT_PROTOCOL_COMPATIBILITY_NOT_VERIFIED', 'RELEASE_ADAPTER_UNAVAILABLE']
    try:
        if kind == 'map':
            source = ROOT/'tools/protocols/map-movement-v1.json'
            script = ROOT/'tools/codegen/generate_map.py'
            if not source.is_file() or not script.is_file():
                errors.append('VALIDATOR_UNAVAILABLE')
            else:
                baseline = json.loads(source.read_text(encoding='utf-8'))
                mutable = {'map_version','obstacles','decorative_doors'}
                if set(payload) != set(baseline) or any(type(payload[k]) != type(v) or payload[k] != v for k,v in baseline.items() if k not in mutable):
                    errors.append('UNSUPPORTED_MAP_CONFIGURATION')
                elif not isinstance(payload['map_version'],str) or not 1 <= len(payload['map_version']) <= 128:
                    errors.append('INVALID_MAP_VERSION')
                elif any(not isinstance(payload[k],list) or len(payload[k])>limit for k,limit in [('obstacles',256),('decorative_doors',48)]):
                    errors.append('INVALID_MAP_COLLECTION')
                else:
                    spec = importlib.util.spec_from_file_location('ops_map_preflight',script)
                    module = importlib.util.module_from_spec(spec)
                    spec.loader.exec_module(module)
                    module.generate(payload)  # Generates strings in memory only, no file writes.
            blockers += ['COLLISION_BUNDLE_NOT_VERIFIED','TASK_LOCATIONS_NOT_VERIFIED','BOSS_RESOURCES_NOT_VERIFIED']
        elif kind == 'codex':
            catalog = json.loads((ROOT/'tools/protocols/codex-catalog-v1.json').read_text(encoding='utf-8'))
            reference = next((e for e in catalog['entries'] if e['entry_id']==payload.get('entry_id')),None)
            if reference is None or set(payload)!=set(reference):
                errors.append('INVALID_CODEX_FIELDS')
            else:
                if any(payload[k]!=reference[k] for k in ('entry_id','category','era_id')):
                    errors.append('INVALID_CULTURAL_CLASSIFICATION')
                if any(not isinstance(payload[k],str) or not payload[k].strip() for k in ('title','content_version','category_note')):
                    errors.append('MISSING_CODEX_TEXT')
                if payload['review_state'] != 'pending':
                    errors.append('UNVERIFIED_REVIEW_CLAIM')
                sources=payload['sources']
                if not isinstance(sources,list) or not sources or any(not isinstance(s,str) or not s.strip() for s in sources):
                    errors.append('MISSING_CULTURAL_SOURCES')
                cards=payload['cards']
                if not isinstance(cards,list) or len(cards)!=4 or any(not isinstance(c,dict) or set(c)!={'title','speaker','text'} or any(not isinstance(v,str) or not v.strip() for v in c.values()) for c in cards):
                    errors.append('INVALID_STORY_CARDS')
            blockers.append('CULTURAL_REVIEW_NOT_VERIFIED')
        elif kind == 'announcement':
            validate_items([payload])
            blockers.append('ANNOUNCEMENT_PUBLICATION_NOT_VERIFIED')
        elif kind == 'offer':
            validate_catalog({'development-main':[payload]})
            blockers += ['OFFER_VERSION_HISTORY_NOT_VERIFIED','COSMETIC_RESOURCES_NOT_VERIFIED']
        elif kind == 'rule':
            baseline=json.loads((ROOT/'tools/protocols/fd1-rules-v1.json').read_text(encoding='utf-8'))
            if json.dumps(payload,sort_keys=True,allow_nan=False)!=json.dumps(baseline,sort_keys=True,allow_nan=False):
                errors.append('UNSUPPORTED_RULE_CONFIGURATION')
            blockers.append('ROOM_VERSION_ACTIVATION_NOT_VERIFIED')
        else:
            errors.append('VALIDATOR_UNAVAILABLE')
    except (OSError,ImportError):
        errors.append('VALIDATOR_UNAVAILABLE')
    except (ValueError,KeyError,TypeError,AttributeError,OverflowError):
        errors.append('INVALID_CONTENT_STRUCTURE')
    return dict(structural_valid=not errors,errors=errors,release_ready=False,release_blockers=blockers)
