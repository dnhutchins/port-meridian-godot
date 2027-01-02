#!/usr/bin/env python3
# The two sprays of leaves that 0.1 paints at every start (godot/src/Trees.cs, Spray and Needles), painted once into data/leaves.bin: python3 check/leaves.py
import gzip, math, os
import numpy as np
N = 512; f = np.float32
class Random:   # .NET's, with a seed
    def __init__(s, seed):
        M = 2147483647; a = [0] * 56; mj = 161803398 - abs(seed); a[55] = mj; mk = 1; ii = 0
        for i in range(1, 55):
            ii += 21
            if ii >= 55: ii -= 55
            a[ii] = mk; mk = mj - mk
            if mk < 0: mk += M
            mj = a[ii]
        for _ in range(4):
            for i in range(1, 56):
                n = i + 30
                if n >= 55: n -= 55
                a[i] -= a[1 + n]
                if a[i] < -2**31: a[i] += 2**32
                if a[i] < 0: a[i] += M
        s.a, s.i, s.p = a, 0, 21
    def next(s):
        s.i = 1 if s.i + 1 >= 56 else s.i + 1; s.p = 1 if s.p + 1 >= 56 else s.p + 1
        v = s.a[s.i] - s.a[s.p]
        if v == 2147483647: v -= 1
        if v < 0: v += 2147483647
        s.a[s.i] = v; return v * (1.0 / 2147483647)
class Canvas:
    def __init__(s): s.A = np.zeros((N, N), f); s.K = np.zeros((N, N), f)
    def blade(s, a, d, long, wide, k):
        l = math.hypot(*d); d = (d[0] / l, d[1] / l); cx, cy = a[0] + d[0] * long / 2, a[1] + d[1] * long / 2; R = int(long / 2 + wide) + 2
        y0, y1, x0, x1 = max(0, int(cy) - R), min(N, int(cy) + R), max(0, int(cx) - R), min(N, int(cx) + R)
        if y1 <= y0 or x1 <= x0: return
        y, x = np.mgrid[y0:y1, x0:x1].astype(f); px, py = x - a[0], y - a[1]; u = (px * d[0] + py * d[1]) / long; v = px * -d[1] + py * d[0]; inside = (u >= 0) & (u <= 1); q = np.clip(u, 0, 1)
        e = wide * np.power(4 * q * (1 - q), .62) * (1.15 - .45 * q) - np.abs(v); on = inside & (e >= 0); rib = np.where((wide > 5) & (np.abs(v) < 1.3), 1.16, 1)
        A, K = s.A[y0:y1, x0:x1], s.K[y0:y1, x0:x1]; A[on] = np.maximum(A, np.minimum(1, e))[on]; K[on] = (k * rib * (.86 + .2 * u) * np.where(v > 0, 1.05, .95))[on]
    def done(s, warm, cool):   # bare places take the mean colour, or every leaf would have a dark rim further off
        mean = s.K[s.A > .5].mean(); k = np.where(s.A > 0, s.K, mean)[..., None]; t = np.clip((k - .7) / .6, 0, 1); c = (np.array(cool) + (np.array(warm) - np.array(cool)) * t) * k * 127
        return np.concatenate([np.clip(c, 0, 255), s.A[..., None] * 255], 2).astype(np.uint8).tobytes()
def spray():
    c, r = Canvas(), Random(5); F = lambda a, b: a + (b - a) * r.next(); root = (N / 2, N - 6)
    for t in range(9):
        a = -math.pi / 2 + (t - 4) * .30 + F(-.08, .08); long = N * (.86 - .055 * abs(t - 4)) * F(.88, 1); d = (math.cos(a), math.sin(a)); c.blade(root, d, long, 3.2, .55); s = f(.16)
        while s < 1:
            for q in (-1, 1):
                b = a + q * F(.55, 1.05); g = long * (s + F(-.02, .02)); c.blade((root[0] + d[0] * g, root[1] + d[1] * g), (math.cos(b), math.sin(b)), F(44, 66), F(11, 16), F(.66, 1.22))
            s = f(s + f(.072))
        c.blade((root[0] + d[0] * long * .95, root[1] + d[1] * long * .95), d, 58, 14, F(.95, 1.2))
    return c.done((1.06, 1.05, .80), (.92, 1.0, .96))
def needles():
    c, r = Canvas(), Random(9); F = lambda a, b: a + (b - a) * r.next(); root = (N / 2, N - 2)
    def twig(p, a, long, wide):
        d = (math.cos(a), math.sin(a)); s = f(0)
        while s < 1:
            for q in (-1, 1):
                b = a + q * F(.45, .85); c.blade((p[0] + d[0] * long * s, p[1] + d[1] * long * s), (math.cos(b), math.sin(b)), F(.7, 1.05) * wide * (1.1 - .55 * s), F(2.1, 3.0), F(.66, 1.2))
            s = f(s + f(5.0 / long))
        c.blade(p, d, long, 2.6, .5)
    twig(root, -math.pi / 2, N * .95, 46); s = f(.10)
    while s < .90:
        for q in (-1, 1): twig((root[0], root[1] - N * .95 * s), -math.pi / 2 + q * F(.80, 1.0), N * .47 * (1.04 - s * .92) * F(.88, 1.05), 32)
        s = f(s + f(.085))
    return c.done((1.02, 1.05, .90), (.88, 1.0, .98))
if __name__ == '__main__':
    b = spray() + needles(); p = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../data/leaves.bin')
    with open(p, 'wb') as o: o.write(gzip.compress(b, 9, mtime=0))
    print(len(b), os.path.getsize(p))
