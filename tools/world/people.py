"""Blender 5.3 • people: heads, hands, hair, clothes, hats and weapons for the crew rig.

blender -b --factory-startup --python-exit-code 1 -P tools/world/people.py [-- part names]
Without names: assets/world/people.glb and tools/world/people.blend, with names: .work/trial_<first>.glb.
Bodies are sculpted as distance fields, garments fall as cloth over them.
Dye slots: 1 skin, 2 hair, 3 coat, 4 accent. Second UV map: bone a + 32 * bone b, weight of b.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from figure import *
from flesh import *
from wardrobe import *

JOBS = {}


def job(name, fn, *args):
    JOBS[name] = (fn, args)


for lod in range(3):
    for v in range(3):
        job("Head%d%s" % (v, LEVELS[lod]), head, v, lod)
        job("Hair%d%s" % (v, LEVELS[lod]), mane, v, lod)
    for v in (1, 2):
        job("Beard%d%s" % (v, LEVELS[lod]), beard, v, lod)
    job("Eyes" + LEVELS[lod], eyeballs, lod)
    job("Open" + LEVELS[lod], hands, "Open", lod)
    job("Fist" + LEVELS[lod], hands, "Fist", lod)
    job("Forearm" + LEVELS[lod], forearm, lod)
for v in range(3):
    job("Brows%d" % v, brows, v)
# Garments write all their levels at once.
job("Torso1", torso_shirt)
for v in range(4):
    job("Sleeve%d" % v, sleeve, v)
    job("Feet%d" % v, footwear, v)
for v in range(3):
    job("Legs%d" % v, trousers, v)

if __name__ == "__main__":
    fresh()
    names = wanted()
    for key, (fn, args) in JOBS.items():
        if not names or key in names:
            fn(*args)
    export("people" if not names else "trial_" + names[0], not names)
