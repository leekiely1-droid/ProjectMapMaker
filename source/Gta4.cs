// LCK Map Maker - reads GTA IV models (.wdr, .wdd) and textures (.wtd) that the user exported from their own game.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace LckMapMaker
{
    public class Tex
    {
        public string Name; public int W, H, Levels, At; public bool Dxt5; public byte[] D; int[] small; int sw, sh;
        /// A small unpacked copy (at most 128 across) for drawing: 0xAARRGGBB.
        public int Sample(float u, float v)
        {
            if (small == null) Unpack(); int x = (int)((u - Math.Floor(u)) * sw), y = (int)((v - Math.Floor(v)) * sh); return small[Math.Max(0, Math.Min(sh - 1, y)) * sw + Math.Max(0, Math.Min(sw - 1, x))];      // a point without a proper texture place gives a wild number
        }
        void Unpack()
        {
            int l = 0, a = At, w = W, h = H, bs = Dxt5 ? 16 : 8; while (l + 1 < Levels && Math.Max(w, h) > 128) { a += Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * bs; w = Math.Max(1, w / 2); h = Math.Max(1, h / 2); l++; }
            var o = new int[w * h]; int bw = Math.Max(1, (w + 3) / 4), bh = Math.Max(1, (h + 3) / 4);
            for (int by = 0; by < bh; by++) for (int bx = 0; bx < bw; bx++)
            {
                int p = a + (by * bw + bx) * bs, c = Dxt5 ? p + 8 : p, c0 = BitConverter.ToUInt16(D, c), c1 = BitConverter.ToUInt16(D, c + 2); uint bits = BitConverter.ToUInt32(D, c + 4); int[] r = { c0 >> 11, c1 >> 11, 0, 0 }, g = { c0 >> 5 & 63, c1 >> 5 & 63, 0, 0 }, b = { c0 & 31, c1 & 31, 0, 0 };
                for (int k = 0; k < 2; k++) { r[k] = r[k] * 255 / 31; g[k] = g[k] * 255 / 63; b[k] = b[k] * 255 / 31; } bool four = Dxt5 || c0 > c1; foreach (int[] q in new[] { r, g, b }) { q[2] = four ? (2 * q[0] + q[1]) / 3 : (q[0] + q[1]) / 2; q[3] = four ? (q[0] + 2 * q[1]) / 3 : 0; }
                ulong ab = Dxt5 ? BitConverter.ToUInt64(D, p) >> 16 : 0; int a0 = D[p], a1 = D[p + 1];
                for (int i = 0; i < 16; i++) { int x = bx * 4 + i % 4, y = by * 4 + i / 4; int n = (int)(bits >> 2 * i) & 3, al = !four && n == 3 ? 0 : 255; if (Dxt5) { int z = (int)(ab >> 3 * i) & 7; al = z == 0 ? a0 : z == 1 ? a1 : a0 > a1 ? ((8 - z) * a0 + (z - 1) * a1) / 7 : z == 6 ? 0 : z == 7 ? 255 : ((6 - z) * a0 + (z - 1) * a1) / 5; } if (x < w && y < h) o[y * w + x] = al << 24 | r[n] << 16 | g[n] << 8 | b[n]; }
            }
            sw = w; sh = h; small = o;
        }
    }
    public class Part { public string Shader, Dif; public float[] P, N, UV; public ushort[] T; }
    public class Model4 { public string Name; public float[] Lo, Hi; public List<Part> Parts = new List<Part>(); public int Triangles { get { return Parts.Sum(p => p.T.Length / 3); } } }

    /// A GTA IV resource file, unpacked.
    class Rsc5
    {
        public readonly byte[] D; public readonly int V; readonly string file;
        public Rsc5(string f)
        {
            file = Path.GetFileName(f); byte[] b = File.ReadAllBytes(f); if (b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x05435352) throw new Oops(file + " is not a GTA IV file this program can read. Export it as it is, without converting."); uint fl = BitConverter.ToUInt32(b, 8);
            V = (int)(fl & 0x7ff) << (int)((fl >> 11 & 15) + 8); int g = (int)(fl >> 15 & 0x7ff) << (int)((fl >> 26 & 15) + 8); D = new byte[V + g]; int got = 0;
            try { using (var d = new DeflateStream(new MemoryStream(b, 14, b.Length - 14), CompressionMode.Decompress)) for (int n; got < D.Length && (n = d.Read(D, got, D.Length - got)) > 0; ) got += n; } catch (InvalidDataException) { throw new Oops(file + " could not be unpacked. Export it again."); } if (got < D.Length) throw new Oops(file + " is cut short. Export it again.");
        }
        void Room(long o, long n) { if (o < 0 || n < 0 || o + n > D.Length) throw new Oops(file + " is damaged (it points outside itself)."); }
        public int U16(int o) { Room(o, 2); return BitConverter.ToUInt16(D, o); }
        public uint U32(int o) { Room(o, 4); return BitConverter.ToUInt32(D, o); }
        public float F(int o) { Room(o, 4); return BitConverter.ToSingle(D, o); }
        public int P(int o) { uint q = U32(o); int k = (int)(q >> 28), a = (int)(q & 0xfffffff); return k == 5 ? a : k == 6 ? V + a : -1; }
        public string Text(int a) { if (a < 0) return ""; int e = a; while (e < D.Length && D[e] != 0 && e - a < 300) e++; return Encoding.ASCII.GetString(D, a, e - a); }

        static readonly int[] Sizes = { 2, 4, 6, 8, 4, 8, 12, 16, 4, 4, 4, 8, 6, 8, 4, 8 };
        static string Short(string s) { s = s.ToLowerInvariant(); s = s.Substring(s.LastIndexOfAny(new[] { '/', '\\' }) + 1); return s.EndsWith(".dds") ? s.Substring(0, s.Length - 4) : s; }

        /// A thing with moving parts (.wft): every part's own drawing, put where its joint is, in one still model.
        public Model4 Still(string name)
        {
            int o = P(0xb4), k = P(0xd4), sk = o < 0 ? -1 : P(o + 12), bones = sk < 0 ? -1 : P(sk), nb = sk < 0 ? 0 : U16(sk + 0x14); if (o < 0) throw new Oops(file + " has no model in it."); var m = Model(o, name); int sg = P(o + 8);
            for (int i = 0; k >= 0 && i < D[0x1f3]; i++)
            {
                int c = P(k + 4 * i), d = c < 0 ? -1 : P(c + 0x90); if (d < 0) continue; Model4 part = Model(d, name, sg); if (part.Parts.Count == 0) continue; int id = U16(c + 0x0e), b = Enumerable.Range(0, nb).FirstOrDefault(q => U16(bones + 0xe0 * q + 0x18) == id) * 0xe0 + bones; if (nb == 0) { m.Parts.AddRange(part.Parts); continue; }
                float x = F(b + 0x60), y = F(b + 0x64), z = F(b + 0x68); foreach (Part q in part.Parts) { for (int v = 0; v < q.P.Length; v += 3) { q.P[v] += x; q.P[v + 1] += y; q.P[v + 2] += z; } m.Parts.Add(q); }
            }
            return m;
        }
        public Model4 Model(int o, string name, int shaders = -1)
        {
            var m = new Model4 { Name = name, Lo = new[] { F(o + 32), F(o + 36), F(o + 40) }, Hi = new[] { F(o + 48), F(o + 52), F(o + 56) } }; var sh = new List<string[]>(); int sg = shaders >= 0 ? shaders : P(o + 8);
            if (sg >= 0) { int l = P(sg + 8); for (int i = 0; i < U16(sg + 12); i++) { int s = P(l + 4 * i), par = P(s + 0x14), ty = P(s + 0x24), n = (int)U32(s + 0x1c); string dif = null; for (int k = 0; k < n && k < 64 && dif == null; k++) { Room(ty + k, 1); if (D[ty + k] != 0) continue; int t = P(par + 4 * k); if (t >= 0) dif = Short(Text(P(t + 0x14))); } sh.Add(new[] { Text(P(s + 0x44)), dif }); } }
            int c = P(o + 0x40); if (c < 0) return m; int ms = P(c);
            for (int i = 0; i < U16(c + 4); i++)
            {
                int mo = P(ms + 4 * i), gs = P(mo + 4), map = P(mo + 0x10); for (int j = 0; j < U16(mo + 8); j++)
                {
                    int g = P(gs + 4 * j), vb = P(g + 12), ib = P(g + 0x1c), n = U16(vb + 4), st = (int)U32(vb + 12), de = P(vb + 16), vd = P(vb + 8), ni = (int)U32(ib + 4) / 3 * 3, id = P(ib + 8); uint fl = U32(de); Room(de + 8, 8); ulong ty = BitConverter.ToUInt64(D, de + 8); Room(vd, (long)n * st); Room(id, 2L * ni);
                    var off = new int[16]; int a = 0; for (int k = 0; k < 16; k++) { off[k] = -1; if ((fl >> k & 1) == 0) continue; off[k] = a; a += Sizes[(int)(ty >> 4 * k) & 15]; } if (a != st || off[0] != 0) throw new Oops(file + " has a part in a layout this program does not know.");
                    var p = new Part { P = new float[3 * n], N = off[3] >= 0 ? new float[3 * n] : null, UV = off[6] >= 0 ? new float[2 * n] : null, T = new ushort[ni] }; Buffer.BlockCopy(D, id, p.T, 0, 2 * ni); foreach (ushort t in p.T) if (t >= n) throw new Oops(file + " is damaged (a triangle without points).");
                    for (int v = 0; v < n; v++) { int q = vd + v * st; Buffer.BlockCopy(D, q, p.P, 12 * v, 12); if (p.N != null) Buffer.BlockCopy(D, q + off[3], p.N, 12 * v, 12); if (p.UV != null) Buffer.BlockCopy(D, q + off[6], p.UV, 8 * v, 8); }
                    int x = map < 0 ? 0 : U16(map + 2 * j); if (x < sh.Count) { p.Shader = sh[x][0]; p.Dif = sh[x][1]; } m.Parts.Add(p);
                }
            }
            return m;
        }
        /// The models of a .wdd by the hash of their name.
        public Dictionary<uint, Model4> Dict() { var r = new Dictionary<uint, Model4>(); int h = P(0x10), l = P(0x18); for (int i = 0; i < U16(0x1c); i++) { uint k = U32(h + 4 * i); r[k] = Model(P(l + 4 * i), "0x" + k.ToString("x8")); } return r; }
        /// The textures of a dictionary (a .wtd, or the one inside a model).
        public void Textures(int o, Dictionary<string, Tex> into)
        {
            if (o < 0) return; int l = P(o + 0x18); for (int i = 0; i < U16(o + 0x1c); i++)
            {
                int t = P(l + 4 * i), w = U16(t + 0x1c), h = U16(t + 0x1e), at = P(t + 0x48), lev = Math.Max(1, (int)D[t + 0x27]); uint f = U32(t + 0x20); if (at < 0 || f != 0x31545844 && f != 0x35545844) continue; var x = new Tex { Name = Short(Text(P(t + 0x14))), W = w, H = h, Levels = lev, At = at, D = D, Dxt5 = f == 0x35545844 };
                long z = 0; for (int k = 0; k < lev; k++) z += Math.Max(1, (Math.Max(1, w >> k) + 3) / 4) * Math.Max(1, (Math.Max(1, h >> k) + 3) / 4) * (x.Dxt5 ? 16 : 8); Room(at, z); if (!into.ContainsKey(x.Name)) into[x.Name] = x;
            }
        }
    }

    /// Loads what a block needs, each file once.
    public class Loader
    {
        readonly City c; readonly Dictionary<uint, Model4> models = new Dictionary<uint, Model4>(), kept = new Dictionary<uint, Model4>(); readonly HashSet<string> open = new HashSet<string>(StringComparer.OrdinalIgnoreCase); public readonly Dictionary<string, Tex> Pics = new Dictionary<string, Tex>(); public readonly SortedSet<string> Missing = new SortedSet<string>(), Broken = new SortedSet<string>();
        /// Things with moving parts (.wft) that are taken as still ones.
        public static readonly HashSet<string> Still = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Loader(City city) { c = city; if (c.Five) Pics[Rsc7.LinePic] = Rsc7.Dark(); }
        public Model4 Get(Place p)
        {
            Model4 m; if (p.O == null) return null; if (models.TryGetValue(p.Hash, out m)) return City5.Stretch(m, p); if (c.Five) return City5.Stretch(models[p.Hash] = City5.Patched(City5.Get(c, p, Pics, open, Missing, Broken), p.O.Name), p); bool dict = !string.IsNullOrEmpty(p.O.Wdd) && p.O.Wdd != "null"; string n = dict ? p.O.Wdd + ".wdd" : p.O.Name + ".wdr", f;
            if (dict && kept.TryGetValue(p.Hash, out m)) { } else if (!c.Files.TryGetValue(n, out f) && !(!dict && (p.Inside != null || Still.Contains(p.O.Name)) && c.Files.TryGetValue(p.O.Name + ".wft", out f))) Missing.Add(n); else try { var r = new Rsc5(f); if (dict) { foreach (var e in r.Dict()) if (!models.ContainsKey(e.Key)) kept[e.Key] = e.Value; kept.TryGetValue(p.Hash, out m); } else { bool still = f.EndsWith(".wft", StringComparison.OrdinalIgnoreCase); m = still ? r.Still(p.O.Name) : r.Model(0, p.O.Name); int sg = r.P(still ? r.P(0xb4) + 8 : 8); if (sg >= 0) r.Textures(r.P(sg + 4), Pics); } if (m == null) Broken.Add(n + ": " + p.O.Name + " is not in it"); } catch (Oops e) { Broken.Add(e.Message); }
            foreach (string x in c.TxdChain(p.O.Txd)) { string t = x + ".wtd"; if (!open.Add(t)) continue; if (!c.Files.TryGetValue(t, out f)) Missing.Add(t); else try { new Rsc5(f).Textures(0, Pics); } catch (Oops e) { Broken.Add(e.Message); } } return models[p.Hash] = m;
        }
    }

    /// Draws a block at a slant, with its own textures: no graphics card needed.
    public static class Shot
    {
        public static System.Drawing.Bitmap Draw(City c, List<Place> ps, int W, int H, bool flip, Loader load, out int pieces, out long tris)
        {
            pieces = 0; tris = 0; var col = new int[W * H]; var dep = new float[W * H]; for (int i = 0; i < col.Length; i++) { col[i] = unchecked((int)0xff101822); dep[i] = float.MinValue; }
            var all = ps.Select(p => new { p, m = load.Get(p) }).Where(x => x.m != null && x.m.Parts.Count > 0).ToList(); if (all.Count == 0) return Pack(col, W, H); double ca = Math.Cos(0.6), sa = Math.Sin(0.6), tilt = 0.62, up = Math.Sqrt(1 - tilt * tilt); Func<float[], double[]> proj = w => { double x = ca * w[0] - sa * w[1], y = sa * w[0] + ca * w[1]; return new[] { x, y * tilt + w[2] * up, w[2] * tilt - y * up }; };
            var cs = all.Select(x => proj(new[] { x.p.X, x.p.Y, x.p.Z })).ToList(); double x0 = cs.Min(q => q[0]), x1 = cs.Max(q => q[0]), y0 = cs.Min(q => q[1]), y1 = cs.Max(q => q[1]), s = Math.Min(W / (x1 - x0 + 40), H / (y1 - y0 + 60)), mx = (x0 + x1) / 2, my = (y0 + y1) / 2;
            foreach (var x in all)
            {
                pieces++; tris += x.m.Triangles; Place p = x.p; if (!flip) p = new Place { X = p.X, Y = p.Y, Z = p.Z, Q = new[] { -p.Q[0], -p.Q[1], -p.Q[2], p.Q[3] } };
                foreach (Part q in x.m.Parts)
                {
                    int n = q.P.Length / 3; var v = new float[3 * n]; for (int i = 0; i < n; i++) { double[] w = proj(p.Turn(q.P[3 * i], q.P[3 * i + 1], q.P[3 * i + 2])); v[3 * i] = (float)((w[0] - mx) * s + W / 2.0); v[3 * i + 1] = (float)(H / 2.0 - (w[1] - my) * s); v[3 * i + 2] = (float)w[2]; } Tex tx; if (q.Dif == null || !load.Pics.TryGetValue(q.Dif, out tx)) tx = null;
                    for (int t = 0; t < q.T.Length; t += 3) Tri(col, dep, W, H, v, q, tx, q.T[t], q.T[t + 1], q.T[t + 2]);
                }
            }
            return Pack(col, W, H);
        }
        static void Tri(int[] col, float[] dep, int W, int H, float[] v, Part q, Tex tx, int a, int b, int c)
        {
            float ax = v[3 * a], ay = v[3 * a + 1], bx = v[3 * b], by = v[3 * b + 1], cx = v[3 * c], cy = v[3 * c + 1], ar = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (Math.Abs(ar) < 1e-6f) return; int x0 = Math.Max(0, (int)Math.Ceiling(Math.Min(ax, Math.Min(bx, cx)))), x1 = Math.Min(W - 1, (int)Math.Max(ax, Math.Max(bx, cx))), y0 = Math.Max(0, (int)Math.Ceiling(Math.Min(ay, Math.Min(by, cy)))), y1 = Math.Min(H - 1, (int)Math.Max(ay, Math.Max(by, cy)));
            float light = 1; if (q.N != null) light = 0.65f + 0.35f * Math.Max(0, q.N[3 * a + 2]) + 0.15f * Math.Abs(q.N[3 * a]);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float u = ((bx - x) * (cy - y) - (cx - x) * (by - y)) / ar, w = ((cx - x) * (ay - y) - (ax - x) * (cy - y)) / ar, z = 1 - u - w; if (u < 0 || w < 0 || z < 0) continue; float d = u * v[3 * a + 2] + w * v[3 * b + 2] + z * v[3 * c + 2]; int o = y * W + x; if (d <= dep[o]) continue; int k = unchecked((int)0xffa050a0);
                if (tx != null && q.UV != null) { k = tx.Sample(u * q.UV[2 * a] + w * q.UV[2 * b] + z * q.UV[2 * c], u * q.UV[2 * a + 1] + w * q.UV[2 * b + 1] + z * q.UV[2 * c + 1]); if ((k >> 24 & 255) < 100) continue; }
                dep[o] = d; col[o] = unchecked((int)0xff000000) | Math.Min(255, (int)((k >> 16 & 255) * light)) << 16 | Math.Min(255, (int)((k >> 8 & 255) * light)) << 8 | Math.Min(255, (int)((k & 255) * light));
            }
        }
        static System.Drawing.Bitmap Pack(int[] c, int W, int H) { var b = new System.Drawing.Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppArgb); var d = b.LockBits(new System.Drawing.Rectangle(0, 0, W, H), System.Drawing.Imaging.ImageLockMode.WriteOnly, b.PixelFormat); System.Runtime.InteropServices.Marshal.Copy(c, 0, d.Scan0, c.Length); b.UnlockBits(d); return b; }
    }
}
