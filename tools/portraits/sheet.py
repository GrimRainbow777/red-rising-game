"""Contact sheets: python3 sheet.py OUT.jpg DIR columns [width=200] [crop] name_mood ...   (crop: only the head)
With tries=6 the names stand without a mood and everybody gets a row of their loyal tries: python3 sheet.py OUT.jpg DIR 6 width=300 crop tries=6 lune_f1 lune_f2"""
import sys, cv2, numpy as np
def tile(f, w, crop, label):
    a = cv2.imread(f, -1); h = int(w * (1. if crop else 1.2)); r = np.full((h + 18, w, 3), 30, "u1")
    if a is not None:
        H, W = a.shape[:2]; a = a[int(.05 * H):int(.05 * H) + int(.64 * W), int(.18 * W):int(.82 * W)] if crop else a; q = a[..., 3:] / 255.; b = (a[..., :3] * q + np.array([42, 35, 32]) * (1 - q)).astype("u1"); r[:h] = cv2.resize(b, (w, h), interpolation=cv2.INTER_AREA if a.shape[1] > w else cv2.INTER_CUBIC)
    cv2.putText(r, label, (4, h + 13), cv2.FONT_HERSHEY_SIMPLEX, .4, (190, 190, 190), 1, cv2.LINE_AA); return r
def sheet(out, d, cols, names, w=200, crop=False):
    t = [tile(f"{d}/{n}.webp", w, crop, n) for n in names]; t += [np.zeros_like(t[0])] * (-len(t) % cols); cv2.imwrite(out, np.vstack([np.hstack(t[i:i + cols]) for i in range(0, len(t), cols)]), [1, 92])
if __name__ == "__main__":
    o, d, c, *n = sys.argv[1:]; t = [int(x[6:]) for x in n if x.startswith("tries=")]; n = [f"{x}~{i}_loyal" if t and x != "crop" and "=" not in x else x for x in n for i in range(t[0] if t and x != "crop" and "=" not in x else 1)]; w = [int(x[6:]) for x in n if x.startswith("width=")]; sheet(o, d, int(c), [x for x in n if x != "crop" and "=" not in x], w[0] if w else 200, "crop" in n)
