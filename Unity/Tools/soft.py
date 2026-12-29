"""Runs a command gently: lowest priority and 4 processor threads, inherited by everything it starts.

python Unity/Tools/soft.py <command> [arguments]
"""
import ctypes
import os
import subprocess
import sys
import time

THREADS = 4


def calm():
    """This process and all its later children give way to everything else on the computer."""
    if os.name != 'nt':
        return
    k = ctypes.WinDLL('kernel32')
    k.GetCurrentProcess.restype = ctypes.c_void_p
    k.SetProcessAffinityMask.argtypes = [ctypes.c_void_p, ctypes.c_size_t]
    k.SetPriorityClass.argtypes = [ctypes.c_void_p, ctypes.c_uint32]
    me = k.GetCurrentProcess()
    k.SetPriorityClass(me, 0x40)
    n = os.cpu_count() or 1
    if n > THREADS:
        k.SetProcessAffinityMask(me, ((1 << THREADS) - 1) << (n - THREADS))


def run(cmd, seconds=None, **kw):
    """Like subprocess.call. The window of the program goes behind all others and never takes the focus."""
    p = subprocess.Popen(cmd, **kw)
    end = time.time() + 12
    limit = None if seconds is None else time.time() + seconds
    while time.time() < end and p.poll() is None:
        if behind(p.pid):
            end = min(end, time.time() + 3)
        time.sleep(.1)
    try:
        return p.wait(None if limit is None else max(1, limit - time.time()))
    except subprocess.TimeoutExpired:
        p.kill()
        p.wait()
        raise


def behind(pid):
    if os.name != 'nt':
        return False
    u = ctypes.WinDLL('user32')
    u.SetWindowPos.argtypes = [ctypes.c_void_p, ctypes.c_void_p] + [ctypes.c_int] * 4 + [ctypes.c_uint]
    kind = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
    found = []

    def look(w, _):
        owner = ctypes.c_uint32()
        u.GetWindowThreadProcessId(ctypes.c_void_p(w), ctypes.byref(owner))
        if owner.value == pid and u.IsWindowVisible(ctypes.c_void_p(w)):
            found.append(w)
        return True
    u.EnumWindows(kind(look), None)
    for w in found:
        # HWND_BOTTOM; keep size and place, do not activate.
        u.SetWindowPos(w, 1, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010)
    return bool(found)


if __name__ == '__main__':
    calm()
    if os.path.isfile(sys.argv[1]):
        sys.argv[1] = os.path.abspath(sys.argv[1])
    sys.exit(run(sys.argv[1:]))
