#!/usr/bin/env python3
"""Paints the sprays in assets/city/leaves.webp: python3 tools/city/leaves.py. The cypress stands at the top left, two of broad leaves below. The palm at the top right stays as it is.

Every leaf is drawn by itself, from the dark ones behind to the light ones in front, and each layer throws a soft shadow on the one below. The spray is loose:
twigs run from its middle to all sides, and between their tips one looks through. So many of them on one crown melt into each other, and nobody sees where a card ends.
"""
import math
import os
import random

import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
FILE = os.path.join(HERE, "..", "..", "assets", "city", "leaves.webp")
N, S = 512, 4                                                            # one spray, and how much larger it is drawn


def blade(at, turn, long_, wide, bend):
    """The outline of a leaf and its rib."""
    t = np.linspace(0, 1, 13)
    w = np.sin(math.pi * t ** .80) ** .85 * wide / 2 * (1 - .25 * t)
    x, y = t * long_, bend * long_ * np.sin(math.pi * t * .9)
    c, s = math.cos(turn), math.sin(turn)
    turned = lambda a, b: np.stack([at[0] + a * c - b * s, at[1] + a * s + b * c], 1)
    return np.concatenate([turned(x, y - w), turned(x[::-1], y[::-1] + w[::-1])]), turned(x, y)


def broad(q, n):
    """Leaves on loose twigs that run to all sides: (place, turn, size)."""
    twigs = []
    for i in range(13):                                                  # twigs from the middle, each with a few smaller ones
        a = i * math.tau / 13 + q.uniform(-.22, .22)
        r = q.uniform(.60, .88)
        twigs.append(((n / 2, n / 2), a, r * n / 2, q.uniform(-.5, .5)))
    leaves = []
    for o, a, r, bend in twigs:
        for k in range(30):
            t = (k + q.random()) / 30
            t = t ** .82
            b = a + bend * t
            p = (o[0] + math.cos(b) * r * t, o[1] + math.sin(b) * r * t)
            side = 1 if k % 2 else -1
            leaves.append((p, b + side * q.uniform(.25, 1.15) + bend * .4, q.uniform(.80, 1.18) * (1.05 - .30 * t), t))
    for _ in range(210):                                                 # and the thick of it
        d, b = n / 2 * .60 * math.sqrt(q.random()), q.uniform(0, math.tau)
        leaves.append(((n / 2 + math.cos(b) * d, n / 2 + math.sin(b) * d), q.uniform(0, math.tau), q.uniform(.85, 1.2), d / n * 1.2))
    return [(p, turn, n * .080 * size, q.uniform(.40, .52)) for p, turn, size, _ in leaves]


def feather(q, n):
    """The spray of a cypress: slim twigs side by side that all rise, each covered with small scales."""
    leaves = []
    for row in range(4):                                                 # the lowest in front, as tiles lie on a roof
        for i in range(15):
            x = ((i + q.random()) / 15 * 2 - 1) * (.94, 1, .82, .50)[row]
            foot, tall = .04 + .16 * row + .16 * x * x + q.uniform(-.03, .03), q.uniform(.24, .36) - .02 * row
            for k in range(18):
                t = (k + q.random()) / 18
                y = foot + tall * t
                side = 1 if k % 2 else -1
                p = (n / 2 + n * .40 * x * (1 + .10 * t), n * (1 - y))
                leaves.append((p, -math.pi / 2 + x * .35 + side * q.uniform(.15, .70) * (1 - .5 * t), n * .070 * q.uniform(.75, 1.15) * (1.1 - .45 * t), q.uniform(.26, .38)))
    return leaves


def spray(seed, hue, kind):
    q = random.Random(seed)
    n = N * S
    color, cover = np.zeros((n, n, 3), np.float32), np.zeros((n, n), np.float32)
    leaves = kind(q, n)
    q.shuffle(leaves)
    layers = 7
    for l in range(layers):
        high = l / (layers - 1)
        part = leaves[l::layers]
        ink, mask = np.zeros((n, n, 3), np.float32), np.zeros((n, n), np.uint8)
        for (p, turn, long_, slim) in part:
            shape, rib = blade(p, turn, long_, long_ * slim, q.uniform(-.12, .12))
            light = (.50 + .62 * high) * q.uniform(.80, 1.18)
            c = np.array(hue) * light * np.array([q.uniform(.88, 1.16), 1, q.uniform(.80, 1.10)])
            poly = np.round(shape).astype(np.int32)
            cv2.fillPoly(ink, [poly], tuple(float(v) for v in c), cv2.LINE_8)
            half = np.concatenate([np.round(shape[:13]).astype(np.int32), np.round(rib[::-1]).astype(np.int32)])
            cv2.fillPoly(ink, [half], tuple(float(v) for v in c * .84), cv2.LINE_8)      # one side of the rib is in shade
            cv2.polylines(ink, [np.round(rib).astype(np.int32)], False, tuple(float(v) for v in c * 1.22), S // 2, cv2.LINE_8)
            cv2.fillPoly(mask, [poly], 255, cv2.LINE_8)
        shade = cv2.GaussianBlur(np.roll(mask, (S * 3, 0), (0, 1)), (0, 0), S * 5).astype(np.float32) / 255
        color *= (1 - .42 * shade)[..., None]
        m = mask > 0
        color[m] = ink[m]
        cover[m] = 1
    small = cv2.resize(cover, (N, N), interpolation=cv2.INTER_AREA)
    c = cv2.resize(color, (N, N), interpolation=cv2.INTER_AREA) / np.maximum(small, 1e-3)[..., None]
    out = np.concatenate([c, small[..., None]], 2)
    out[:3], out[-3:], out[:, :3], out[:, -3:] = 0, 0, 0, 0              # nothing touches the next picture
    # The color goes on under the clear parts, so that no dark rim appears when the picture gets small.
    know = (small > .02).astype(np.float32)
    for r in (2, 4, 8, 16, 32):
        w = cv2.GaussianBlur(know, (0, 0), r)
        f = cv2.GaussianBlur(out[..., :3] * know[..., None], (0, 0), r) / np.maximum(w, 1e-4)[..., None]
        gap = (know < .5) & (w > .01)
        out[..., :3][gap] = f[gap]
        know[gap] = 1
    return np.clip(out * 255 + .5, 0, 255).astype(np.uint8)


if __name__ == "__main__":
    all_ = cv2.imread(FILE, -1)
    for i, (x, y, seed, hue, kind) in enumerate(((0, 0, 5, (.24, .36, .20), feather), (0, 1, 3, (.40, .52, .25), broad), (1, 1, 8, (.44, .53, .26), broad))):
        s = spray(seed, hue, kind)
        all_[y * N:(y + 1) * N, x * N:(x + 1) * N] = s[..., [2, 1, 0, 3]]
        a = s[..., 3] > 127
        print(f"spray {i}: covers {a.mean():.2f}, color {(s[a][:, :3].mean(0) / 255).round(3)}")
    cv2.imwrite(FILE, all_, [cv2.IMWRITE_WEBP_QUALITY, 92])
