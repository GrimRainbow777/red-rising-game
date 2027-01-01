"""Learns the small net of Rules/Prospect.cs from positions that were played on several times (command "deep" of the tests).
   python net.py deep.bin [more.bin ..] [out=Rules/Prospect.Numbers.cs] [hidden=32] [pair=20] [epochs=12]
Each House gets one number u = a.x + c.tanh(Hx + b); the chance to win is softmax(u). It learns the average result of a position, and above all the differences between plans that start from the same position with the same luck."""
import sys, time, numpy as np
files = [a for a in sys.argv[1:] if '=' not in a]; opt = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a); hid = int(opt.get('hidden', 32)); lam = float(opt.get('pair', 20)); epochs = int(opt.get('epochs', 12)); rng = np.random.default_rng(1)
parts = []
for name in files:
    F = int(np.fromfile(name, '<i4', 1)[0]); dt = np.dtype([('match', '<i4'), ('map', '<i4'), ('houses', '<i4'), ('turn', '<i4'), ('turns', '<i4'), ('me', '<i4'), ('plan', '<i4'), ('die', '<i4'), ('y', '<f4', 6), ('old', '<f4'), ('half', '<f4', 2), ('x', '<f2', (6, F))]); parts.append(np.fromfile(name, dt, offset=4))
d = np.concatenate(parts); key = d['match'].astype(np.int64) * 16 + d['die']; order = np.argsort(key, kind='stable'); d = d[order]; key = key[order]
groups, start, size = np.unique(key, return_index=True, return_counts=True); N = len(d)
X = d['x'].astype(np.float32); Y = d['y']; Y = Y / np.maximum(1e-6, Y.sum(1, keepdims=True)); there = X[:, :, 34] > 0; me = d['me']; gid = np.repeat(np.arange(len(groups)), size); test_g = ((groups // 1600).astype(np.uint64) * np.uint64(2654435761) % np.uint64(2**32) >> np.uint64(12)) % np.uint64(10) == 0; test = test_g[gid]
sd = np.sqrt((X[there] ** 2).mean(0)) + 1e-4; mean = np.zeros(F, np.float32); X = X / sd
names = [s.strip().strip('"') for s in open('Rules/Prospect.cs', encoding='utf-8').read().split('Names =')[1].split('[')[1].split(']')[0].replace('\n', ' ').split(',') if s.strip()]
if len(names) != F: sys.exit(f"The file holds {F} numbers for each House, but Prospect.Names has {len(names)}. Make new positions first.")
stamp = 14695981039346656037
for ch in ','.join(names): stamp = (stamp ^ ord(ch)) * 1099511628211 % 2 ** 64   # the same sum as Prospect.Stamp
print(f"{N} positions, {len(groups)} groups, {F} inputs")
def softmax(u, t): u = np.where(t, u, -1e9); u = u - u.max(1, keepdims=True); e = np.exp(u) * t; return e / e.sum(1, keepdims=True)
def forward(P, x): h = np.tanh(x @ P['H'].T + P['b']) if hid else None; return x @ P['a'] + (h @ P['c'] if hid else 0), h
def dev(z): return z - (np.bincount(gid, z) / size)[gid]
a, b, o = dev(d['half'][:, 0].astype(float)), dev(d['half'][:, 1].astype(float)), dev(d['old'].astype(float)); r = test; both = (a + b) / 2; rel = np.corrcoef(a[r], b[r])[0, 1]; top = np.sqrt(max(0, 2 * rel / (1 + rel)))
print(f"true spread of the plans {100 * np.sqrt(max(0, (a * b).mean())):.2f}%, noise of a target {100 * np.sqrt(((a - b) ** 2).mean() / 4):.2f}%, so a perfect judge would reach r {top:.3f}; the present Prospect has plans r {np.corrcoef(o[r], both[r])[0, 1]:.4f}, level r {np.corrcoef(d['old'][r], Y[r, me[r]])[0, 1]:.4f}, by map " + ' '.join(f"{np.corrcoef(o[r & (d['map'] == m)], both[r & (d['map'] == m)])[0, 1]:.3f}" for m in range(4)))
def report(P, name):
    q = np.concatenate([softmax(forward(P, X[i:i + 20000])[0], there[i:i + 20000]) for i in range(0, N, 20000)]); mine, real = q[np.arange(N), me], Y[np.arange(N), me]
    dm = mine - (np.bincount(gid, mine) / size)[gid]; dr = real - (np.bincount(gid, real) / size)[gid]; r = test; left = d['turns'] - d['turn']
    ce = -(Y[r] * np.log(q[r] + 1e-9)).sum(1).mean(); print(f"{name:10s} test: cross entropy {ce:.4f}, level r {np.corrcoef(mine[r], real[r])[0, 1]:.4f}, plans r {np.corrcoef(dm[r], dr[r])[0, 1]:.4f} (slope {(dm[r] * dr[r]).sum() / (dm[r] ** 2).sum():.2f}), training plans r {np.corrcoef(dm[~r], dr[~r])[0, 1]:.4f}; by map " + ' '.join(f"{np.corrcoef(dm[r & (d['map'] == m)], dr[r & (d['map'] == m)])[0, 1]:.3f}" for m in range(4)), flush=True)
P = dict(a=np.zeros(F, np.float32)); 
if hid: P |= dict(H=rng.normal(0, .5 / np.sqrt(F), (hid, F)).astype(np.float32), b=rng.normal(0, .5, hid).astype(np.float32), c=np.zeros(hid, np.float32))
M = {k: np.zeros_like(v) for k, v in P.items()}; V = {k: np.zeros_like(v) for k, v in P.items()}; step = 0
train = np.flatnonzero(~test_g); per = 512; total = epochs * (len(train) // per); t0 = time.time(); wd = float(opt.get('decay', 1e-5))
for ep in range(epochs):
    rng.shuffle(train)
    for k in range(0, len(train) - per + 1, per):
        gs = train[k:k + per]; rows = np.concatenate([np.arange(start[g], start[g] + size[g]) for g in gs]); lg = np.repeat(np.arange(per), size[gs]); n = len(rows)
        x, y, t, m = X[rows], Y[rows], there[rows], me[rows]; u, h = forward(P, x); q = softmax(u, t); i = np.arange(n)
        g = (q - y) / n                                                    # cross entropy
        qm = q[i, m]; s = size[gs]; e = (qm - (np.bincount(lg, qm, per) / s)[lg]) - (y[i, m] - (np.bincount(lg, y[i, m], per) / s)[lg]) # difference to the other plans
        dq = 2 * lam * e / n; g = g - dq[:, None] * qm[:, None] * q; g[i, m] += dq * qm; g = (g * t).astype(np.float32)
        G = dict(a=np.einsum('mh,mhf->f', g, x))
        if hid: back = g[:, :, None] * (1 - h * h) * P['c']; G |= dict(c=np.einsum('mh,mhk->k', g, h), b=back.sum((0, 1)), H=back.reshape(-1, hid).T @ x.reshape(-1, F))
        step += 1; lr = float(opt.get('lr', 3e-3)) * .5 * (1 + np.cos(np.pi * step / total)) + 1e-5
        for w in P: gg = G[w] + wd * P[w]; M[w] = .9 * M[w] + .1 * gg; V[w] = .999 * V[w] + .001 * gg * gg; P[w] -= (lr * (M[w] / (1 - .9 ** step)) / (np.sqrt(V[w] / (1 - .999 ** step)) + 1e-8)).astype(np.float32)
    if ep in (0, 2, 5) or ep == epochs - 1: report(P, f"epoch {ep}")
print(f"{time.time() - t0:.0f}s")
if 'show' in opt:
    base = np.concatenate([forward(P, X[test][:5000])[0]]); print('worth of one usual amount:', ', '.join(f"{n} {np.sqrt(np.mean((forward(P, np.where(np.arange(F) == j, 0, X[test][:5000]))[0] - base)[there[test][:5000]] ** 2)):.2f}" for j, n in enumerate(names)))
if 'out' in opt:
    line = lambda v: ', '.join(f'{x:.5g}' for x in v)
    with open(opt['out'], 'w', encoding='utf-8', newline='\n') as o:
        o.write("namespace RedRising.Rules;\n\n// Written by tools/prospect/net.py. The first row is the direct worth of each number of Prospect.Names, then comes one row for each hidden cell: its place in the sum, its threshold and its weights.\npublic static partial class Prospect\n{\n    /// <summary>The names that the numbers were learned for, as one number. A test compares it with Prospect.Names.</summary>\n")
        o.write(f"    public const ulong Learned = {stamp};\n")
        o.write(f"    static readonly float[] Direct = [{line((P['a'] / sd).tolist())}];\n".replace(', ', 'f, ').replace('];', 'f];'))
        o.write("    static readonly float[][] Cells =\n    [\n" + ''.join(('        [' + line([P['c'][k], P['b'][k], *(P['H'][k] / sd)]) + '],\n').replace(', ', 'f, ').replace('],\n', 'f],\n') for k in range(hid)) + "    ];\n}\n")
