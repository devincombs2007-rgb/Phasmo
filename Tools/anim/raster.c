// A tiny z-buffer triangle rasteriser for looking at animation frames. Built on demand by preview.py.
#include <math.h>
void raster(const float *p, const float *uv, const float *shade, const int *tris, int nt, const unsigned char *tex, int tw, int th, int alpha, unsigned char *img, float *z, int w, int h) {
    for (int t = 0; t < nt; t++) {
        const int *i = tris + t * 3; const float *a = p + i[0] * 3, *b = p + i[1] * 3, *c = p + i[2] * 3;
        if (a[2] <= 0.05f || b[2] <= 0.05f || c[2] <= 0.05f) continue;
        float area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (fabsf(area) < 1e-6f) continue;
        int x0 = (int)floorf(fminf(a[0], fminf(b[0], c[0]))), x1 = (int)ceilf(fmaxf(a[0], fmaxf(b[0], c[0]))), y0 = (int)floorf(fminf(a[1], fminf(b[1], c[1]))), y1 = (int)ceilf(fmaxf(a[1], fmaxf(b[1], c[1])));
        if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 > w - 1) x1 = w - 1; if (y1 > h - 1) y1 = h - 1;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) {
            float px = x + .5f, py = y + .5f;
            float u = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / area, v = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / area, s = 1 - u - v;
            if (u < 0 || v < 0 || s < 0) continue;
            float d = u * a[2] + v * b[2] + s * c[2]; if (d >= z[y * w + x]) continue;
            float tu = u * uv[i[0] * 2] + v * uv[i[1] * 2] + s * uv[i[2] * 2], tv = u * uv[i[0] * 2 + 1] + v * uv[i[1] * 2 + 1] + s * uv[i[2] * 2 + 1];
            int ix = (int)((tu - floorf(tu)) * (tw - 1)), iy = (int)((1 - (tv - floorf(tv))) * (th - 1)); const unsigned char *k = tex + (iy * tw + ix) * 4;
            if (alpha && k[3] < 110) continue;
            float l = u * shade[i[0]] + v * shade[i[1]] + s * shade[i[2]]; z[y * w + x] = d;
            for (int q = 0; q < 3; q++) { float o = k[q] * l; img[(y * w + x) * 3 + q] = o > 255 ? 255 : (unsigned char)o; }
        }
    }
}
