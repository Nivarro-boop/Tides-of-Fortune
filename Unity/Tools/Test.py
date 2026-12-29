"""Tests of the Unity version.

python Unity/Tools/Test.py            rules only, without Unity (about 20 seconds)
python Unity/Tools/Test.py --window   picture and key tests in the test build (Build.ps1 -Tests)
python Unity/Tools/Test.py --net      server, two players, one refused; --net 32 for a full house
python Unity/Tools/Test.py taproom    single tests by name
Saves and logs go to .work/abnahme, never to the folder of the player.
"""
import argparse, concurrent.futures, os, re, shutil, subprocess, sys, time
from pathlib import Path

import soft
from sdk import dotnet

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / '.work' / 'lab'
PLAYER = Path(os.environ.get('TIDES_TEST_PLAYER', ROOT / '.work' / 'unity' / 'tests' / 'TidesOfFortune.exe'))
RUNS = ROOT / '.work' / 'abnahme'
SLOW = {'passages', 'polar', 'sail_bench', 'net_sail', 'net_campaign'}
WINDOW = set('''calls placeshots menus inputs first_trip playtest archipelago_view beauty bigyardshots bossshots captain gunshots harbor_view innshots
lighting netswim runtime sailshots streets swimshots townshots visual voyages yardshots display roomshots figures gestures voicebox sagashots harbourshots wharfshots squadshots'''.split())
PEERS = {'server', 'net_client'}
# diagnose needs an explicit profile argument and performs no checks by itself.
TOOLS = {'diagnose'}
BAD = re.compile(r'SCRIPT ERROR|Exception|^FAIL|FAULTS|[A-Z] FAIL |Attempt to set .* to NaN|Assertion failed|^ERROR:', re.M)


def names():
    return {re.search(r'test/(\w+)', r).group(1) for r in (ROOT / 'Unity/Tides/Assets/Game/Tests/TestRegistry.cs').read_text(encoding='utf-8').split('\n') if '"test/' in r}


def run(name, window, extra=(), limit=300):
    home = RUNS / 'runs' / name
    shutil.rmtree(home, ignore_errors=True)
    (home / 'user').mkdir(parents=True)
    log = home / 'log.txt'
    env = dict(os.environ, TIDES_USER=str(home / 'user'))
    if window:
        cmd = [str(PLAYER), '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-cap', '50', '-mute', '-user', str(home / 'user'), '-work', str(home), '-logFile', str(log), '-script', name, '--', *extra]
        out = subprocess.DEVNULL
    else:
        cmd = [dotnet(), str(WORK / 'bin' / 'lab.dll'), 'test/%s' % name, *extra]
        out = log.open('wb')
    t = time.time()
    try:
        code = soft.run(cmd, limit, stdout=out, stderr=subprocess.STDOUT, cwd=ROOT, env=env, creationflags=0x08000000)
    except subprocess.TimeoutExpired:
        code = 'too slow'
    if not window:
        out.close()
    text = log.read_text(encoding='utf-8', errors='replace') if log.exists() else ''
    bad = [l for l in text.split('\n') if BAD.search(l)]
    if not text.strip():
        bad.append('Test wrote no log')
    return name, code, bad, time.time() - t


def net(players, seconds, port):
    home = RUNS / ('net-' + str(players))
    shutil.rmtree(home, ignore_errors=True)
    home.mkdir(parents=True)
    procs = {}
    env = {k: v for k, v in os.environ.items() if k != 'TIDES_PASSWORD'}

    def start(name, script, *args):
        (home / name).mkdir()
        cmd = [str(PLAYER), '-batchmode', '-nographics', '-user', str(home / name), '-logFile', str(home / (name + '.txt'))] + ([] if script is None else ['-script', script]) + ['--', '--port=%d' % port, '--password=seawind', *args]
        procs[name] = subprocess.Popen(cmd, cwd=ROOT, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x08000000)

    def read(name):
        p = home / (name + '.txt')
        return p.read_text(encoding='utf-8', errors='replace') if p.exists() else ''
    try:
        start('server', None, '--slot=network-qa', '--bind=127.0.0.1', '--stats', '--duration=%d' % (seconds + (17 if players else 9)))
        for _ in range(200):
            if 'TIDES HOST READY' in read('server'):
                break
            time.sleep(.1)
        else:
            sys.exit('The server does not start:\n' + read('server')[-1500:])
        if players:
            for i in range(0, players, 8):
                start('load%d' % i, 'net_client', '--index=%d' % (i + 1), '--clients=%d' % min(8, players - i), '--stress', '--min=%d' % players, '--duration=%d' % seconds)
        else:
            start('captain', 'net_client', '--index=1', '--duration=%d' % seconds)
            start('guest', 'net_client', '--index=2', '--reconnect', '--duration=%d' % seconds)
            start('refused', 'net_client', '--index=3', '--password=wrong', '--reject', '--duration=3')
        end = time.time() + seconds + 45
        while time.time() < end and any(p.poll() is None for p in procs.values()):
            time.sleep(.25)
        failed = 0
        for n, p in procs.items():
            t = read(n)
            ok = p.poll() == 0 and not BAD.search(t) and ('SERVER_EXIT' if n == 'server' else 'NET PASS') in t
            failed += not ok
            print('%-10s %s' % (n, 'ok' if ok else 'FAILED, exit %s, see %s' % (p.poll(), home / (n + '.txt'))))
        return failed
    finally:
        for p in procs.values():
            if p.poll() is None:
                p.terminate()


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument('tests', nargs='*')
    a.add_argument('--window', action='store_true')
    a.add_argument('--net', type=int, nargs='?', const=0)
    a.add_argument('--slow', action='store_true', help='also the long calculations')
    a.add_argument('--jobs', type=int)
    a.add_argument('--port', type=int, default=28140)
    a.add_argument('--fast', action='store_true', help='use the whole computer instead of lowest priority and 4 threads')
    o = a.parse_args()
    if not o.fast:
        soft.calm()
    if (o.window or o.net is not None) and not PLAYER.exists():
        sys.exit('Test build missing: powershell -File Unity/Tools/Build.ps1 -Tests')
    if o.net is not None:
        sys.exit(net(o.net, 20 if o.net else 10, o.port))
    every = names() - PEERS
    unknown = set(o.tests) - every
    if unknown:
        sys.exit('Unknown: ' + ', '.join(sorted(unknown)))
    todo = o.tests or sorted(WINDOW & every if o.window else every - TOOLS - WINDOW - (set() if o.slow else SLOW))
    if any(not (o.window or t in WINDOW) for t in todo):
        b = subprocess.run([dotnet(), 'build', '-c', 'Release', '-v', 'q', '--nologo', '-nodeReuse:false', '-p:UseSharedCompilation=false', str(ROOT / 'Unity/Tools/Lab/lab.csproj')], capture_output=True, text=True, encoding='utf-8', errors='replace')
        if b.returncode:
            sys.exit((b.stdout + b.stderr)[-4500:] or 'Lab compilation failed')
    failed = 0
    with concurrent.futures.ThreadPoolExecutor(o.jobs or (1 if o.window else 2)) as pool:
        for name, code, bad, t in pool.map(lambda n: run(n, o.window or n in WINDOW), todo):
            ok = code == 0 and not bad
            failed += not ok
            print('%-18s %-6s %4.0f s  %s' % (name, 'ok' if ok else 'FAILED', t, '' if ok else 'exit %s %s' % (code, bad[0][:150] if bad else '')), flush=True)
    print('%d of %d failed' % (failed, len(todo)))
    return failed


if __name__ == '__main__':
    sys.exit(main())
