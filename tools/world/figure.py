"""Joints, bone weights and dyes shared by flesh.py, wardrobe.py and people.py."""
import math
import sys
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from sculpt import Clay, ramp, turn

SKIN, HAIR_, COAT, ACCENT = 1, 2, 3, 4
WET = 7
# Joints in the rest pose, metres above the sole. Bones: see LABELS in ArtSailor.cs.
HIPS, RIBS, NECK, SHOULDER, ELBOW, WRIST, HIP, KNEE, EYE = .965, 1.09, 1.485, 1.432, 1.147, .897, .925, .505, 1.672
# Bones beyond the old sixteen: hands that open and close.
OPEN_R, FIST_R, OPEN_L, FIST_L = 16, 17, 18, 19
LEVELS = ["", "_mid", "_far"]
ARM_X, LEG_X = .187, .096


class Body(Part):
    """Part whose corners also know their bones."""

    def __init__(self, seed=1, bevel=.004):
        super().__init__(seed, bevel)
        self.wgt = []
        self.bones = rigid(2)

    def emit(self, p, n, uv, dye, mat=MATTER):
        k = len(self.pos)
        super().emit(p, n, uv, dye, mat)
        if len(self.pos) > k:
            self.wgt.append(self.bones(self.pos[-1]))

    def done(self, name, ao=.12, rays=20, strength=.75):
        return finish(self, name, ao, rays, None, strength, extra=np.concatenate(self.wgt))


def rigid(bone):
    return lambda p: np.stack([np.full(len(p), float(bone)), np.zeros(len(p))], 1)


def joint(a, b, lo, hi, axis=1):
    """Weight moves from bone a (at hi) to bone b (at lo) along an axis."""
    return lambda p: np.stack([np.full(len(p), a + 32. * b), 1 - ramp(lo, hi, p[:, axis])], 1)


def tint(layer, slot, fn=None):
    """Dye from multipliers fn(p, n) → (…, 3)."""
    code = (LAYERS.index(layer) + 32 * slot) / 255

    def out(p, n):
        c = np.ones((len(p), 4))
        c[:, 3] = code
        if fn is not None:
            c[:, :3] = np.clip(fn(p, n), 0, 1)
        return c
    return out
