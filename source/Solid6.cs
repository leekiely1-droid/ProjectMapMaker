// LCK Map Maker - makes a building solid: its flat walls become boxes, written over the spare solid boxes of the stock prop that breaks.
using System;
using System.Collections.Generic;
using System.Linq;
using LckCarMaker;

namespace LckMapMaker
{
    public static class Solid6
    {
        public class Box { public float[] Lo = new float[3], Hi = new float[3]; public double New; public int Side; }
        const float Thick = 0.3f, Sunk = 0.35f; const double Total = 16000;      // kg: the heaviest breakable prop of the game has 16,714
        const uint Concrete = 0x9e0;                                // the surface of the game's own breeze block walls

        // ---- from walls to boxes ----
        class Tri { public double C, Area; public double[] U = new double[3], W = new double[3]; }
        /// Every flat wall, floor and roof that is square to the building, as boxes that reach inwards from its surface.
        public static List<Box> Walls(IList<float> P, IList<float> N, IList<int> T, int room, Action<string> log)
        {
            var slope = new List<double[][]>(); var side = new List<Tri>[6]; for (int i = 0; i < 6; i++) side[i] = new List<Tri>(); double all = 0, flat = 0;
            for (int t = 0; t < T.Count; t += 3)
            {
                var v = new double[3][]; for (int k = 0; k < 3; k++) v[k] = new double[] { P[3 * T[t + k]], P[3 * T[t + k] + 1], P[3 * T[t + k] + 2] };
                double[] a = { v[1][0] - v[0][0], v[1][1] - v[0][1], v[1][2] - v[0][2] }, b = { v[2][0] - v[0][0], v[2][1] - v[0][1], v[2][2] - v[0][2] }, n = { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
                double len = Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]); if (len < 1e-8) continue; all += len / 2; int ax = 0; for (int k = 1; k < 3; k++) if (Math.Abs(n[k]) > Math.Abs(n[ax])) ax = k; if (Math.Abs(n[ax]) / len < 0.985) { double up = 0; for (int k = 0; k < 3; k++) up += N[3 * T[t + k] + 2]; if (up > 1.5 && Math.Abs(n[2]) / len > 0.7) slope.Add(v); continue; }
                double s = 0; for (int k = 0; k < 3; k++) s += N[3 * T[t + k] + ax]; if (Math.Abs(s) < 0.3) s = n[ax]; var q = new Tri { C = (v[0][ax] + v[1][ax] + v[2][ax]) / 3, Area = len / 2 }; for (int k = 0; k < 3; k++) { q.U[k] = v[k][(ax + 1) % 3]; q.W[k] = v[k][(ax + 2) % 3]; } side[2 * ax + (s > 0 ? 1 : 0)].Add(q); flat += len / 2;
            }
            var o = new List<Box>(); for (int i = 0; i < 6; i++)
            {
                var l = side[i].OrderBy(x => x.C).ToList(); int ax = i / 2; bool plus = i % 2 == 1; for (int a = 0, b; a < l.Count; a = b)
                {
                    for (b = a; b < l.Count && l[b].C - l[a].C < 0.08; b++) { } var g = l.GetRange(a, b - a); double at = plus ? g.Max(x => x.C) : g.Min(x => x.C);
                    var sunk = side[i].Where(x => { double d = plus ? at - x.C : x.C - at; return d > 0 && d <= Sunk && !g.Contains(x); }).ToList(); foreach (double[] r in Cover(g, sunk))
                    {
                        // as thick as the thing itself where its other side is near
                        double th = Thick; foreach (Tri x in side[i ^ 1]) { double d = plus ? at - x.C : x.C - at; if (d < 0.02 || d >= th) continue; double u = (x.U[0] + x.U[1] + x.U[2]) / 3, w = (x.W[0] + x.W[1] + x.W[2]) / 3; if (u > r[0] && u < r[2] && w > r[1] && w < r[3]) th = Math.Max(0.06, d); }
                        var q = new Box { New = r[4], Side = i }; q.Lo[ax] = (float)(plus ? at - th : at); q.Hi[ax] = (float)(plus ? at : at + th); q.Lo[(ax + 1) % 3] = (float)r[0]; q.Hi[(ax + 1) % 3] = (float)r[2]; q.Lo[(ax + 2) % 3] = (float)r[1]; q.Hi[(ax + 2) % 3] = (float)r[3]; o.Add(q);
                    }
                }
            }
            o = o.OrderByDescending(x => x.New).ToList(); for (int i = o.Count - 1; i >= 0; i--) for (int j = 0; j < o.Count; j++) if (j != i && Enumerable.Range(0, 3).All(k => o[i].Lo[k] >= o[j].Lo[k] - 0.01f && o[i].Hi[k] <= o[j].Hi[k] + 0.01f)) { o.RemoveAt(i); break; }
           
            // one box at a time, always the one that closes most of what is still open, until there is no room left
            var ramps = Ramps(slope); int found = o.Count + ramps.Count; var keep = ramps.Take(room / 3).ToList(); var shut = o.Select(x => new bool[400]).ToList(); var left = o.Select(x => 400).ToList(); Func<Box, double> size = q => { int ax = q.Side / 2; return (double)(q.Hi[(ax + 1) % 3] - q.Lo[(ax + 1) % 3]) * (q.Hi[(ax + 2) % 3] - q.Lo[(ax + 2) % 3]); };
            while (keep.Count < room)
            {
                int b = -1; double most = 0.03; for (int i = 0; i < o.Count; i++) { double open = size(o[i]) * left[i] / 400; if (open > most) { most = open; b = i; } } if (b < 0) break; Box z = o[b]; keep.Add(z);
                for (int i = 0; i < o.Count; i++) { Box q = o[i]; if (q.Side != z.Side || left[i] == 0) continue; int ax = q.Side / 2, u = (ax + 1) % 3, w = (ax + 2) % 3; double ahead = q.Side % 2 == 1 ? z.Hi[ax] - q.Hi[ax] : q.Lo[ax] - z.Lo[ax]; if (i != b && (ahead > Sunk || ahead < -0.05)) continue; for (int k = 0; k < 400; k++) { if (shut[i][k]) continue; double x = q.Lo[u] + (q.Hi[u] - q.Lo[u]) * (k % 20 + 0.5) / 20, y = q.Lo[w] + (q.Hi[w] - q.Lo[w]) * (k / 20 + 0.5) / 20; if (z.Lo[u] <= x && x <= z.Hi[u] && z.Lo[w] <= y && y <= z.Hi[w]) { shut[i][k] = true; left[i]--; } } }
            }
            double lost = Enumerable.Range(0, o.Count).Sum(i => size(o[i]) * left[i] / 400); o = keep;
            log("solid: " + (100 * flat / all).ToString("0") + "% of the surface is flat walls, " + found + " boxes found (" + ramps.Count + " steps), " + o.Count + " needed of the " + room + " there is room for, " + lost.ToString("0.0") + " m2 of small trim left open"); return o;
        }
        /// Only the boxes that hide completely behind drawn walls, drawn back a little: 8 cm from the front, 3 cm elsewhere. The biggest first.
        public static List<Box> Behind(IList<float> P, IList<int> T, List<Box> l, int room)
        {
            var o = new List<Box>(); foreach (Box q in l.OrderByDescending(x => { int a = x.Side / 2; return (x.Hi[(a + 1) % 3] - x.Lo[(a + 1) % 3]) * (x.Hi[(a + 2) % 3] - x.Lo[(a + 2) % 3]); }))
            {
                if (o.Count >= room) break; int ax = q.Side / 2, u = (ax + 1) % 3, w = (ax + 2) % 3; bool plus = q.Side % 2 == 1; for (int k = 0; k < 3; k++) { q.Lo[k] += k == ax && !plus ? 0.08f : 0.03f; q.Hi[k] -= k == ax && plus ? 0.08f : 0.03f; } if (q.Hi[ax] - q.Lo[ax] < 0.1f || q.Hi[u] - q.Lo[u] < 0.5f || q.Hi[w] - q.Lo[w] < 0.5f) continue;
                double front = plus ? q.Hi[ax] : q.Lo[ax]; int nu = (int)Math.Min(200, Math.Ceiling((q.Hi[u] - q.Lo[u]) / 0.15)) + 1, nw = (int)Math.Min(200, Math.Ceiling((q.Hi[w] - q.Lo[w]) / 0.15)) + 1; var hid = new bool[nu, nw]; int left = nu * nw; double su = (q.Hi[u] - q.Lo[u]) / (nu - 1), sw = (q.Hi[w] - q.Lo[w]) / (nw - 1);
                for (int t = 0; t < T.Count && left > 0; t += 3)
                {
                    int a = 3 * T[t], b = 3 * T[t + 1], c = 3 * T[t + 2]; double d0 = plus ? Math.Min(P[a + ax], Math.Min(P[b + ax], P[c + ax])) - front : front - Math.Max(P[a + ax], Math.Max(P[b + ax], P[c + ax])), d1 = plus ? Math.Max(P[a + ax], Math.Max(P[b + ax], P[c + ax])) - front : front - Math.Min(P[a + ax], Math.Min(P[b + ax], P[c + ax])); if (d0 < -0.005 || d1 > 0.3) continue;
                    double ar = (double)(P[b + u] - P[a + u]) * (P[c + w] - P[a + w]) - (double)(P[b + w] - P[a + w]) * (P[c + u] - P[a + u]); if (Math.Abs(ar) < 1e-7) continue; int i0 = (int)Math.Max(0, Math.Ceiling((Math.Min(P[a + u], Math.Min(P[b + u], P[c + u])) - q.Lo[u]) / su - 1e-6)), i1 = (int)Math.Min(nu - 1, Math.Floor((Math.Max(P[a + u], Math.Max(P[b + u], P[c + u])) - q.Lo[u]) / su + 1e-6)), j0 = (int)Math.Max(0, Math.Ceiling((Math.Min(P[a + w], Math.Min(P[b + w], P[c + w])) - q.Lo[w]) / sw - 1e-6)), j1 = (int)Math.Min(nw - 1, Math.Floor((Math.Max(P[a + w], Math.Max(P[b + w], P[c + w])) - q.Lo[w]) / sw + 1e-6));
                    for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) { if (hid[i, j]) continue; double x = q.Lo[u] + i * su, y = q.Lo[w] + j * sw, e = ((P[b + u] - P[a + u]) * (y - P[a + w]) - (P[b + w] - P[a + w]) * (x - P[a + u])) / ar, f = ((x - P[a + u]) * (P[c + w] - P[a + w]) - (y - P[a + w]) * (P[c + u] - P[a + u])) / ar; if (e < -1e-4 || f < -1e-4 || e + f > 1.0001) continue; hid[i, j] = true; left--; }
                }
                if (left == 0) o.Add(q);
            }
            // no spare piece may stay where the stock prop had it, as a lump in the middle of the block: the longest boxes are cut in two until all are used
            while (o.Count > 0 && o.Count < room) { Box q = null; int k = 0; float most = 0; foreach (Box x in o) for (int a = 0; a < 3; a++) if (x.Hi[a] - x.Lo[a] > most) { most = x.Hi[a] - x.Lo[a]; q = x; k = a; } var n = new Box { Side = q.Side, Lo = (float[])q.Lo.Clone(), Hi = (float[])q.Hi.Clone() }; n.Lo[k] = q.Hi[k] = (q.Lo[k] + q.Hi[k]) / 2; o.Add(n); }
            return o;
        }
        /// Ramps people can walk on (at least 0.8 m each way, straight along x or y) as low steps.
        static List<Box> Ramps(List<double[][]> l)
        {
            Func<double[][], double[]> dir = v => { double[] a = { v[1][0] - v[0][0], v[1][1] - v[0][1], v[1][2] - v[0][2] }, b = { v[2][0] - v[0][0], v[2][1] - v[0][1], v[2][2] - v[0][2] }, n = { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] }; double z = n[2]; return new[] { n[0] / z, n[1] / z }; };
            var o = new List<Box>(); var rest = l.ToList(); while (rest.Count > 0)
            {
                // the triangles that touch and lean the same way
                var g = new List<double[][]> { rest[0] }; double[] d0 = dir(rest[0]); rest.RemoveAt(0); for (int i = 0; i < g.Count; i++) for (int k = rest.Count - 1; k >= 0; k--) { double[] d = dir(rest[k]); if (Math.Abs(d[0] - d0[0]) < 0.2 && Math.Abs(d[1] - d0[1]) < 0.2 && g[i].Any(p => rest[k].Any(q => Math.Abs(p[0] - q[0]) + Math.Abs(p[1] - q[1]) + Math.Abs(p[2] - q[2]) < 0.05))) { g.Add(rest[k]); rest.RemoveAt(k); } }
                var all = g.SelectMany(x => x).ToList(); double[] lo = { all.Min(p => p[0]), all.Min(p => p[1]), all.Min(p => p[2]) }, hi = { all.Max(p => p[0]), all.Max(p => p[1]), all.Max(p => p[2]) }; int ax = Math.Abs(d0[0]) > Math.Abs(d0[1]) ? 0 : 1, ot = 1 - ax; if (hi[0] - lo[0] < 0.8 || hi[1] - lo[1] < 0.8 || Math.Abs(d0[ot]) > 0.15) continue;
                int steps = Math.Max(1, (int)Math.Ceiling((hi[2] - lo[2]) / 0.16)); for (int i = 0; i < steps; i++) { double a = lo[ax] + (hi[ax] - lo[ax]) * i / steps, b = lo[ax] + (hi[ax] - lo[ax]) * (i + 1) / steps, z = d0[ax] < 0 ? lo[2] + (hi[2] - lo[2]) * (i + 0.5) / steps : hi[2] - (hi[2] - lo[2]) * (i + 0.5) / steps; var q = new Box { Side = 5 }; q.Lo[ax] = (float)a; q.Hi[ax] = (float)b; q.Lo[ot] = (float)lo[ot]; q.Hi[ot] = (float)hi[ot]; q.Lo[2] = (float)(z - Thick); q.Hi[2] = (float)z; o.Add(q); }
            }
            return o;
        }
        /// The rectangles that fill a flat wall, the biggest first: u0, w0, u1, w1 and the area each one adds.
        /// `sunk`: panes and doors a little behind this wall. A box may run across them, so a window does not cut its wall to pieces.
        static List<double[]> Cover(List<Tri> g, List<Tri> sunk)
        {
            Func<IEnumerable<double>, double[]> cut = x => { var s = x.OrderBy(v => v).ToList(); var r = new List<double>(); foreach (double v in s) if (r.Count == 0 || v - r[r.Count - 1] > 0.05) r.Add(v); if (r.Count > 90) { double a = s[0], b = s[s.Count - 1]; int n = (int)Math.Min(90, Math.Ceiling((b - a) / 0.2)); r = Enumerable.Range(0, n + 1).Select(i => a + (b - a) * i / n).ToList(); } else if (r.Count > 0) r[r.Count - 1] = Math.Max(r[r.Count - 1], s[s.Count - 1]); return r.ToArray(); };
            var o = new List<double[]>(); double[] U = cut(g.SelectMany(x => x.U)), W = cut(g.SelectMany(x => x.W)); int nu = U.Length - 1, nw = W.Length - 1; if (nu < 1 || nw < 1) return o; var full = new bool[nu, nw]; var open = new bool[nu, nw];
            foreach (Tri t in g.Concat(sunk)) for (int i = 0; i < nu; i++) { double u = (U[i] + U[i + 1]) / 2; if (u < t.U.Min() || u > t.U.Max()) continue; for (int j = 0; j < nw; j++) { double w = (W[j] + W[j + 1]) / 2; if (w < t.W.Min() || w > t.W.Max()) continue; double a = X(t, 0, 1, u, w), b = X(t, 1, 2, u, w), c = X(t, 2, 0, u, w); if (a >= -1e-6 && b >= -1e-6 && c >= -1e-6 || a <= 1e-6 && b <= 1e-6 && c <= 1e-6) full[i, j] = true; } }
            foreach (Tri t in g) Mark(t, U, W, open);
            // how much of a rectangle is this wall itself and already behind a box
            var own = (bool[,])open.Clone(); var sums = new double[nu + 1, nw + 1]; Action count = () => { for (int i = 0; i < nu; i++) for (int j = 0; j < nw; j++) sums[i + 1, j + 1] = sums[i, j + 1] + sums[i + 1, j] - sums[i, j] + (own[i, j] && !open[i, j] ? (U[i + 1] - U[i]) * (W[j + 1] - W[j]) : 0); }; Func<int, int, int, int, double> done = (a, c, b, d) => sums[b + 1, d + 1] - sums[a, d + 1] - sums[b + 1, c] + sums[a, c];
            for (int turn = 0; turn < 60; turn++)
            {
                count(); double best = 0.2; int[] r = null; foreach (bool[,] may in new[] { own, full }) for (int a = 0; a < nu; a++)
                {
                    var ok = Enumerable.Repeat(true, nw).ToArray(); var add = new double[nw]; for (int b = a; b < nu; b++)
                    {
                        double sum = 0; int from = 0; for (int j = 0; j <= nw; j++) { if (j < nw) { ok[j] &= may[b, j]; if (open[b, j]) add[j] += (U[b + 1] - U[b]) * (W[j + 1] - W[j]); } if (j < nw && ok[j]) { sum += add[j]; if (sum > best && sum + done(a, from, b, j) >= 0.8 * (U[b + 1] - U[a]) * (W[j + 1] - W[from]) && U[b + 1] - U[a] >= 0.2 && W[j + 1] - W[from] >= 0.2) { best = sum; r = new[] { a, from, b, j }; } } else { sum = 0; from = j + 1; } }
                    }
                }
                if (r == null) break; for (int i = r[0]; i <= r[2]; i++) for (int j = r[1]; j <= r[3]; j++) open[i, j] = false; o.Add(new[] { U[r[0]], W[r[1]], U[r[2] + 1], W[r[3] + 1], best });
            }
            return o;
        }
        static void Mark(Tri t, double[] U, double[] W, bool[,] on)
        {
            for (int i = 0; i < U.Length - 1; i++) for (int j = 0; j < W.Length - 1; j++) { double u = (U[i] + U[i + 1]) / 2, w = (W[j] + W[j + 1]) / 2, a = X(t, 0, 1, u, w), b = X(t, 1, 2, u, w), c = X(t, 2, 0, u, w); if (a >= -1e-6 && b >= -1e-6 && c >= -1e-6 || a <= 1e-6 && b <= 1e-6 && c <= 1e-6) on[i, j] = true; }
        }
        static double X(Tri t, int a, int b, double u, double w) { return (t.U[b] - t.U[a]) * (w - t.W[a]) - (t.W[b] - t.W[a]) * (u - t.U[a]); }

        // ---- the stock prop's solid pieces ----
        static float F(IList<byte> b, int o) { return BitConverter.ToSingle(new[] { b[o], b[o + 1], b[o + 2], b[o + 3] }, 0); }
        static uint U32(IList<byte> b, int o) { return b[o] | (uint)b[o + 1] << 8 | (uint)b[o + 2] << 16 | (uint)b[o + 3] << 24; }
        static int U16(IList<byte> b, int o) { return b[o] | b[o + 1] << 8; }
        static int P(IList<byte> b, int o) { ulong q = (U32(b, o) | (ulong)U32(b, o + 4) << 32) & ~7UL; return q < 0x50000000 || q - 0x50000000 >= (ulong)b.Count ? -1 : (int)(q - 0x50000000); }
        static void Put(IList<byte> V, int at, params double[] v) { for (int i = 0; i < v.Length; i++) { byte[] x = BitConverter.GetBytes((float)v[i]); for (int k = 0; k < 4; k++) V[at + 4 * i + k] = x[k]; } }
        static void Point(IList<byte> V, int at, int to) { byte[] x = BitConverter.GetBytes(0x50000000UL + (uint)to); for (int k = 0; k < 8; k++) V[at + k] = x[k]; }
        static void Put16(IList<byte> V, int at, int v) { V[at] = (byte)v; V[at + 1] = (byte)(v >> 8); }

        class Set { public int Arch, All, N, Place, Flags, Tree, Nodes, Body; public int[] Kid; }
        static LckCarMaker.Oops No(string s) { return new LckCarMaker.Oops("the stock prop's solid pieces: " + s); }
        static Set Read(IList<byte> b)
        {
            var s = new Set { Arch = P(b, 16), Body = P(b, 40) }; if (s.Arch < 0 || s.Body < 0) throw No("none found"); s.All = P(b, s.Arch + 32); if (s.All < 0 || b[s.All + 16] != 6) throw No("kept in another way"); s.N = U16(b, s.All + 0x98); s.Place = P(b, s.All + 0x78); s.Flags = P(b, s.All + 0x88); s.Tree = P(b, s.All + 0xa0); int k = P(b, s.All + 0x70);
            if (s.N < 6 || s.N != U16(b, 0x36) || k < 0 || s.Place < 0 || s.Place != P(b, s.All + 0x80) || s.Flags < 0 || s.Tree < 0) throw No("listed in another way"); s.Nodes = P(b, s.Tree + 0x50); if (s.Nodes < 0 || U32(b, s.Tree + 0x58) != 2 * s.N - 1) throw No("the search tree is of another kind");
            s.Kid = new int[s.N]; for (int i = 0; i < s.N; i++) { s.Kid[i] = P(b, k + 8 * i); if (s.Kid[i] < 0 || P(b, s.Body + 80 * i + 48) != s.Kid[i]) throw No("piece " + i + " is not where it should be"); } return s;
        }
        /// lo x3, hi x3 of a piece where it stands
        static double[] Where(IList<byte> b, Set s, int i)
        {
            var o = new double[6]; int k = s.Kid[i], m = s.Place + 64 * i; for (int j = 0; j < 3; j++) { double c = F(b, m + 48 + 4 * j), h = 0; for (int a = 0; a < 3; a++) { double r = F(b, m + 16 * a + 4 * j), x = F(b, k + 32 + 4 * a), n = F(b, k + 48 + 4 * a); c += (x + n) / 2 * r; h += (x - n) / 2 * Math.Abs(r); } o[j] = c - h; o[j + 3] = c + h; } return o;
        }
        /// centre of weight x3, inertia for 1 kg x3, weight, volume
        static double[] Sum(IList<byte> b, Set s)
        {
            var o = new double[8]; var c = new double[s.N][]; for (int i = 0; i < s.N; i++) { double w = F(b, s.Body + 80 * i + 44); int m = s.Place + 64 * i; c[i] = new double[3]; for (int j = 0; j < 3; j++) { c[i][j] = F(b, m + 48 + 4 * j); for (int a = 0; a < 3; a++) c[i][j] += F(b, s.Kid[i] + 80 + 4 * a) * F(b, m + 16 * a + 4 * j); o[j] += w * c[i][j]; } o[6] += w; o[7] += F(b, s.Kid[i] + 0x6c); }
            for (int j = 0; j < 3; j++) o[j] /= o[6]; for (int i = 0; i < s.N; i++) { double w = F(b, s.Body + 80 * i + 44); int m = s.Place + 64 * i; double[] d = { c[i][0] - o[0], c[i][1] - o[1], c[i][2] - o[2] }; double q = d[0] * d[0] + d[1] * d[1] + d[2] * d[2]; for (int j = 0; j < 3; j++) { double I = q - d[j] * d[j]; for (int a = 0; a < 3; a++) { double r = F(b, m + 16 * a + 4 * j); I += r * r * F(b, s.Kid[i] + 0x60 + 4 * a); } o[3 + j] += w * I / o[6]; } } return o;
        }

        public static int Room(byte[] D) { return Free(D, Read(D)).Count; }
        /// The box pieces that may be used: they stand in the building's own frame and hang together with the main bone.
        static List<int> Free(byte[] D, Set s)
        {
            var free = new List<int>(); for (int i = 0; i < s.N; i++) { int b = s.Body + 80 * i, m = s.Place + 64 * i; if (D[s.Kid[i] + 16] == 3 && U16(D, b + 72) == 0 && Enumerable.Range(0, 3).All(j => Math.Abs(F(D, b + 16 + 4 * j) - F(D, m + 48 + 4 * j)) < 1e-3)) free.Add(i); } return free;
        }

        /// Writes the boxes over the stock prop's own box pieces. V starts with a copy of the stock prop D, so every place in D is the same in V.
        public static void Write(List<byte> V, byte[] D, List<Box> boxes, List<Mesh6> meshes, int bone, Action<string> log)
        {
            Set s = Read(D); double[] t0 = Sum(D, s); for (int j = 0; j < 3; j++) if (Math.Abs(t0[j] - F(D, s.All + 0x50 + 4 * j)) > 0.01 || Math.Abs(t0[3 + j] - F(D, s.All + 0x60 + 4 * j)) > 0.03 * t0[3 + j] || Math.Abs(t0[3 + j] * t0[6] - F(D, s.Arch + 0x40 + 4 * j)) > 0.03 * t0[3 + j] * t0[6]) throw No("their weights follow another rule");
            // a piece that stops people, cars and bullets, to copy the flags from; and one that stands straight
            int hard = -1, straight = -1; for (int i = 0; i < s.N; i++) { if (U32(D, s.Flags + 16 * i) == 0x3e) hard = i; int m = s.Place + 64 * i; bool st = true; for (int k = 0; k < 11; k++) if (k % 4 != 3) st &= Math.Abs(F(D, m + 4 * k) - (k % 5 == 0 ? 1 : 0)) < 1e-6; if (st) straight = i; } if (hard < 0 || straight < 0) throw No("no fully solid one among them");
            var free = Free(D, s); if (meshes.Count > free.Count) throw new LckCarMaker.Oops("the block needs " + meshes.Count + " solid pieces and the prop has room for " + free.Count); int list = P(D, s.All + 0x70); double whole = Total, area = meshes.Sum(x => x.Area); if (meshes.Count > 0) whole = Total / 2;
            for (int n = 0; n < meshes.Count; n++)
            {
                int i = free[n], b = s.Body + 80 * i, m = s.Place + 64 * i, k = meshes[n].Write(V, Concrete); double kg = (Total - whole) * meshes[n].Area / area; s.Kid[i] = k; Point(V, list + 8 * i, k); Point(V, b + 48, k);
                for (int j = 0; j < 48; j++) V[m + j] = D[s.Place + 64 * straight + j]; double[] c = meshes[n].Mid; Put(V, m + 48, c); Put(V, b, 0, 0, 0, 1, c[0], c[1], c[2]); Put(V, b + 32, kg, kg, kg, kg); for (int j = 0; j < 16; j++) V[b + 56 + j] = V[s.Flags + 16 * i + j] = D[s.Flags + 16 * hard + j];
            }
            free = free.Skip(meshes.Count).ToList();
            if (boxes.Count == 0 && meshes.Count == 0) throw new LckCarMaker.Oops("no flat walls were found, so the building cannot be made solid this way"); var use = boxes.Take(free.Count).ToList(); if (use.Count < boxes.Count) log("solid: the " + (boxes.Count - use.Count) + " smallest boxes are left out, the prop has room for " + free.Count); double vol = use.Sum(x => (double)(x.Hi[0] - x.Lo[0]) * (x.Hi[1] - x.Lo[1]) * (x.Hi[2] - x.Lo[2]));
            for (int n = 0; n < use.Count; n++)
            {
                int i = free[n], k = s.Kid[i], b = s.Body + 80 * i, m = s.Place + 64 * i; Box q = use[n]; var h = new double[3]; var c = new double[3]; for (int j = 0; j < 3; j++) { h[j] = (q.Hi[j] - q.Lo[j]) / 2.0; c[j] = (q.Hi[j] + q.Lo[j]) / 2.0; } double v = 8 * h[0] * h[1] * h[2], kg = whole * v / vol; double[] I = { (h[1] * h[1] + h[2] * h[2]) / 3, (h[0] * h[0] + h[2] * h[2]) / 3, (h[0] * h[0] + h[1] * h[1]) / 3 };
                Put(V, k + 20, Math.Sqrt(h[0] * h[0] + h[1] * h[1] + h[2] * h[2])); Put(V, k + 32, h[0], h[1], h[2], Math.Min(h.Min() / 4, 0.04)); Put(V, k + 48, -h[0], -h[1], -h[2]); Put(V, k + 64, 0, 0, 0); byte[] mt = BitConverter.GetBytes(Concrete); for (int j = 0; j < 4; j++) V[k + 76 + j] = mt[j]; Put(V, k + 80, 0, 0, 0); Put(V, k + 96, I[0], I[1], I[2], v);
                for (int j = 0; j < 48; j++) V[m + j] = D[s.Place + 64 * straight + j]; Put(V, m + 48, c[0], c[1], c[2]); Put(V, b, 0, 0, 0, 1, c[0], c[1], c[2]); Put(V, b + 32, I[0] * kg, I[1] * kg, I[2] * kg, kg); for (int j = 0; j < 16; j++) V[b + 56 + j] = V[s.Flags + 16 * i + j] = D[s.Flags + 16 * hard + j];
            }
            // the whole
            var w = Enumerable.Range(0, s.N).Select(i => Where(V, s, i)).ToArray(); var lo = Enumerable.Range(0, 3).Select(j => w.Min(x => x[j])).ToArray(); var hi = Enumerable.Range(0, 3).Select(j => w.Max(x => x[j + 3])).ToArray(); var mid = Enumerable.Range(0, 3).Select(j => (lo[j] + hi[j]) / 2).ToArray(); double[] t = Sum(V, s);
            Put(V, s.All + 20, Math.Sqrt(Enumerable.Range(0, 3).Sum(j => (hi[j] - mid[j]) * (hi[j] - mid[j])))); Put(V, s.All + 32, hi); Put(V, s.All + 48, lo); Put(V, s.All + 64, mid); Put(V, s.All + 80, t[0], t[1], t[2]); Put(V, s.All + 96, t[3], t[4], t[5], t[7]); Put(V, 0x60, t[0], t[1], t[2]); Put(V, s.Arch + 0x40, t[3] * t[6], t[4] * t[6], t[5] * t[6], t[6]); Put(V, s.Arch + 0x50, 1 / (t[3] * t[6]), 1 / (t[4] * t[6]), 1 / (t[5] * t[6]), 1 / t[6]);
            // the search tree: the same number of leaves, so the same number of nodes
            var step = Enumerable.Range(0, 3).Select(j => (hi[j] - lo[j]) / 2 / 32767).ToArray(); Put(V, s.Tree, lo); Put(V, s.Tree + 16, hi); Put(V, s.Tree + 32, mid); Put(V, s.Tree + 48, 1 / step[0], 1 / step[1], 1 / step[2]); Put(V, s.Tree + 64, step); int at = 0; Node(V, s, w, mid, step, Enumerable.Range(0, s.N).ToList(), ref at); if (at != 2 * s.N - 1) throw No("the new search tree came out wrong");
            // no group may break off: the strength the game gives a base that never breaks
            int g = P(D, 32), groups = U16(D, 0x34); for (int i = 0; i < groups; i++) { int r = g + 32 + 112 * i; if (U16(D, r + 10) != 0x3400 || U16(D, r + 12) != 0x3400 || i == 0 && U16(D, r + 96) != bone) throw No("their strength is kept in another way"); Put16(V, r + 8, 0xbc00); }
            log("solid: " + (meshes.Count > 0 ? meshes.Count + " meshes with " + meshes.Sum(x => x.Tris) + " triangles and " : "") + use.Count + " boxes written, " + t[6].ToString("0") + " kg, never breaks"); Check(V);
        }
        static void Node(IList<byte> V, Set s, double[][] w, double[] mid, double[] step, List<int> l, ref int at)
        {
            int first = at, me = s.Nodes + 16 * at++; for (int j = 0; j < 3; j++) { double a = l.Min(i => w[i][j]), b = l.Max(i => w[i][j + 3]); Put16(V, me + 2 * j, (int)Math.Max(-32768, Math.Floor((a - mid[j]) / step[j]))); Put16(V, me + 6 + 2 * j, (int)Math.Min(32767, Math.Ceiling((b - mid[j]) / step[j]))); }
            if (l.Count == 1) { Put16(V, me + 12, l[0]); Put16(V, me + 14, 1); return; } int ax = 0; double big = -1; for (int j = 0; j < 3; j++) { double e = l.Max(i => w[i][j] + w[i][j + 3]) - l.Min(i => w[i][j] + w[i][j + 3]); if (e > big) { big = e; ax = j; } } var o = l.OrderBy(i => w[i][ax] + w[i][ax + 3]).ToList(); int h = o.Count / 2; Node(V, s, w, mid, step, o.GetRange(0, h), ref at); Node(V, s, w, mid, step, o.GetRange(h, o.Count - h), ref at); Put16(V, me + 12, at - first); Put16(V, me + 14, 0); // how far to skip
        }
        /// Every piece must be found once in the search tree, inside the box that leads to it.
        public static void Check(IList<byte> b)
        {
            Set s = Read(b); var seen = new int[s.N]; int n = 2 * s.N - 1; for (int k = 0; k < n; k++) { int o = s.Nodes + 16 * k, c = U16(b, o + 14), x = U16(b, o + 12); if (c == 0) { if (x <= 2 || k + x > n) throw No("a branch of the search tree leads nowhere"); continue; } if (c != 1 || x >= s.N) throw No("a leaf of the search tree is wrong"); seen[x]++; double[] w = Where(b, s, x); for (int j = 0; j < 3; j++) { double c0 = F(b, s.Tree + 32 + 4 * j), q = F(b, s.Tree + 64 + 4 * j); if (c0 + q * (short)U16(b, o + 2 * j) > w[j] + 1e-3 || c0 + q * (short)U16(b, o + 6 + 2 * j) < w[j + 3] - 1e-3) throw No("the search tree misses piece " + x); } } if (seen.Any(v => v != 1)) throw No("the search tree does not hold every piece once");
        }
    }
}
