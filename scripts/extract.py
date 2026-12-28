"""Extract a DLL into a readable source directory."""
from pathlib import Path
from datetime import datetime, timezone
import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
from _paths import find_game_dir, find_workshop_dir, find_ilspycmd
GAME_DIR = find_game_dir()
GAME = (GAME_DIR / 'Probably Stolen_Data/Managed').resolve()
WORKSHOP = find_workshop_dir(GAME_DIR)


def now():
    return datetime.now(timezone.utc).isoformat()


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + '.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    temporary.replace(path)


def workshop_folder(workshop_id):
    mapping_path = ROOT / 'references/workshop-folders.json'
    mapping = json.loads(mapping_path.read_text()) if mapping_path.exists() else {}
    name = mapping.get(workshop_id)
    if name is None:
        existing = sorted((ROOT / 'extracted/workshop').glob(workshop_id + ' *'))
        assemblies = sorted((WORKSHOP / workshop_id).rglob('*.dll'))
        label = assemblies[0].stem if assemblies else 'Mod assets'
        label = re.sub(r'(?<=[a-z0-9])(?=[A-Z])', ' ', label)
        label = re.sub(r'[^A-Za-z0-9 +_-]', ' ', label)
        label = ' '.join(label.split()) or 'Mod assets'
        name = existing[0].name if existing else workshop_id + ' ' + label
        mapping[workshop_id] = name
        write_json(mapping_path, mapping)
    if Path(name).name != name or not name.startswith(workshop_id + ' '):
        raise ValueError('Invalid Workshop folder mapping')
    return ROOT / 'extracted/workshop' / name


def decompile(source, output, global_tool=False):
    source = Path(source).resolve(strict=True)
    sha = digest(source)
    output.mkdir(parents=True, exist_ok=True)
    tool = find_ilspycmd()
    command = ([tool] if global_tool else ['dotnet', 'run', 'ilspycmd']) + ['-p', '-o', str(output), '-r', str(GAME)]
    if source.is_relative_to(WORKSHOP):
        command += ['-r', str(source.parent)]
    command += [str(source)]
    log = output / 'ilspy.log'
    with log.open('w') as stream:
        result = subprocess.run(command, cwd=ROOT, stdout=stream, stderr=subprocess.STDOUT, check=False)
    if result.returncode or not any(output.glob('*.csproj')):
        raise RuntimeError(f'ILSpy failed for {source}: {log.read_text()[-2000:]}')
    if digest(source) != sha:
        raise RuntimeError(f'{source} changed during extraction; rerun refresh')
    return {'source': str(source), 'sha256': sha, 'captured_utc': now(), 'command': command, 'status': 'extracted'}


def extract(source, global_tool=False):
    source = Path(source).resolve(strict=True)
    if source.suffix.lower() != '.dll':
        raise ValueError('Expected a DLL')
    if source.is_relative_to(GAME):
        output = ROOT / 'extracted/game' / source.stem
    elif source.is_relative_to(WORKSHOP):
        relative = source.relative_to(WORKSHOP)
        output = workshop_folder(relative.parts[0]).joinpath(*relative.parts[1:-1], source.stem)
    else:
        raise ValueError('Source must be inside the game Managed or Workshop folders')
    # Full refresh owns the current index and asset synchronization.
    # This helper deliberately rebuilds only the requested source directory.
    output.parent.mkdir(parents=True, exist_ok=True)
    staging = Path(tempfile.mkdtemp(prefix='.extract-', dir=output.parent))
    try:
        record = decompile(source, staging, global_tool)
        if output.exists():
            shutil.rmtree(output)
        staging.rename(output)
        record['output'] = str(output)
        write_json(output / 'source.json', record)
        return record
    finally:
        if staging.exists():
            shutil.rmtree(staging)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('assembly', type=Path)
    parser.add_argument('--global-tool', action='store_true', help='Use installed ILSpy instead of dotnet run ilspycmd')
    args = parser.parse_args()
    print(json.dumps(extract(args.assembly, args.global_tool), indent=2))


if __name__ == '__main__':
    main()
