"""Finds a .NET SDK for the tools: the one on PATH, else the one that Unity brings along."""
import functools, os, re, shutil, subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def bundled():
    """dotnet.exe of the installed Unity editors, the version of this project first, then the newest."""
    text = (ROOT / 'Unity/Tides/ProjectSettings/ProjectVersion.txt').read_text(encoding='utf-8')
    own = re.search(r'm_EditorVersion: (\S+)', text).group(1)
    programs = Path(os.environ.get('ProgramFiles', 'C:/Program Files'))
    places = {p.name: p for p in (programs / 'Unity/Hub/Editor').glob('*')}
    places.update({p.name[6:]: p for p in programs.glob('Unity 6*')})
    order = sorted(places, key=lambda v: (v == own, [int(n) for n in re.findall(r'\d+', v)]), reverse=True)
    return [exe for v in order for exe in [places[v] / 'Editor/Data/DotNetSdk/dotnet.exe'] if exe.is_file()]


@functools.lru_cache(None)
def dotnet():
    """Path of dotnet with an SDK. A plain runtime on PATH does not count: it can not build."""
    own = shutil.which('dotnet')
    if own and subprocess.run([own, '--list-sdks'], capture_output=True, text=True).stdout.strip():
        return own
    found = bundled()
    if not found:
        raise SystemExit('No .NET SDK found. Install Unity with the Hub or a .NET SDK.')
    return str(found[0])


if __name__ == '__main__':
    print(dotnet())
