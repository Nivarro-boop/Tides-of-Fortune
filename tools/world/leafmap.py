"""Cells of the leaf atlas (x, y, width, height) in units of 256 pixels, y from the top. Shared by foliage.py and nature.py."""
SIZE = 8
CELLS = {
    "palm": (0, 0, 8, 1.4), "dry": (0, 1.4, 8, .6),
    "fern": (0, 2, 4, 1), "banana": (4, 2, 4, 1),
    "agave": (0, 3, 4, .5), "yucca": (0, 3.5, 4, .5), "vine": (4, 3, 4, 1),
    "broad": (0, 4, 2, 2), "small": (2, 4, 2, 2), "cedar": (4, 4, 2, 2), "hibiscus": (6, 4, 2, 2),
    "grass": (0, 6, 2, 2), "straw": (2, 6, 2, 2), "flowers": (4, 6, 2, 2), "reed": (6, 6, 2, 2),
}


def patch(name, inset=.012):
    """u0, v0, u1, v1 of a cell in texture space (v from the top)."""
    x, y, w, h = CELLS[name]
    return (x + inset) / SIZE, (y + inset) / SIZE, (x + w - inset) / SIZE, (y + h - inset) / SIZE
