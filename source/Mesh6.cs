// LCK Map Maker - makes uneven ground and whole blocks solid: the drawn triangles as the game's own solid mesh (shape type 5).
// Laid out as in 362 of the game's own meshes. The game only keeps them in props that do not break: inside one that breaks it is a try.
using System;
using System.Collections.Generic;
using System.Linq;
using LckCarMaker;

namespace LckMapMaker
{
    public class Mesh6
    {
        public const int Most = 4000;           // triangles in one mesh: the game's biggest has 4,522
        public double[] Mid = new double[3], Half = new double[3]; public double Area; public int Tris;
        readonly List<int[]> V = new List<int[]>(), T = new List<int[]>(); readonly double[] step = new double[3]; readonly List<int[]> nodes = new List<int[]>(); List<int> order = new List<int>();

        /// The triangles cut into pieces of at most `Most`, side by side.
        public static List<Mesh6> Cut(IList<float> P, IList<int> T)
        {
            var o = new List<Mesh6>(); var todo = new Stack<List<int>>(); todo.Push(Enumerable.Range(0, T.Count / 3).ToList()); while (todo.Count > 0)
            {
                var l = todo.Pop(); if (l.Count == 0) continue; if (l.Count <= Most) { var m = new Mesh6(P, T, l); if (m.Tris > 0) o.Add(m); continue; }
                int ax = 0; double big = -1; for (int k = 0; k < 3; k++) { double a = 1e9, b = -1e9; foreach (int t in l) { double c = Mean(P, T, t, k); a = Math.Min(a, c); b = Math.Max(b, c); } if (b - a > big) { big = b - a; ax = k; } } l = l.OrderBy(t => Mean(P, T, t, ax)).ToList(); int parts = (l.Count + Most - 1) / Most, h = (int)((long)l.Count * (parts / 2) / parts); todo.Push(l.GetRange(0, h)); todo.Push(l.GetRange(h, l.Count - h));
            }
            return o;
        }
        static double Mean(IList<float> P, IList<int> T, int t, int k) { return (P[3 * T[3 * t] + k] + P[3 * T[3 * t + 1] + k] + P[3 * T[3 * t + 2] + k]) / 3.0; }

        Mesh6(IList<float> P, IList<int> I, List<int> l)
        {
            for (int k = 0; k < 3; k++) { double a = 1e9, b = -1e9; foreach (int t in l) for (int j = 0; j < 3; j++) { double v = P[3 * I[3 * t + j] + k]; a = Math.Min(a, v); b = Math.Max(b, v); } Mid[k] = (a + b) / 2; Half[k] = (b - a) / 2 + 0.001; step[k] = Half[k] / 32767; }
            var at = new Dictionary<long, int>(); var had = new HashSet<string>(); foreach (int t in l)
            {
                var r = new int[3]; for (int j = 0; j < 3; j++) { var q = new int[3]; for (int k = 0; k < 3; k++) q[k] = (int)Math.Max(-32767, Math.Min(32767, Math.Round((P[3 * I[3 * t + j] + k] - Mid[k]) / step[k]))); long key = (q[0] + 32768L) << 32 | (q[1] + 32768L) << 16 | (q[2] + 32768L); int x; if (!at.TryGetValue(key, out x)) { at[key] = x = V.Count; V.Add(q); } r[j] = x; }
                if (r[0] == r[1] || r[1] == r[2] || r[0] == r[2]) continue; double ar; Normal(r, out ar); if (ar < 1e-5) continue; int s = r[0] < r[1] && r[0] < r[2] ? 0 : r[1] < r[2] ? 1 : 2; if (!had.Add(r[s] + " " + r[(s + 1) % 3] + " " + r[(s + 2) % 3])) continue; T.Add(r); Area += ar;
            }
            if (V.Count > 32767) throw new LckCarMaker.Oops("a piece of the ground is too fine"); Tris = T.Count; if (Tris > 0) Tree(Enumerable.Range(0, Tris).ToList());
        }
        double[] At(int v) { return new[] { V[v][0] * step[0], V[v][1] * step[1], V[v][2] * step[2] }; }
        double[] Normal(int[] t, out double area) { double[] p = At(t[0]), q = At(t[1]), r = At(t[2]), a = { q[0] - p[0], q[1] - p[1], q[2] - p[2] }, b = { r[0] - p[0], r[1] - p[1], r[2] - p[2] }, n = { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] }; double l = Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]); area = l / 2; if (l > 0) for (int k = 0; k < 3; k++) n[k] /= l; return n; }

        /// The search tree: at most four triangles in a leaf, the triangles in the order of the leaves.
        void Tree(List<int> l)
        {
            int me = nodes.Count; var n = new int[8]; nodes.Add(n); for (int k = 0; k < 3; k++) { n[k] = l.Min(t => T[t].Min(v => V[v][k])); n[3 + k] = l.Max(t => T[t].Max(v => V[v][k])); } if (l.Count <= 4) { n[6] = order.Count; n[7] = l.Count; order.AddRange(l); return; }
            int ax = 0; double big = -1; for (int k = 0; k < 3; k++) { double e = (n[3 + k] - n[k]) * step[k]; if (e > big) { big = e; ax = k; } } var s = l.OrderBy(t => T[t].Sum(v => (long)V[v][ax])).ToList(); int h = (s.Count / 2 + 3) / 4 * 4; if (h >= s.Count) h = s.Count / 2; Tree(s.GetRange(0, h)); Tree(s.GetRange(h, s.Count - h)); n[6] = nodes.Count - me; // how FAR to skip, not where to: true for all 195,224 stock branches looked at
        }

        static void F(byte[] b, int at, params double[] v) { for (int i = 0; i < v.Length; i++) Buffer.BlockCopy(BitConverter.GetBytes((float)v[i]), 0, b, at + 4 * i, 4); }
        static void U(byte[] b, int at, uint v) { Buffer.BlockCopy(BitConverter.GetBytes(v), 0, b, at, 4); }
        static void U(List<byte> b, int at, uint v) { for (int i = 0; i < 4; i++) b[at + i] = (byte)(v >> 8 * i); }
        static void S(byte[] b, int at, int v) { b[at] = (byte)v; b[at + 1] = (byte)(v >> 8); }
        static int Add(List<byte> o, byte[] b) { while (o.Count % 16 != 0) o.Add(0); int a = o.Count; o.AddRange(b); return a; }
        /// Adds the mesh, its middle at 0, and gives back where its record stands.
        public int Write(List<byte> o, uint surface) { return Write(o, surface, new double[3]); }
        /// The same with its middle at `c`: map collision stands at its real place in the world.
        /// `names`: map collision also says what its triangles came from; a shape inside a model never does.
        public int Write(List<byte> o, uint surface, double[] c) { return Write(o, surface, c, true); }
        public int Write(List<byte> o, uint surface, double[] c, bool names)
        {
            var place = new int[Tris]; for (int i = 0; i < Tris; i++) place[order[i]] = i; var edges = new Dictionary<long, List<int>>(); for (int t = 0; t < Tris; t++) for (int e = 0; e < 3; e++) { int a = T[t][e], b = T[t][(e + 1) % 3]; long key = (long)Math.Min(a, b) << 32 | (uint)Math.Max(a, b); List<int> l; if (!edges.TryGetValue(key, out l)) edges[key] = l = new List<int>(); l.Add(3 * t + e); }
            var N = new double[Tris][]; double ar; for (int t = 0; t < Tris; t++) N[t] = Normal(T[t], out ar); var pol = new byte[16 * Tris]; for (int t = 0; t < Tris; t++)
            {
                int p = 16 * place[t]; for (int e = 0; e < 3; e++)
                {
                    int a = T[t][e], b = T[t][(e + 1) % 3]; S(pol, p + 4 + 2 * e, a); S(pol, p + 10 + 2 * e, 0xffff); var l = edges[(long)Math.Min(a, b) << 32 | (uint)Math.Max(a, b)]; if (l.Count != 2) continue; int w = l[0] / 3 == t ? l[1] : l[0], n = w / 3; if (n == t || T[n][w % 3] != b) continue;        // a clean edge: two triangles, wound the same way round
                    S(pol, p + 10 + 2 * e, place[n]); double[] z = At(T[n][(w % 3 + 2) % 3]), y = At(a); double s = 0, dot = 0; for (int k = 0; k < 3; k++) { s += N[t][k] * (z[k] - y[k]); dot += N[t][k] * N[n][k]; } if (s < 0) pol[p + e] = (byte)Math.Min(255, Math.Floor(Math.Acos(Math.Max(-1, Math.Min(1, dot))) / Math.PI * 255));
                }
            }
            var pad = step.Select(x => (int)Math.Min(32767, Math.Ceiling(0.005 / x))).ToArray(); var ver = new byte[6 * V.Count]; for (int i = 0; i < V.Count; i++) for (int k = 0; k < 3; k++) S(ver, 6 * i + 2 * k, V[i][k]); var nod = new byte[16 * nodes.Count]; for (int i = 0; i < nodes.Count; i++) for (int k = 0; k < 8; k++) S(nod, 16 * i + 2 * k, k < 3 ? Math.Max(-32768, nodes[i][k] - pad[k]) : k < 6 ? Math.Min(32767, nodes[i][k] + pad[k - 3]) : nodes[i][k]);
            var tr = new byte[0x70]; F(tr, 0, -Half[0], -Half[1], -Half[2], 0, Half[0], Half[1], Half[2]); U(tr, 0x0c, 1); U(tr, 0x1c, 0x3ba3d70a); U(tr, 0x2c, 0x3b23d70a); F(tr, 0x30, 1 / step[0], 1 / step[1], 1 / step[2]); U(tr, 0x3c, 0x4b47fe70); F(tr, 0x40, step); U(tr, 0x4c, 0x33a3d852); U(tr, 0x58, (uint)nodes.Count); U(tr, 0x5c, (uint)nodes.Count);
            var r = new byte[0x150]; /* 0x150, not 0x140: the game also looks up addresses at +0x138 and +0x148, which must be 0 */ U(r, 0x10, 0x4105); F(r, 0x14, Math.Sqrt(Half.Sum(x => x * x)) + 0.005); F(r, 0x20, Half); U(r, 0x2c, 0x3ba3d70a); F(r, 0x30, -Half[0], -Half[1], -Half[2]); U(r, 0x3c, 1); F(r, 0x60, 1, 1, 1, 1); U(r, 0x84, (uint)V.Count); F(r, 0x90, step); U(r, 0x9c, 0x33a3d852); U(r, 0xac, 0x3b23d70a); U(r, 0xd0, (uint)V.Count); U(r, 0xd4, (uint)Tris); U(r, 0xd8, 0x10000); U(r, 0x120, 1);
            if (c.Any(x => x != 0)) { double[] lo = { c[0] - Half[0], c[1] - Half[1], c[2] - Half[2] }, hi = { c[0] + Half[0], c[1] + Half[1], c[2] + Half[2] }; F(r, 0x20, hi); F(r, 0x30, lo); F(r, 0x40, c); F(r, 0x50, c); F(r, 0xa0, c); F(tr, 0, lo); F(tr, 0x10, hi); F(tr, 0x20, c); }
            int at = Add(o, r); var mat = new byte[8]; U(mat, 0, surface); Link(o, at + 0x88, Add(o, pol)); Link(o, at + 0xb0, Add(o, ver)); Link(o, at + 0xf0, Add(o, mat)); Link(o, at + 0x118, Add(o, new byte[Tris])); int th = Add(o, tr); Link(o, at + 0x130, th); Link(o, th + 0x50, Add(o, nod));
            // Only in map collision (all 287 stock meshes of the island have it, no prop has): the 64-bit names of the things the triangles came from, and runs of (which name, how many triangles).
            if (names && c.Any(x => x != 0)) { if (Tris > 65535) throw new LckCarMaker.Oops("a piece of the ground is too fine"); var run = new byte[4]; S(run, 2, Tris); U(o, at + 0x140, 1); U(o, at + 0x144, 2); Link(o, at + 0x138, Add(o, BitConverter.GetBytes(LckCarMaker.H.Name64("lckmap")))); Link(o, at + 0x148, Add(o, run)); }
            return at;
        }
        static void Link(List<byte> o, int at, int to) { byte[] b = BitConverter.GetBytes(0x50000000UL + (uint)to); for (int i = 0; i < 8; i++) o[at + i] = b[i]; }
    }
}
