"""Learns what a position is worth to each House (see Rules/Outlook.cs).
   python fit.py data.bin [more.bin ..] [out=Rules/Outlook.Numbers.cs] [kind=linear|net] [hidden=24]
A position holds some numbers for each House. The model gives each House one number, u = sum of w(feature, time) * feature, and the chance to win is softmax(u) over the Houses."""
import sys, numpy as np
from scipy.optimize import minimize
F = int(next((a[2:] for a in sys.argv[1:] if a.startswith('F=')), 40)); files = [a for a in sys.argv[1:] if '=' not in a]; opt = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
dt = np.dtype([('match', '<i4'), ('map', '<i4'), ('houses', '<i4'), ('turn', '<i4'), ('turns', '<i4'), ('winner', '<i4'), ('x', '<f4', (6, F))])
rows = []
for k, name in enumerate(files):
    d = np.fromfile(name, dt); d['match'] += k * 10_000_000; rows.append(d)
d = np.concatenate(rows); d = d[d['winner'] >= 0]
X = d['x'].astype(np.float64); there = X[:, :, 34] > 0; left = d['turns'] - d['turn'] + 1.0; p = (d['turn'] - 1) / d['turns']
def basis(p, left): return np.stack([np.ones_like(p), p, np.exp(-(left - 1) / 4)], 1)
B = basis(p, left); win = d['winner']; test = (d['match'].astype(np.uint64) * np.uint64(2654435761) % np.uint64(2**32)) % np.uint64(10) < 2
print(f"{len(d)} positions of {len(np.unique(d['match']))} matches")
sd = np.sqrt((X[there] ** 2).mean(0)) + 1e-9; sd[34] = 1; Xn = X / sd
def nll(u, w, t): u = np.where(t, u, -1e9); u = u - u.max(1, keepdims=True); e = np.exp(u); q = e / e.sum(1, keepdims=True); return -np.log(q[np.arange(len(w)), w] + 1e-12), q
def report(name, u):
    line = f"{name:28s}"
    for lo, hi in ((0, 1), (0, .25), (.25, .5), (.5, .75), (.75, 1)):
        m = test & (p >= lo) & (p < hi); l, q = nll(u[m], win[m], there[m]); line += f" {l.mean():.3f}/{100 * (q.argmax(1) == win[m]).mean():.0f}%"
    print(line, flush=True)
report('nothing', np.zeros(there.shape)); report('score alone', X[:, :, 27] * (2 + 4 * p[:, None] ** 2))
maps = d['map']; GROUPS = [[0], [1], [2], [3]] if opt.get('group', 'map') == 'map' else [[0, 1, 2, 3]]
def fit(rows, l2):
    x, b, w, t = Xn[rows], B[rows], win[rows], there[rows]; n = len(w); K = b.shape[1]
    def f(v):
        W = v.reshape(F, K); c = b @ W.T; u = np.einsum('mhf,mf->mh', x, c); l, q = nll(u, w, t); g = q.copy(); g[np.arange(n), w] -= 1
        return l.mean() + l2 * (v ** 2).sum(), (np.einsum('mh,mhf->mf', g, x).T @ b / n + 2 * l2 * W).ravel()
    return minimize(f, np.zeros(F * K), jac=True, method='L-BFGS-B', options=dict(maxiter=400)).x.reshape(F, K)
l2 = float(opt.get('l2', 1e-4)); U = np.zeros(there.shape); Ws = []
for g in GROUPS:
    r = np.isin(maps, g); W = fit(r & ~test, l2); Ws.append(W); U[r] = np.einsum('mhf,mf->mh', Xn[r], B[r] @ W.T)
report('linear by map' if len(GROUPS) > 1 else 'linear', U)
if len(GROUPS) > 1:
    W = fit(~test, l2); report('linear, all maps together', np.einsum('mhf,mf->mh', Xn, B @ W.T))
names = [s.strip().strip('"') for s in open('Rules/Outlook.cs', encoding='utf-8').read().split('Names =')[1].split('[')[1].split(']')[0].replace('\n', ' ').split(',') if s.strip()]
if 'show' in opt:
    for i, n in enumerate(names): print(f"{n:12s} " + "  ".join(" ".join(f"{x:6.2f}" for x in (W @ basis(np.array([.1, .5, .97]), np.array([36., 20, 2])).T)[i]) for W in Ws))
if 'out' in opt:
    if 'final' in opt: Ws = [fit(np.isin(maps, g), l2) for g in GROUPS]
    with open(opt['out'], 'w', encoding='utf-8', newline='\n') as o:
        o.write("namespace RedRising.Rules;\n\n// Written by tools/outlook/fit.py. One line for each number of Outlook.Names: its worth, how that grows with the match, and what the last turns add.\npublic static partial class Outlook\n{\n    static readonly double[][] Weights =\n    [\n")
        for k in range(4):
            W = Ws[k if len(Ws) == 4 else 0] / sd[:, None]; o.write("        [\n" + "".join("            " + ", ".join(f"{x:.4g}" for x in row) + f", // {names[i]}\n" for i, row in enumerate(W)) + "        ],\n")
        o.write("    ];\n}\n")
