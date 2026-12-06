"""Read-only checks for Tuanzi management files; not desktop/product tests."""
from pathlib import Path
import argparse
import re
import subprocess
import sys
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = [
    'README.md', 'AGENTS.md', '.gitignore', '.gitattributes',
    '.agents/skills/pet-asset-pipeline/SKILL.md',
    '.agents/skills/desktop-pet-qa/SKILL.md',
    'docs/PRD.md', 'docs/architecture.md', 'docs/PROJECT_STATUS.md',
    'docs/roadmap.md', 'docs/character-bible.md', 'docs/asset-pipeline.md',
    'docs/asset-manifest.md', 'docs/QA-plan.md', 'docs/risks.md',
    'docs/task-template.md', 'docs/development-workflow.md',
    'docs/openviking.md', 'docs/environment-audit.md',
    'docs/DECISIONS/ADR-template.md', 'docs/tasks/README.md',
    'docs/tasks/P0-001-engineering-baseline.md', 'docs/baseline-verification.md',
    'tools/check_baseline.py',
    'assets/reference-approved/.gitkeep', 'assets/candidates/.gitkeep',
    'assets/approved/.gitkeep', 'tests/.gitkeep',
]

def git(*args):
    return subprocess.run(['git', '-C', str(ROOT), *args],
                          capture_output=True, text=True, encoding='utf-8')

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--initial-git', action='store_true',
                        help='Also require the pre-first-commit main baseline.')
    args = parser.parse_args()
    failures = []
    links = 0
    for name in REQUIRED:
        path = ROOT / name
        if not path.is_file():
            failures.append(f'missing file: {name}')
            continue
        raw = path.read_bytes()
        if not raw:
            failures.append(f'empty file: {name}')
        try:
            content = raw.decode('utf-8')
        except UnicodeDecodeError:
            failures.append(f'not UTF-8: {name}')
            continue
        if b'\r' in raw or raw.startswith(b'\xef\xbb\xbf'):
            failures.append(f'expected LF and no BOM: {name}')
        if any(line.rstrip(' \t') != line for line in content.splitlines()):
            failures.append(f'trailing whitespace: {name}')
        if path.suffix == '.md':
            for target in re.findall(r'\[[^\]\n]+\]\(([^)\n]+)\)', content):
                target = target.strip('<>')
                if urlsplit(target).scheme or target.startswith('#'):
                    continue
                resolved = (path.parent / unquote(target.split('#')[0])).resolve()
                links += 1
                if not resolved.is_relative_to(ROOT) or not resolved.exists():
                    failures.append(f'broken/outside local link: {name}: {target}')
    for skill in ['pet-asset-pipeline', 'desktop-pet-qa']:
        path = ROOT / '.agents/skills' / skill / 'SKILL.md'
        if path.exists():
            content = path.read_text(encoding='utf-8')
            match = re.match(r'\A---\n(.*?)\n---\n', content, re.S)
            if not match or f'name: {skill}' not in match.group(1):
                failures.append(f'invalid skill identity: {skill}')
            elif not re.search(r'^description: .+', match.group(1), re.M):
                failures.append(f'missing skill description: {skill}')
    # Verify declared task status is reflected in both summaries.
    task = ROOT / 'docs/tasks/P0-001-engineering-baseline.md'
    if task.exists():
        match = re.search(r'当前状态：([A-Z_]+)', task.read_text(encoding='utf-8'))
        status = match.group(1) if match else None
        if status not in {'BACKLOG', 'READY', 'IN_PROGRESS', 'REVIEW', 'BLOCKED', 'DONE'}:
            failures.append('invalid task state')
        else:
            for name in ['docs/tasks/README.md', 'docs/PROJECT_STATUS.md']:
                lines = (ROOT / name).read_text(encoding='utf-8').splitlines()
                if not any('P0-001' in line and status in line for line in lines):
                    failures.append(f'task state out of sync: {name}')
    # Test ignore behavior using nonexistent sample paths; no private files are created.
    private_samples = [
        '.env', '.env.local', 'settings/credentials.json', 'private/test.key',
        'private/test.pfx', 'assets/candidates/batch/frame.png',
        'assets/reference-approved/v1/master.png', 'assets/approved/pet/v1/frame.png',
        'private/home-video.mp4', '.openviking/config.json',
        'output/qa/run/screenshot.png', 'logs/run.log',
    ]
    if not (ROOT / '.git').is_dir():
        failures.append('missing local Git repository')
    else:
        for sample in private_samples:
            if git('check-ignore', '-q', '--', sample).returncode != 0:
                failures.append(f'private/generated path not ignored: {sample}')
        for marker in ['assets/candidates/.gitkeep', 'assets/approved/.gitkeep',
                       'assets/reference-approved/.gitkeep']:
            if git('check-ignore', '-q', '--', marker).returncode != 1:
                failures.append(f'directory marker unexpectedly ignored: {marker}')
        if args.initial_git:
            branch = git('symbolic-ref', '--short', 'HEAD')
            if branch.returncode or branch.stdout.strip() != 'main':
                failures.append('initial branch must be main')
            if git('rev-parse', '--verify', 'HEAD').returncode == 0:
                failures.append('initial baseline must have no commit')
            remote = git('remote')
            if remote.returncode or remote.stdout.strip():
                failures.append('initial baseline must have no remote')
            index = git('ls-files', '--cached')
            if index.returncode or index.stdout.strip():
                failures.append('initial baseline must have an empty index')
            untracked = git('ls-files', '--others', '--exclude-standard')
            if untracked.returncode:
                failures.append('cannot enumerate initial files')
            elif set(untracked.stdout.splitlines()) != set(REQUIRED):
                failures.append('initial visible file set differs from required manifest')
            if not status or status != 'REVIEW':
                failures.append('initial task must remain REVIEW')
    if failures:
        for failure in failures:
            print('FAIL:', failure)
        return 1
    print(f'PASS: {len(REQUIRED)} required nonempty UTF-8/LF files; {links} local links')
    print(f'PASS: 2 Skill identities; task status synchronized; {len(private_samples)} ignore samples')
    if args.initial_git:
        print('PASS: main; no commit, remote or staged files; exact initial manifest; REVIEW')
    print('LIMIT: structure checks only; no application, desktop or memory-loop validation')
    return 0

if __name__ == '__main__':
    sys.exit(main())
