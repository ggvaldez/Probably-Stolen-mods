from pathlib import Path
import hashlib, json, xml.etree.ElementTree as ET
from datetime import datetime, timezone
from _paths import find_game_dir, find_workshop_dir

ROOT = Path(__file__).resolve().parents[1]
GAME = find_game_dir()
WORKSHOP = find_workshop_dir(GAME)


def assembly(p):
    return {'path': str(p), 'sha256': hashlib.sha256(p.read_bytes()).hexdigest(), 'bytes': p.stat().st_size}


def main():
    mods = []
    if WORKSHOP.is_dir():
        for folder in sorted(WORKSHOP.iterdir()):
            if not folder.is_dir():
                continue
            manifest = folder / 'manifest.xml'
            item = {'workshop_id': folder.name, 'path': str(folder), 'assemblies': [assembly(p) for p in sorted(folder.rglob('*.dll'))]}
            if manifest.exists():
                item['manifest_xml'] = manifest.read_text(encoding='utf-8-sig')
                try:
                    tree = ET.fromstring(item['manifest_xml'])
                    item['metadata'] = {k: tree.findtext(k) for k in ['ID', 'Name', 'Author', 'ModVersion', 'Description']}
                except ET.ParseError as e:
                    item['manifest_error'] = str(e)
            mods.append(item)
    data = {
        'captured_utc': datetime.now(timezone.utc).isoformat(),
        'game_path': str(GAME),
        'workshop_path': str(WORKSHOP),
        'game_assemblies': [assembly(p) for p in sorted((GAME / 'Probably Stolen_Data/Managed').glob('*.dll'))],
        'workshop_mods': mods,
    }
    out = ROOT / 'references/inventory.json'
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f"Inventoried {len(data['game_assemblies'])} game DLLs and {len(mods)} Workshop folders.")


if __name__ == '__main__':
    main()
