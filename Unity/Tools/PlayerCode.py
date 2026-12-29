"""Build only Tides C# for an existing Windows Mono player of this project.

Keeps the original player intact. For new scenes, Unity packages, assets in
Resources, shaders or player settings use the regular Unity build instead.
"""
import argparse
from pathlib import Path
import os, shutil, subprocess

from sdk import dotnet as find_sdk

ROOT = Path(__file__).resolve().parents[2]
GAME = ROOT / "Unity/Tides/Assets/Game"
STAGE = ROOT / ".work/abnahme"
DATA = "TidesOfFortune_Data"

def compile_game(dst, test):
    dotnet = find_sdk()
    version = subprocess.check_output([dotnet, "--version"], text=True).strip()
    csc = Path(dotnet).parent / "sdk" / version / "Roslyn/bincore/csc.dll"
    if not csc.exists():
        raise SystemExit(f"C# compiler missing in {csc.parent}")
    managed = dst / DATA / "Managed"
    refs = sorted(f for f in managed.glob("*.dll") if f.stem not in ("Tides", "Tides.Tests", "Assembly-CSharp"))
    def build(name, dirs):
        output = managed / (name + ".dll")
        sources = sorted(f for d in dirs for f in (GAME / d).rglob("*.cs"))
        rsp = STAGE / (name + ("-qa" if test else "-player") + ".rsp")
        args = ["-nologo", "-nostdlib+", "-target:library", "-optimize+", "-deterministic+",
                "-unsafe+", "-langversion:9", "-utf8output", "-nowarn:0162,0219,0414,0649,0169,0108,0114,0618",
                "-define:UNITY_STANDALONE_WIN,UNITY_STANDALONE,UNITY_6000_7_OR_NEWER" + (",TIDES_TESTS" if test else ""),
                f'-out:"{output}"']
        args.extend(f'-r:"{p}"' for p in refs)
        args.extend(f'"{p}"' for p in sources)
        rsp.write_text(chr(10).join(args), encoding="utf-8-sig")
        subprocess.run([dotnet, str(csc), "-noconfig", "@" + str(rsp)], check=True)
        refs.append(output)
        print(name, len(sources), "files", output.stat().st_size, "bytes", flush=True)
    build("Tides", ["Code", "Runtime", "Unity"])
    if test:
        build("Tides.Tests", ["Tests"])

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--tests", action="store_true")
    parser.add_argument("--fresh", action="store_true")
    opt = parser.parse_args()
    base = ROOT / (".work/unity/tests" if opt.tests else "dist/Unity")
    dst = STAGE / ("tests" if opt.tests else "player")
    if not (base / DATA / "Managed/Tides.dll").is_file():
        raise SystemExit("Existing project player required. See Build.ps1.")
    if not (dst / DATA / "data.unity3d").exists() or opt.fresh:
        for folder in (DATA,"D3D12","MonoBleedingEdge"):
            shutil.copytree(base / folder, dst / folder, dirs_exist_ok=True)
        for f in base.iterdir():
            if f.suffix.lower() in (".dll",".exe"):
                shutil.copy2(f, dst / f.name)
    source = GAME.parent / "StreamingAssets"
    for f in source.rglob("*"):
        if f.is_file() and f.suffix.lower() != ".meta":
            dest = dst / DATA / "StreamingAssets" / f.relative_to(source)
            if not dest.is_file() or f.stat().st_size != dest.stat().st_size or f.stat().st_mtime_ns != dest.stat().st_mtime_ns:
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(f, dest)
    compile_game(dst, opt.tests)
    print(dst / "TidesOfFortune.exe")

if __name__ == "__main__":
    main()
