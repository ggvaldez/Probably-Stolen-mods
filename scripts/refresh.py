"""Refresh plain reference folders: original assets, with source replacing DLLs."""
from pathlib import Path
import argparse
import fcntl
import json
import shutil
import sys
import tempfile
import extract
import inventory

LAYOUT = 'plain-source-v1'


def package_entries(folder):
    entries = []
    for path in sorted(folder.rglob('*')):
        if path.is_symlink():
            raise ValueError(f'Symlinks are not supported: {path}')
        if path.is_file():
            entries.append({'path': path.relative_to(folder).as_posix(), 'bytes': path.stat().st_size, 'sha256': extract.digest(path)})
    return entries


def valid_output(record):
    output = Path(record['output'])
    return output.is_dir() and record.get('output_files') == package_entries(output)


def refresh(global_tool=False, all_game=False):
    references = extract.ROOT / 'references'
    current_path = references / 'current.json'
    previous = json.loads(current_path.read_text()) if current_path.exists() else {}
    if previous.get('layout') != LAYOUT:
        previous = {}
    report = {'layout': LAYOUT, 'started_utc': extract.now(), 'assemblies': [], 'packages': [], 'errors': []}
    if not extract.GAME.is_dir() or not extract.WORKSHOP.is_dir():
        raise RuntimeError('Game Managed and Workshop paths must both be available')
    game_sources = sorted(extract.GAME.glob('*.dll' if all_game else 'Assembly-CSharp*.dll'))
    if not game_sources:
        raise RuntimeError('No game assemblies found')
    # Continue refreshing previously requested game dependencies, too.
    for item in previous.get('assemblies', []):
        path = Path(item['source'])
        if path.is_relative_to(extract.GAME) and path.is_file() and path not in game_sources:
            game_sources.append(path)
    old_assemblies = {item['source']: item for item in previous.get('assemblies', [])}
    old_packages = {item['source']: item for item in previous.get('packages', [])}
    extracted = extract.ROOT / 'extracted'
    extracted.mkdir(parents=True, exist_ok=True)
    queued = []
    with tempfile.TemporaryDirectory(prefix='.refresh-', dir=extracted) as temporary:
        staging_root = Path(temporary)
        for source in game_sources:
            try:
                output = extracted / 'game' / source.stem
                sha = extract.digest(source)
                old = old_assemblies.get(str(source))
                if old and old['sha256'] == sha and valid_output(old):
                    report['assemblies'].append(dict(old, status='unchanged'))
                    continue
                staging = staging_root / 'game' / source.stem
                record = extract.decompile(source, staging, global_tool)
                record.update(output=str(output), output_files=package_entries(staging))
                report['assemblies'].append(record)
                queued.append((staging, output))
            except Exception as error:
                report['errors'].append({'source': str(source), 'error': str(error)})
        for folder in sorted(extract.WORKSHOP.iterdir()):
            if not folder.is_dir():
                continue
            try:
                entries = package_entries(folder)
                output = extract.workshop_folder(folder.name)
                old = old_packages.get(str(folder))
                if old and old['files'] == entries and valid_output(old):
                    report['packages'].append(dict(old, status='unchanged'))
                    report['assemblies'].extend(dict(item, status='unchanged') for item in previous.get('assemblies', []) if Path(item['source']).is_relative_to(folder))
                    continue
                staging = staging_root / 'workshop' / output.name
                staging.mkdir(parents=True)
                dlls = [entry for entry in entries if Path(entry['path']).suffix.lower() == '.dll']
                source_dirs = {str(Path(item['path']).with_suffix('')) for item in dlls}
                if len(source_dirs) != len(dlls):
                    raise ValueError('DLL source folder collision')
                original_paths = {item['path'] for item in entries}
                for directory in source_dirs:
                    if directory in original_paths or (folder / directory).is_file():
                        raise ValueError(f'DLL source directory would overwrite an existing asset: {directory}')
                for directory in folder.rglob('*'):
                    if directory.is_dir():
                        (staging / directory.relative_to(folder)).mkdir(parents=True, exist_ok=True)
                for entry in entries:
                    relative = Path(entry['path'])
                    source = folder / relative
                    destination = staging / relative
                    if relative.suffix.lower() != '.dll':
                        destination.parent.mkdir(parents=True, exist_ok=True)
                        shutil.copy2(source, destination)
                        if extract.digest(destination) != entry['sha256']:
                            raise RuntimeError(f'Asset changed while copying: {source}')
                        continue
                    code = destination.with_suffix('')
                    old_code = old_assemblies.get(str(source))
                    if old_code and old_code['sha256'] == entry['sha256'] and valid_output(old_code):
                        shutil.copytree(old_code['output'], code)
                        record = dict(old_code, status='unchanged')
                    else:
                        record = extract.decompile(source, code, global_tool)
                    record.update(output=str(output / relative.with_suffix('')), output_files=package_entries(code))
                    report['assemblies'].append(record)
                if package_entries(folder) != entries:
                    raise RuntimeError('Mod changed during refresh; rerun')
                report['packages'].append({'source': str(folder), 'output': str(output), 'files': entries, 'output_files': package_entries(staging), 'status': 'refreshed'})
                queued.append((staging, output))
            except Exception as error:
                report['errors'].append({'source': str(folder), 'error': str(error)})
        # Recheck installed inputs before replacing any last successful references.
        for item in report['assemblies']:
            if not Path(item['source']).is_file() or extract.digest(Path(item['source'])) != item['sha256']:
                report['errors'].append({'source': item['source'], 'error': 'DLL changed during refresh; rerun'})
        for item in report['packages']:
            if package_entries(Path(item['source'])) != item['files']:
                report['errors'].append({'source': item['source'], 'error': 'Mod changed during refresh; rerun'})
        if not report['errors']:
            for staging, output in queued:
                output.parent.mkdir(parents=True, exist_ok=True)
                if output.exists():
                    shutil.rmtree(output)
                staging.rename(output)
            active = {Path(item['output']) for key in ['packages', 'assemblies'] for item in report[key]}
            for key in ['packages', 'assemblies']:
                for item in previous.get(key, []):
                    path = Path(item['output'])
                    if key == 'assemblies' and Path(item['source']).is_relative_to(extract.WORKSHOP):
                        continue  # The enclosing mod folder is replaced as a whole.
                    if path not in active and path.exists() and path.resolve().is_relative_to(extracted.resolve()):
                        shutil.rmtree(path)
    report['finished_utc'] = extract.now()
    report['status'] = 'failed' if report['errors'] else 'complete'
    extract.write_json(references / 'refresh-results.json', report)
    if not report['errors']:
        extract.write_json(current_path, report)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--global-tool', action='store_true', help='Use installed ILSpy')
    parser.add_argument('--all-game', action='store_true', help='Also extract all Managed dependencies')
    args = parser.parse_args()
    references = extract.ROOT / 'references'
    references.mkdir(parents=True, exist_ok=True)
    with (references / '.refresh.lock').open('w') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise SystemExit('Another refresh is running')
        inventory.main()
        result = refresh(args.global_tool, args.all_game)
    print(f"{result['status']}: {len(result['assemblies'])} DLLs, {len(result['packages'])} mod folders; "
          f"{sum(item['status'] == 'extracted' for item in result['assemblies'])} decompiled, "
          f"{sum(item['status'] == 'refreshed' for item in result['packages'])} mod folders refreshed.")
    for error in result['errors']:
        print(error['source'] + ': ' + error['error'], file=sys.stderr)
    return 1 if result['errors'] else 0


if __name__ == '__main__':
    sys.exit(main())
