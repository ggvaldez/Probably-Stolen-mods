"""Portable Steam path discovery for Probably Stolen (App ID 4348910)."""
from pathlib import Path
import os
import re
import shutil

APP_ID = '4348910'
GAME_FOLDER = 'Probably Stolen'


def _steam_libraries():
    candidates = [
        Path.home() / '.local/share/Steam',
        Path.home() / '.steam/steam',
        Path('C:/Program Files (x86)/Steam'),
    ]
    libraries = []
    seen = set()

    def add(path):
        resolved = path.expanduser()
        if resolved not in seen and resolved.exists():
            seen.add(resolved)
            libraries.append(resolved)

    for root in candidates:
        add(root)
        vdf = root / 'steamapps/libraryfolders.vdf'
        if vdf.is_file():
            try:
                for match in re.findall(r'"path"\s+"([^"]+)"', vdf.read_text(errors='ignore')):
                    add(Path(match.replace('\\\\', '/')))
            except OSError:
                pass
    return libraries


def find_game_dir():
    env = os.environ.get('PROBABLY_STOLEN_GAME_DIR')
    if env:
        return Path(env).expanduser().resolve()
    for lib in _steam_libraries():
        game = lib / 'steamapps/common' / GAME_FOLDER
        if (game / 'Probably Stolen_Data/Managed').is_dir():
            return game.resolve()
    return (Path.home() / '.local/share/Steam/steamapps/common' / GAME_FOLDER).resolve()


def find_workshop_dir(game_dir=None):
    env = os.environ.get('PROBABLY_STOLEN_WORKSHOP_DIR')
    if env:
        return Path(env).expanduser().resolve()
    if game_dir is not None:
        sibling = game_dir.parent.parent / 'workshop/content' / APP_ID
        if sibling.is_dir():
            return sibling.resolve()
    for lib in _steam_libraries():
        ws = lib / 'steamapps/workshop/content' / APP_ID
        if ws.is_dir():
            return ws.resolve()
    return (Path.home() / '.local/share/Steam/steamapps/workshop/content' / APP_ID).resolve()


def find_ilspycmd():
    return shutil.which('ilspycmd') or str(Path.home() / '.dotnet/tools/ilspycmd')
