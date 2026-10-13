"""Standard-library deployment CLI for the documented development API."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
import subprocess
import sys
import tarfile
import uuid
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[1]
FILES = {'test_desktop_http.py':'server/local/test_desktop_http.py','desktop_accounts.py':'server/local/desktop_accounts.py','test_desktop_accounts.py':'server/local/test_desktop_accounts.py','account_deletion.py':'server/local/account_deletion.py','account_notifications.py':'server/local/account_notifications.py','test_account_deletion.py':'server/local/test_account_deletion.py','test_account_notifications.py':'server/local/test_account_notifications.py','wishes.py':'server/local/wishes.py','test_wishes.py':'server/local/test_wishes.py','room/director.ts':'server/room/director.ts','room/director-provider.ts':'server/room/director-provider.ts','test_codex_stories.py':'server/local/test_codex_stories.py','codex_stories.py':'server/local/codex_stories.py','cosmetics.py':'server/local/cosmetics.py','test_cosmetics.py':'server/local/test_cosmetics.py','wechat_auth.py':'server/local/wechat_auth.py','test_wechat_auth.py':'server/local/test_wechat_auth.py','formal_world.py':'server/local/formal_world.py','test_formal_world.py':'server/local/test_formal_world.py','feedback.py':'server/local/feedback.py','test_feedback.py':'server/local/test_feedback.py','room/final-boss.ts':'server/room/final-boss.ts','room/bots.ts':'server/room/bots.ts','match_operations.py':'server/local/match_operations.py','test_match_operations.py':'server/local/test_match_operations.py','tutorial_geometry_generated.py':'server/local/tutorial_geometry_generated.py','profile_settings.py':'server/local/profile_settings.py','test_profile_settings.py':'server/local/test_profile_settings.py','codex_catalog_generated.py':'server/local/codex_catalog_generated.py','map_summary_generated.py':'server/local/map_summary_generated.py','announcements.py':'server/local/announcements.py','test_announcements.py':'server/local/test_announcements.py','development_settlement.py':'server/local/development_settlement.py','test_development_settlement.py':'server/local/test_development_settlement.py','contribution_eligibility.py':'server/local/contribution_eligibility.py','rules_generated.py':'server/local/rules_generated.py','test_contribution.py':'server/local/test_contribution.py','room/contribution.ts':'server/room/contribution.ts','app.py': 'server/local/app.py', 'test_api.py': 'server/local/test_api.py',
         'room_bridge.py':'server/local/room_bridge.py','result_inbox.py':'server/local/result_inbox.py','test_result_inbox.py':'server/local/test_result_inbox.py','install-room-runtime.py':'tools/install-room-runtime.py',
         'room/host.ts':'server/room/host.ts','room/match-coordinator.ts':'server/room/match-coordinator.ts',
         'room/round-timeline.ts':'server/room/round-timeline.ts','shared/rules-generated.ts':'server/shared/rules-generated.ts',
         'room/movement.ts':'server/room/movement.ts','shared/map-generated.ts':'server/shared/map-generated.ts',
         'room/gameplay.ts':'server/room/gameplay.ts', 'room/patrol.ts':'server/room/patrol.ts', 'room/round-items.ts':'server/room/round-items.ts', 'room/objectives.ts':'server/room/objectives.ts', 'room/results.ts':'server/room/results.ts',
         'package.json':'server/package.json','pnpm-lock.yaml':'server/pnpm-lock.yaml'}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def target(host):
    if not re.fullmatch(r'[a-zA-Z0-9][a-zA-Z0-9.-]*', host):
        raise ValueError('Invalid SSH hostname; use hostname or IPv4 without options')
    return 'ubuntu@' + host


def remote_script(run_id, checksum):
    if not re.fullmatch(r'[0-9a-f]{32}', run_id) or not re.fullmatch(r'[0-9a-f]{64}', checksum):
        raise ValueError('Invalid artifact identity')
    return '''set -eu
base=/home/ubuntu/civilization-reset-test
run="$base/deploy-runs/ID"
archive="$run/package.tar.gz"
test -d "$base"
test ! -L "$base"
test ! -L "$base/deploy-runs"
test ! -L "$run"
exec 9>"$base/deploy-runs/deploy.lock"
flock -n 9
mkdir "$run/stage"
trap 'rm -f -- "$archive"; rm -rf -- "$run/stage"' EXIT
printf '%s  %s\\n' 'HASH' "$archive" | sha256sum -c -
tar -xzf "$archive" -C "$run/stage" --no-same-owner --no-same-permissions
cd "$run/stage"
python3 -B test_desktop_accounts.py
python3 -B test_desktop_http.py
python3 -B test_wechat_auth.py
python3 -B test_api.py
python3 -B test_result_inbox.py
python3 -B test_contribution.py
python3 -B test_development_settlement.py
python3 -B test_announcements.py
python3 -B test_profile_settings.py
python3 -B test_feedback.py
python3 -B test_formal_world.py
python3 -B test_cosmetics.py
python3 -B test_codex_stories.py
python3 -B test_wishes.py
python3 -B test_account_deletion.py
python3 -B test_account_notifications.py
python3 -B install-room-runtime.py "$run/stage"
node="$base/runtime/node-v24.16.0-linux-x64/bin/node"
test "$("$node" --version)" = v24.16.0
CR_ROOM_NODE="$node" CR_ROOM_SCRIPT="$run/stage/room/host.ts" python3 -B test_match_operations.py
CR_ROOM_NODE="$node" CR_ROOM_SCRIPT="$run/stage/room/host.ts" python3 -B - <<'PY'
from room_bridge import configured_bridge
bridge=configured_bridge()
assert bridge.call('health')['port']>0
bridge.close()
PY
release="$base/room-releases/ID"
mkdir -p "$release"
cp -r room shared node_modules package.json pnpm-lock.yaml "$release/"
test -f "$base/app.py"
test ! -L "$base/app.py"
sudo -n systemctl is-active --quiet civilization-reset-test
cp "$base/app.py" "$run/previous-app.py"
if test -f "$base/room-config.json"; then cp "$base/room-config.json" "$run/previous-room-config.json"; fi
if test -f "$base/room_bridge.py"; then cp "$base/room_bridge.py" "$run/previous-room_bridge.py"; fi
if test -f "$base/result_inbox.py"; then cp "$base/result_inbox.py" "$run/previous-result_inbox.py"; fi
for module in desktop_accounts.py wechat_auth.py contribution_eligibility.py rules_generated.py development_settlement.py announcements.py profile_settings.py feedback.py formal_world.py codex_stories.py account_deletion.py account_notifications.py wishes.py cosmetics.py match_operations.py tutorial_geometry_generated.py map_summary_generated.py codex_catalog_generated.py; do if test -f "$base/$module"; then cp "$base/$module" "$run/previous-$module"; fi; done
cp app.py "$base/app.py.next"
sudo -n systemctl stop civilization-reset-test
if ! python3 - "$run" <<'PY'
import sqlite3, sys
from pathlib import Path
from contextlib import closing
from app import LocalServer
state=Path('/var/lib/civilization-reset-test/state.sqlite3')
backup=Path(sys.argv[1])/'previous-state.sqlite3'
backup_complete=False
try:
    if not state.is_file() or state.is_symlink():raise RuntimeError('Expected state database missing')
    backup.touch(mode=0o600,exist_ok=False)
    with closing(sqlite3.connect(state.as_uri()+'?mode=ro',uri=True)) as source, closing(sqlite3.connect(backup)) as destination:
        source.backup(destination)
    backup_complete=True
    # Candidate migration is tested against the stopped service database.
    candidate=LocalServer(('127.0.0.1',0),str(state));candidate.server_close()
except Exception:
    if backup_complete:
        with closing(sqlite3.connect(backup)) as source, closing(sqlite3.connect(state)) as destination:
            source.backup(destination)
    raise
PY
then
    sudo -n systemctl start civilization-reset-test
    echo 'Migration failed; previous database restored' >&2
    exit 1
fi
mv "$base/app.py.next" "$base/app.py"
cp room_bridge.py "$base/room_bridge.py"
cp result_inbox.py "$base/result_inbox.py"
cp desktop_accounts.py wechat_auth.py contribution_eligibility.py rules_generated.py development_settlement.py announcements.py profile_settings.py feedback.py formal_world.py codex_stories.py account_deletion.py account_notifications.py wishes.py cosmetics.py match_operations.py tutorial_geometry_generated.py map_summary_generated.py codex_catalog_generated.py "$base/"
python3 - "$base" "$release" "$node" <<'PY'
import json,sys
from pathlib import Path
Path(sys.argv[1],'room-config.json').write_text(json.dumps({'node':sys.argv[3],'script':str(Path(sys.argv[2],'room/host.ts'))}))
PY
if sudo -n systemctl restart civilization-reset-test && python3 - <<'PY'
import json, time, urllib.request
for attempt in range(20):
    try:
        with urllib.request.urlopen('http://127.0.0.1:8787/health', timeout=2) as r:
            data=json.load(r)
        if data.get('mode') == 'local-test' and data.get('protocol') == 0 and data.get('room_available') is True:
            break
    except Exception:
        pass
    time.sleep(0.5)
else:
    raise SystemExit('Health check failed')
PY
then
    echo 'Deployment health passed'
else
    sudo -n systemctl stop civilization-reset-test
    python3 - "$run" <<'PY'
import sqlite3,sys
from contextlib import closing
from pathlib import Path
backup=Path(sys.argv[1])/'previous-state.sqlite3'
with closing(sqlite3.connect(backup.as_uri()+'?mode=ro',uri=True)) as source, closing(sqlite3.connect('/var/lib/civilization-reset-test/state.sqlite3')) as destination:
    source.backup(destination)
PY
    cp "$run/previous-app.py" "$base/app.py.next"
    if test -f "$run/previous-room-config.json"; then cp "$run/previous-room-config.json" "$base/room-config.json"; else rm -f "$base/room-config.json"; fi
    if test -f "$run/previous-room_bridge.py"; then cp "$run/previous-room_bridge.py" "$base/room_bridge.py"; fi
    if test -f "$run/previous-result_inbox.py"; then cp "$run/previous-result_inbox.py" "$base/result_inbox.py"; fi
    for module in desktop_accounts.py wechat_auth.py contribution_eligibility.py rules_generated.py development_settlement.py announcements.py profile_settings.py feedback.py formal_world.py codex_stories.py account_deletion.py account_notifications.py wishes.py cosmetics.py match_operations.py tutorial_geometry_generated.py map_summary_generated.py codex_catalog_generated.py; do if test -f "$run/previous-$module"; then cp "$run/previous-$module" "$base/$module"; fi; done
    mv "$base/app.py.next" "$base/app.py"
    sudo -n systemctl restart civilization-reset-test
    echo 'Deployment failed; previous app restored' >&2
    exit 1
fi
'''.replace('ID', run_id).replace('HASH', checksum)


class Pipeline:
    def __init__(self, action):
        self.run_id = uuid.uuid4().hex
        self.out = ROOT / '.artifacts' / self.run_id
        self.out.mkdir(parents=True)
        self.report = {'run_id': self.run_id, 'action': action,
                       'started_utc': datetime.now(timezone.utc).isoformat(),
                       'status': 'running', 'steps': [], 'protocol': 'local-test-v0',
                       'client_build': 'not-run', 'human_review': 'pending',
                       'rules_version': 'fd1-baseline-1', 'room_runtime': {'node':'24.16.0','ws':'8.22.0'},
                       'database_migration': 'fd05-world-profiles-v1 + fd18-result-inbox-v1 + fd19-contribution-core-v1 + fd18-development-settlement-v1; backup required; rollback must restore pre-deploy SQLite before old writes'}
        self.save()

    def save(self):
        (self.out / 'evidence.json').write_text(json.dumps(self.report, indent=2), encoding='utf-8')

    def run(self, step, args, cwd=ROOT, input=None):
        try:
            binary_input = isinstance(input, bytes)
            result = subprocess.run(args, cwd=cwd, input=input, text=not binary_input,
                                    capture_output=True, timeout=300)
        except (OSError, subprocess.TimeoutExpired) as exc:
            self.report['steps'].append({'name': step, 'exit_code': None, 'error': type(exc).__name__})
            self.save()
            raise
        stdout = result.stdout.decode('utf-8', errors='replace') if binary_input else result.stdout
        stderr = result.stderr.decode('utf-8', errors='replace') if binary_input else result.stderr
        self.report['steps'].append({'name': step, 'exit_code': result.returncode,
                                     'utc': datetime.now(timezone.utc).isoformat()})
        self.save()
        print(f'{step}: {result.returncode}', flush=True)
        # Raw output stays local: never included in the uploadable evidence summary.
        (self.out / (step + '.log')).write_text(stdout + stderr, encoding='utf-8')
        if result.returncode:
            raise RuntimeError(f'{step} failed; see local log')
        return stdout.strip()

    def package(self):
        stage = self.out / 'source'
        stage.mkdir()
        payload = {name: (ROOT / path).read_bytes() for name, path in FILES.items()}
        for name, data in payload.items():
            (stage / name).parent.mkdir(parents=True,exist_ok=True)
            (stage / name).write_bytes(data)
        self.run('desktop-http-tests', [sys.executable, '-B', 'test_desktop_http.py'], cwd=stage)
        self.run('desktop-account-tests', [sys.executable, '-B', 'test_desktop_accounts.py'], cwd=stage)
        self.run('wechat-auth-tests', [sys.executable, '-B', 'test_wechat_auth.py'], cwd=stage)
        self.run('api-tests', [sys.executable, '-B', 'test_api.py'], cwd=stage)
        self.run('result-inbox-tests', [sys.executable, '-B', 'test_result_inbox.py'], cwd=stage)
        self.run('contribution-tests', [sys.executable, '-B', 'test_contribution.py'], cwd=stage)
        self.run('settlement-tests', [sys.executable, '-B', 'test_development_settlement.py'], cwd=stage)
        self.run('announcement-tests', [sys.executable, '-B', 'test_announcements.py'], cwd=stage)
        self.run('settings-tests', [sys.executable, '-B', 'test_profile_settings.py'], cwd=stage)
        self.run('feedback-tests', [sys.executable, '-B', 'test_feedback.py'], cwd=stage)
        self.run('account-deletion-tests', [sys.executable, '-B', 'test_account_deletion.py'], cwd=stage)
        self.run('account-notification-tests', [sys.executable, '-B', 'test_account_notifications.py'], cwd=stage)
        self.run('wishes-tests', [sys.executable, '-B', 'test_wishes.py'], cwd=stage)
        self.run('codex-stories-tests', [sys.executable, '-B', 'test_codex_stories.py'], cwd=stage)
        self.run('cosmetics-tests', [sys.executable, '-B', 'test_cosmetics.py'], cwd=stage)
        self.run('formal-world-tests', [sys.executable, '-B', 'test_formal_world.py'], cwd=stage)
        archive = self.out / 'package.tar.gz'
        with tarfile.open(archive, 'w:gz') as tar:
            for name, data in payload.items():
                info = tarfile.TarInfo(name)
                info.size = len(data)
                info.mode = 0o600
                tar.addfile(info, io.BytesIO(data))
        self.report['files'] = {name: digest(data) for name, data in payload.items()}
        self.report['archive_sha256'] = digest(archive.read_bytes())
        self.save()
        return archive


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['package', 'deploy', 'source', 'push'])
    parser.add_argument('--host')
    parser.add_argument('--push-logs', action='store_true')
    args = parser.parse_args(argv)
    if args.action == 'deploy' and not args.host:
        parser.error('deploy requires --host')
    if args.push_logs and args.action != 'deploy':
        parser.error('--push-logs requires deploy')
    destination = target(args.host) if args.host else None
    p = Pipeline(args.action)
    ssh = ['ssh', '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes', '-o', 'ConnectTimeout=12']
    scp = ['scp', '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes', '-o', 'ConnectTimeout=12']
    remote_ready = False
    remote = '/home/ubuntu/civilization-reset-test/deploy-runs/' + p.run_id
    try:
        p.report['git_commit'] = p.run('git-head', ['git', 'rev-parse', 'HEAD'])
        p.report['dirty'] = bool(p.run('git-status', ['git', 'status', '--porcelain']))
        p.report['documentation_sha256'] = {
            path: digest((ROOT / path).read_bytes()) for path in [
                'README.md', 'AGENTS.md', 'docs/tasks/deployment-tools.md',
                'docs/AI_USAGE.md', 'docs/THIRD_PARTY_NOTICES.md',
                'docs/releases/BuildManifest.md', 'tools/protocols/local-test-v0.md']}
        p.report['engine'] = (ROOT / 'client/ProjectSettings/ProjectVersion.txt').read_text().strip()
        if args.action in ('package', 'deploy'):
            archive = p.package()
        if args.action == 'source':
            p.run('source-archive', ['git', 'archive', '--format=zip', '-o', str(p.out / 'source.zip'), 'HEAD'])
            p.report['archive_sha256'] = digest((p.out / 'source.zip').read_bytes())
        if args.action == 'push':
            branch = p.run('git-branch', ['git', 'symbolic-ref', '--short', 'HEAD'])
            p.run('git-push', ['git', 'push', 'origin', f'HEAD:refs/heads/{branch}'])
        if args.action == 'deploy':
            prepare_script = (
                'set -eu\nbase=/home/ubuntu/civilization-reset-test\n'
                'test -d "$base"; test ! -L "$base"; test ! -L "$base/deploy-runs"\n'
                'mkdir -p "$base/deploy-runs"\n' + f'mkdir -m 700 {remote}\n')
            p.run('remote-prepare', ssh + [destination, 'bash -se'], input=
                  prepare_script.encode('utf-8'))
            remote_ready = True
            p.run('upload', scp + [str(archive), destination + ':' + remote + '/package.tar.gz'])
            p.run('remote-deploy', ssh + [destination, 'bash -se'],
                  input=remote_script(p.run_id, p.report['archive_sha256']).encode('utf-8'))
            archive.unlink()  # Only this invocation's local transport archive.
        p.report['status'] = 'passed'
    except Exception as exc:
        p.report['status'] = 'failed'
        p.report['error'] = type(exc).__name__
        print(str(exc), file=sys.stderr)
    finally:
        p.report['finished_utc'] = datetime.now(timezone.utc).isoformat()
        p.save()
        if args.push_logs and remote_ready:
            try:
                p.run('push-logs', scp + [str(p.out / 'evidence.json'), destination + ':' + remote + '/evidence.json'])
            except Exception as exc:
                p.report['status'] = 'failed'
                print(str(exc), file=sys.stderr)
            p.save()
        print('Evidence: ' + str(p.out / 'evidence.json'))
    return 0 if p.report['status'] == 'passed' else 1


if __name__ == '__main__':
    sys.exit(main())
