"""Prüft die Signatur eines Mac-Programms: Seitenprüfsummen aller Programmteile, Info.plist und jede Datei aus CodeResources."""
import base64, hashlib, os, plistlib, re, struct, sys
app = os.path.join(sys.argv[1], "Contents")
bad = []; seen = 0; pages = 0
def slices(b):
    if b[:4] == b"\xcf\xfa\xed\xfe": return [(0, len(b))]
    if b[:4] != b"\xca\xfe\xba\xbe": return []
    return [struct.unpack(">5I", b[8 + 20 * i:28 + 20 * i])[2:4] for i in range(struct.unpack(">I", b[4:8])[0])]
def plain(p): return open(p, "rb").read()
def cds(b, o):
    q = o + 32
    for _ in range(struct.unpack("<I", b[o + 16:o + 20])[0]):
        c, z = struct.unpack("<2I", b[q:q + 8])
        if c == 0x1d:
            s = o + struct.unpack("<I", b[q + 8:q + 12])[0]
            for i in range(struct.unpack(">I", b[s + 8:s + 12])[0]):
                t, x = struct.unpack(">2I", b[s + 12 + 8 * i:s + 20 + 8 * i])
                if t == 0 or 0x1000 <= t < 0x1005: yield s + x
        q += z
KIND = {1: hashlib.sha1, 2: hashlib.sha256}
main = os.path.join(app, "MacOS", os.listdir(os.path.join(app, "MacOS"))[0])
for d, _, fs in os.walk(app):
    for f in fs:
        p = os.path.join(d, f)
        with open(p, "rb") as h: magic = h.read(4)
        if magic not in (b"\xcf\xfa\xed\xfe", b"\xca\xfe\xba\xbe"): continue
        b = plain(p)
        for o, _n in slices(b):
            k = 0
            for c in cds(b, o):
                k += 1; seen += 1
                ho, _io, special, code, limit = struct.unpack(">5I", b[c + 16:c + 36]); size, kind, _, shift = struct.unpack("4B", b[c + 36:c + 40])
                make = KIND[kind]; step = 1 << shift
                for i in range(code):
                    pages += 1
                    if make(b[o + i * step:o + min(limit, (i + 1) * step)]).digest()[:size] != b[c + ho + i * size:c + ho + (i + 1) * size]: bad.append(f"{f}: Seite {i}")
                if p == main:
                    for n, q in ((1, os.path.join(app, "Info.plist")), (3, os.path.join(app, "_CodeSignature/CodeResources"))):
                        have = b[c + ho - n * size:c + ho - (n - 1) * size] if special >= n else b""
                        if not any(have): bad.append(f"Hauptprogramm bindet {os.path.basename(q)} nicht")
                        elif not os.path.exists(q) or make(plain(q)).digest()[:size] != have: bad.append(f"{os.path.basename(q)} passt nicht zur Signatur")
            if not k: bad.append(f"{f}: ohne Signatur")
res = os.path.join(app, "_CodeSignature/CodeResources")
if os.path.exists(res):
    r = plistlib.loads(plain(res)); known = r.get("files2", {})
    for n, v in known.items():
        q = os.path.join(app, n)
        if not os.path.exists(q): bad.append("fehlt: " + n); continue
        if isinstance(v, dict) and "hash2" in v and hashlib.sha256(plain(q)).digest() != v["hash2"]: bad.append("geändert: " + n)
    for d, _, fs in os.walk(app):
        for f in fs:
            n = os.path.relpath(os.path.join(d, f), app).replace("\\", "/")
            if n not in known and n not in ("Info.plist", "PkgInfo", "_CodeSignature/CodeResources") and not n.startswith("MacOS/"): bad.append("nicht erfasst: " + n)
    print("CodeResources:", len(known), "Dateien")
print(f"{seen} Signaturen, {pages} Seiten, {len(bad)} Fehler")
print("\n".join(bad[:25])); sys.exit(bool(bad))
