"""Schreibt einen Ordner als Mac-Abbild (.dmg): ISO 9660 mit Rock Ridge, also mit langen Namen, Ausführrechten und Verweisen.
Aufruf: MacImage.py <ordner> <ziel.dmg> <Name des Laufwerks>. Ein Verweis auf /Applications kommt von selbst dazu."""
import datetime, os, struct, sys
S = 2048
now = datetime.datetime.now(datetime.timezone.utc)
b16 = lambda n: struct.pack("<H", n) + struct.pack(">H", n)
b32 = lambda n: struct.pack("<I", n) + struct.pack(">I", n)
up = lambda n: (n + S - 1) // S
stamp = bytes((now.year - 1900, now.month, now.day, now.hour, now.minute, now.second, 0))
class Node:
    def __init__(s, name, path=None, link=None):
        s.name, s.path, s.link, s.kids, s.up, s.at, s.size, s.iso = name, path, link, [], None, 0, 0, b""
        s.dir = path is not None and os.path.isdir(path)
        s.run = False
        if path and not s.dir:
            s.size = os.path.getsize(path)
            with open(path, "rb") as f: s.run = f.read(4) in (b"\xcf\xfa\xed\xfe", b"\xca\xfe\xba\xbe")
        if s.dir:
            for n in sorted(os.listdir(path)): s.add(Node(n, os.path.join(path, n)))
    def add(s, k): k.up = s; s.kids.append(k)
def px(n):
    if n.link: mode = 0o120755
    elif n.dir: mode = 0o040755
    else: mode = 0o100755 if n.run else 0o100644
    links = 2 + sum(k.dir for k in n.kids) if n.dir else 1
    return b"PX" + bytes((36, 1)) + b32(mode) + b32(links) + b32(0) + b32(0)
ER = b"RRIP_1991A"; ED = b"THE ROCK RIDGE INTERCHANGE PROTOCOL PROVIDES SUPPORT FOR POSIX FILE SYSTEM SEMANTICS"
er = b"ER" + bytes((8 + len(ER) + len(ED), 1, len(ER), len(ED), 0, 1)) + ER + ED
def record(n, iso, su=b""):
    r = bytes((0,)) + b32(n.at) + b32(n.size) + stamp + bytes((2 if n.dir else 0, 0, 0)) + b16(1) + bytes((len(iso),)) + iso
    if len(iso) % 2 == 0: r += b"\0"
    r = bytes((0,)) + r + su
    if len(r) % 2: r += b"\0"
    assert len(r) < 256, n.name
    return bytes((len(r),)) + r[1:]
def own(n):
    raw = n.name.encode("utf-8"); s = b"NM" + bytes((5 + len(raw), 1, 0)) + raw + px(n)
    if n.link: # nur Verweise ab der Wurzel, /a/b
        parts = b"\x08\0" + b"".join(bytes((0, len(p))) + p for p in n.link.strip("/").encode().split(b"/"))
        s += b"SL" + bytes((5 + len(parts), 1, 0)) + parts
    return s
def table(n, ce):
    out = b""
    def put(r):
        nonlocal out
        if len(out) % S + len(r) > S: out += bytes(-len(out) % S)
        out += r
    first = px(n)
    if n.up is None: first = b"SP\x07\x01\xbe\xef\0" + first + b"CE\x1c\x01" + b32(ce) + b32(0) + b32(len(er))
    put(record(n, b"\0", first)); put(record(n.up or n, b"\1", px(n.up or n)))
    for k in sorted(n.kids, key=lambda k: k.iso): put(record(k, k.iso, own(k)))
    return out + bytes(-len(out) % S)
def main(src, dst, label):
    root = Node("", src); root.up = None
    if not any(k.name == "Applications" for k in root.kids): root.add(Node("Applications", link="/Applications"))
    dirs = [root]
    for d in dirs: # Breitensuche, so verlangt es die Pfadtabelle
        for i, k in enumerate(d.kids):
            k.iso = b"D%07d" % i if k.dir else b"F%07d.;1" % i
            if k.dir: dirs.append(k)
    order = {id(d): i + 1 for i, d in enumerate(dirs)}
    def paths(end):
        t = b""
        for d in dirs:
            i = d.iso or b"\0"
            t += bytes((len(i), 0)) + struct.pack(end + "IH", d.at, order[id(d.up or d)]) + i + (b"\0" if len(i) % 2 else b"")
        return t
    ptn = len(paths("<")); at = 18; small = at; at += up(ptn); big = at; at += up(ptn); ce = at; at += 1
    for d in dirs: d.size = len(table(d, ce)); d.at = at; at += d.size // S
    files = [k for d in dirs for k in d.kids if k.path and not k.dir]
    for f in files: f.at = at if f.size else 0; at += up(f.size)
    end = at + 150 # Auslauf wie üblich
    text = lambda s, n: s.encode("ascii").ljust(n)[:n]
    day = text(now.strftime("%Y%m%d%H%M%S00"), 16) + b"\0"; none = b"0" * 16 + b"\0"
    pvd = b"\x01CD001\x01\0" + text("", 32) + text(label, 32) + bytes(8) + b32(end) + bytes(32) + b16(1) + b16(1) + b16(S) + b32(ptn)
    pvd += struct.pack("<2I", small, 0) + struct.pack(">2I", big, 0) + record(root, b"\0") + text("", 128 * 4) + text("", 37 * 3) + day + day + none + none + b"\x01\0"
    with open(dst, "wb") as o:
        o.write(bytes(16 * S)); o.write(pvd.ljust(S, b"\0")); o.write(b"\xffCD001\x01".ljust(S, b"\0"))
        for t in (paths("<"), paths(">"), er): o.write(t + bytes(-len(t) % S))
        for d in dirs: assert o.tell() == d.at * S; o.write(table(d, ce))
        for f in files:
            if not f.size: continue
            assert o.tell() == f.at * S
            with open(f.path, "rb") as i:
                while c := i.read(1 << 22): o.write(c)
            o.write(bytes(-f.size % S))
        o.write(bytes(150 * S)); assert o.tell() == end * S
    print(f"{dst}: {len(files)} Dateien, {end * S / 1e6:.0f} MB")
main(*sys.argv[1:4])
