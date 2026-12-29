"""Adds names that new C# code uses on a Var to Code/Var.Members.cs. Run it when the compiler reports CS1061 for 'Var'."""
import re, subprocess, sys
from pathlib import Path

from sdk import dotnet

ROOT = Path(__file__).resolve().parents[2]
TABLE = ROOT / 'Unity/Tides/Assets/Game/Code/Var.Members.cs'
WORDS = set('base bool char class const decimal default double event float in int is lock long new null object out params ref short string switch this uint'.split())


def missing():
    b = subprocess.run([dotnet(), 'build', '-c', 'Release', '-v', 'q', '--nologo', str(ROOT / 'Unity/Tools/Lab/lab.csproj')], capture_output=True, text=True, encoding='utf-8', errors='replace')
    out = set()
    for l in b.stdout.split('\n'):
        m = re.search(r"([^\s(]+\.cs)\((\d+),(\d+)\): error CS(?:1061|7036|1501)", l)
        if not m or "Var" not in l:
            continue
        path = Path(re.search(r"^\s*(.*?\.cs)\(", l).group(1))
        row = path.read_text(encoding='utf-8').split('\n')[int(m.group(2)) - 1]
        rest = row[int(m.group(3)) - 1:]
        n = re.match(r'@?(\w+)', rest)
        if not n:
            continue
        name, at = n.group(1), n.end()
        if rest[at:at + 1] != '(':
            out.add((name, -1))
            continue
        depth = count = 0
        text = rest[at + 1:].strip()
        if not text.startswith(')'):
            count = 1
            inside = False
            for i, c in enumerate(text):
                if c == '"' and text[i - 1] != '\\':
                    inside = not inside
                if inside:
                    continue
                if c in '([{':
                    depth += 1
                elif c in ')]}':
                    if depth == 0:
                        break
                    depth -= 1
                elif c == ',' and depth == 0:
                    count += 1
        out.add((name, count))
    return out, b


def main():
    added = set()
    for _ in range(6):
        todo, build = missing()
        todo -= added
        if not todo:
            break
        s = TABLE.read_text(encoding='utf-8')
        keys, rows = '', ''
        for name, n in sorted(todo):
            safe = '@' + name if name in WORDS else name
            if n < 0:
                if not re.search(r'Key %s=' % re.escape(safe), s):
                    keys += '\tpublic static readonly Key %s=new Key("%s");\n' % (safe, name)
                rows += '\tpublic Var %s\n\t{\n\t\tget{if(O_ is Dict d_)return d_.Get(Keys.%s);if(O_ is ClassRef c_)return Reflect.GetStatic(c_.type,"%s");return Found(this,"%s");}\n\t\tset{if(O_ is Dict d_){d_.Set(Keys.%s,value);return;}Put(this,"%s",value);}\n\t}\n' % (safe, safe, name, name, safe, name)
            else:
                a = ['a%d' % i for i in range(n)]
                rows += '\tpublic Var %s(%s){var p_=new Var[]{%s};if(O_ is ClassRef c_)return Reflect.CallStatic(c_.type,"%s",p_);return Ask(this,"%s",p_);}\n' % (safe, ','.join('Var ' + x for x in a), ','.join(a), name, name)
        cut = s.index('\n}\npublic partial struct Var\n{\n')
        s = s[:cut + 1] + keys + s[cut + 1:]
        end = s.rindex('\n}\n}')
        s = s[:end + 1] + rows + s[end + 1:]
        TABLE.write_text(s, encoding='utf-8', newline='\n')
        added |= todo
        print('added', ', '.join(n if k < 0 else '%s/%d' % (n, k) for n, k in sorted(todo)))
    left = sorted({l.strip() for l in build.stdout.split('\n') if 'error' in l})
    print('\n'.join(left[:20]) or 'ok')
    return bool(left)


if __name__ == '__main__':
    sys.exit(main())
