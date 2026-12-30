// The loom: cloth as points and threads (extended position based dynamics), falling on a field of distances. Called from dress_sim.py, compiled on first use.
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef struct { const float *f; int nx, ny, nz; double lx, ly, lz, h; } Field;

// Distance and slope of the field at a point.
static double probe(const Field *F, const double *p, double *g) {
    double x = (p[0] - F->lx) / F->h, y = (p[1] - F->ly) / F->h, z = (p[2] - F->lz) / F->h;
    if (x < 0) x = 0; if (y < 0) y = 0; if (z < 0) z = 0;
    if (x > F->nx - 1.001) x = F->nx - 1.001; if (y > F->ny - 1.001) y = F->ny - 1.001; if (z > F->nz - 1.001) z = F->nz - 1.001;
    int i = x, j = y, k = z; double u = x - i, v = y - j, w = z - k; const float *c = F->f + ((size_t)i * F->ny + j) * F->nz + k; size_t X = (size_t)F->ny * F->nz, Y = F->nz;
    double a = c[0], b = c[1], d = c[Y], e = c[Y + 1], q = c[X], r = c[X + 1], s = c[X + Y], t = c[X + Y + 1];
    double x0 = (a * (1 - w) + b * w) * (1 - v) + (d * (1 - w) + e * w) * v, x1 = (q * (1 - w) + r * w) * (1 - v) + (s * (1 - w) + t * w) * v;
    double y0 = (a * (1 - w) + b * w) * (1 - u) + (q * (1 - w) + r * w) * u, y1 = (d * (1 - w) + e * w) * (1 - u) + (s * (1 - w) + t * w) * u;
    double z0 = (a * (1 - v) + d * v) * (1 - u) + (q * (1 - v) + s * v) * u, z1 = (b * (1 - v) + e * v) * (1 - u) + (r * (1 - v) + t * v) * u;
    g[0] = x1 - x0; g[1] = y1 - y0; g[2] = z1 - z0; double l = sqrt(g[0] * g[0] + g[1] * g[1] + g[2] * g[2]) + 1e-12; g[0] /= l; g[1] /= l; g[2] /= l; return x0 * (1 - u) + x1 * u;
}

typedef struct { int key, i; } Cell;
static int cmp(const void *a, const void *b) { return ((Cell *)a)->key - ((Cell *)b)->key; }

// p: points. e, r, c: threads, their length and how soft they are. press: how much of its force a thread keeps when it is pushed together (0: it only pulls). hold: 0 free .. 1 held at home. gap: distance to the form.
void fall(int n, double *p, const double *home, const double *hold, int m, const int *e, const double *r, const double *c, const double *press, const float *f, const int *dim, const double *lo, double h, const double *gap,
          double friction, double gx, double gy, double gz, int steps, int sub, double damp, double self, const double *rest, const double *push) {
    Field F = {f, dim[0], dim[1], dim[2], lo[0], lo[1], lo[2], h}; double dt = 1. / 60 / sub, *q = malloc(n * 24), *v = calloc(n, 24); int tab = 1 << 18; Cell *cell = malloc(n * sizeof(Cell)); int *head = malloc((tab + 1) * sizeof(int));
    for (int s = 0; s < steps; s++) for (int u = 0; u < sub; u++) {
        double k = 1 - damp * dt; if (k < 0) k = 0;
        for (int i = 0; i < n; i++) { double *P = p + 3 * i, *V = v + 3 * i, *Q = q + 3 * i; V[0] = V[0] * k + gx * dt; V[1] = V[1] * k + gy * dt; V[2] = V[2] * k + gz * dt; if (push) { V[0] += push[3 * i] * dt; V[1] += push[3 * i + 1] * dt; V[2] += push[3 * i + 2] * dt; }
            double a = sqrt(V[0] * V[0] + V[1] * V[1] + V[2] * V[2]), top = .0015 / dt; if (a > top) { V[0] *= top / a; V[1] *= top / a; V[2] *= top / a; }
            for (int d = 0; d < 3; d++) { Q[d] = P[d]; P[d] += V[d] * dt; } }
        // Every second pass runs backward, so that no side of the cloth is favored.
        for (int w = 0; w < m; w++) { int j = u & 1 ? m - 1 - w : w, a = e[2 * j], b = e[2 * j + 1]; double *A = p + 3 * a, *B = p + 3 * b, wa = hold[a] >= 1 ? 0 : 1, wb = hold[b] >= 1 ? 0 : 1; if (wa + wb == 0) continue;
            double dx = B[0] - A[0], dy = B[1] - A[1], dz = B[2] - A[2], l = sqrt(dx * dx + dy * dy + dz * dz) + 1e-12, x = l - r[j]; double t = x / (l * (wa + wb + c[j] / (dt * dt))); if (x < 0) t *= press[j]; 
            A[0] += wa * t * dx; A[1] += wa * t * dy; A[2] += wa * t * dz; B[0] -= wb * t * dx; B[1] -= wb * t * dy; B[2] -= wb * t * dz; }
        if (self > 0 && u % 3 == 0) {
            for (int i = 0; i < n; i++) { int a = floor(p[3 * i] / self), b = floor(p[3 * i + 1] / self), d = floor(p[3 * i + 2] / self); cell[i].key = ((unsigned)(a * 73856093) ^ (unsigned)(b * 19349663) ^ (unsigned)(d * 83492791)) & (tab - 1); cell[i].i = i; }
            memset(head, 0, (tab + 1) * sizeof(int)); for (int i = 0; i < n; i++) head[cell[i].key + 1]++; for (int i = 0; i < tab; i++) head[i + 1] += head[i]; Cell *sorted = malloc(n * sizeof(Cell)); int *at = malloc(tab * sizeof(int)); memcpy(at, head, tab * sizeof(int)); for (int i = 0; i < n; i++) sorted[at[cell[i].key]++] = cell[i];
            for (int i = 0; i < n; i++) { double *A = p + 3 * i; int a = floor(A[0] / self), b = floor(A[1] / self), d = floor(A[2] / self);
                for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++) { int key = ((unsigned)((a + x) * 73856093) ^ (unsigned)((b + y) * 19349663) ^ (unsigned)((d + z) * 83492791)) & (tab - 1);
                    for (int o = head[key]; o < head[key + 1]; o++) { int j = sorted[o].i; if (j <= i) continue; double *B = p + 3 * j, dx = B[0] - A[0], dy = B[1] - A[1], dz = B[2] - A[2], l = dx * dx + dy * dy + dz * dz; if (l >= self * self || l < 1e-14) continue;
                        double ex = rest[3 * j] - rest[3 * i], ey = rest[3 * j + 1] - rest[3 * i + 1], ez = rest[3 * j + 2] - rest[3 * i + 2]; if (ex * ex + ey * ey + ez * ez < 4 * self * self) continue; l = sqrt(l); double t = .5 * (self - l) / l; A[0] -= t * dx; A[1] -= t * dy; A[2] -= t * dz; B[0] += t * dx; B[1] += t * dy; B[2] += t * dz; } } }
            free(sorted); free(at); }
        for (int i = 0; i < n; i++) { double *P = p + 3 * i, *Q = q + 3 * i, *V = v + 3 * i, g[3];
            if (hold[i] > 0) { double t = hold[i] >= 1 ? 1 : hold[i] * .2; for (int d = 0; d < 3; d++) P[d] += t * (home[3 * i + d] - P[d]); }
            if (f && hold[i] < 1) { double d = probe(&F, P, g), x = gap[i] - d; if (x > 0) { P[0] += x * g[0]; P[1] += x * g[1]; P[2] += x * g[2]; double t[3] = {P[0] - Q[0], P[1] - Q[1], P[2] - Q[2]}, o = t[0] * g[0] + t[1] * g[1] + t[2] * g[2]; for (int d2 = 0; d2 < 3; d2++) P[d2] -= friction * (t[d2] - o * g[d2]); } }
            for (int d = 0; d < 3; d++) V[d] = (P[d] - Q[d]) / dt; } }
    free(q); free(v); free(cell); free(head);
}

// Distance to the nearest cell that is set, in cells (Felzenszwalb and Huttenlocher): the maps of a form are made of many of these.
static void row(const float *f, int n, float *d, int *v, float *z) { int k = 0; v[0] = 0; z[0] = -1e20f; z[1] = 1e20f;
    for (int q = 1; q < n; q++) { float s; for (;;) { int p = v[k]; s = ((f[q] + (float)q * q) - (f[p] + (float)p * p)) / (2.f * (q - p)); if (s <= z[k] && k > 0) k--; else break; } if (s <= z[k]) { v[0] = q; z[0] = -1e20f; z[1] = 1e20f; k = 0; } else { k++; v[k] = q; z[k] = s; z[k + 1] = 1e20f; } }
    k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; float a = q - v[k]; d[q] = a * a + f[v[k]]; } }
void edt(const unsigned char *on, int nx, int ny, int nz, float *o) {
    int m = nx > ny ? nx : ny; m = m > nz ? m : nz; float *a = malloc(m * 4), *b = malloc(m * 4), *z = malloc((m + 1) * 4); int *v = malloc(m * 4); size_t Y = nz, X = (size_t)ny * nz, N = X * nx;
    for (size_t i = 0; i < N; i++) o[i] = on[i] ? 0 : 1e10f;
    for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { float *p = o + i * X + j * Y; row(p, nz, b, v, z); memcpy(p, b, nz * 4); }
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { float *p = o + i * X + k; for (int j = 0; j < ny; j++) a[j] = p[j * Y]; row(a, ny, b, v, z); for (int j = 0; j < ny; j++) p[j * Y] = b[j]; }
    for (int j = 0; j < ny; j++) for (int k = 0; k < nz; k++) { float *p = o + j * Y + k; for (int i = 0; i < nx; i++) a[i] = p[i * X]; row(a, nx, b, v, z); for (int i = 0; i < nx; i++) p[i * X] = b[i]; }
    for (size_t i = 0; i < N; i++) o[i] = sqrtf(o[i]); free(a); free(b); free(z); free(v); }
