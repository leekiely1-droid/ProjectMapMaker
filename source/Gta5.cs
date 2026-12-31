// LCK Map Maker - reads GTA V files (.ymap, .ytyp, .ydr, .yft, .ytd) that the user exported from their own game with OpenIV. The older PC version of the game (models of version 165).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace LckMapMaker
{
    /// A GTA V resource file, unpacked.
    class Rsc7
    {
        public readonly byte[] D; public readonly int V; public readonly uint Version; readonly string file;
        static int Size(uint f) { return (0x200 << (int)(f & 15)) * (int)((f >> 27 & 1) + (f >> 26 & 1) * 2 + (f >> 25 & 1) * 4 + (f >> 24 & 1) * 8 + (f >> 17 & 0x7f) * 16 + (f >> 11 & 0x3f) * 32 + (f >> 7 & 15) * 64 + (f >> 5 & 3) * 128 + (f >> 4 & 1) * 256); }
        public Rsc7(string f)
        {
            file = Path.GetFileName(f); byte[] b = File.ReadAllBytes(f); if (b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x37435352) throw new Oops(file + " is not a GTA V file this program can read. Export it as it is, without converting."); Version = BitConverter.ToUInt32(b, 4); V = Size(BitConverter.ToUInt32(b, 8)); D = new byte[V + Size(BitConverter.ToUInt32(b, 12))]; int got = 0;
            try { using (var d = new DeflateStream(new MemoryStream(b, 16, b.Length - 16), CompressionMode.Decompress)) for (int n; got < D.Length && (n = d.Read(D, got, D.Length - got)) > 0; ) got += n; } catch (InvalidDataException) { throw new Oops(file + " could not be unpacked. Export it again."); } if (got < D.Length) throw new Oops(file + " is cut short. Export it again.");
        }
        void Room(long o, long n) { if (o < 0 || n < 0 || o + n > D.Length) throw new Oops(file + " is damaged (it points outside itself)."); }
        public int U16(int o) { Room(o, 2); return BitConverter.ToUInt16(D, o); } public uint U32(int o) { Room(o, 4); return BitConverter.ToUInt32(D, o); } public float F(int o) { Room(o, 4); return BitConverter.ToSingle(D, o); } public float[] Fs(int o, int n) { return Enumerable.Range(0, n).Select(i => F(o + 4 * i)).ToArray(); }
        public int P(int o) { Room(o, 8); ulong q = BitConverter.ToUInt64(D, o); int k = (int)(q >> 28), a = (int)(q & 0xfffffff); return k == 5 ? a : k == 6 ? V + a : -1; }
        public string Text(int a) { if (a < 0) return ""; int e = a; while (e < D.Length && D[e] != 0 && e - a < 300) e++; return Encoding.ASCII.GetString(D, a, e - a).ToLowerInvariant(); }
        /// The records of one kind in a list file.
        public IEnumerable<int> Of(uint kind, int size) { int n = U16(0x4c), t = P(0x30); for (int i = 0; i < n; i++) if (U32(t + 16 * i) == kind) { int l = (int)U32(t + 16 * i + 4), p = P(t + 16 * i + 8); Room(p, l); for (int k = 0; k + size <= l; k += size) yield return p + k; } }

        static readonly int[] Sizes = { 0, 4, 4, 8, 0, 8, 12, 16, 4, 4, 4, 0, 0, 0, 0, 0 };
        static readonly uint Dif = 0xF1FE2B71, Bump = 0x46B7C64F; static readonly uint[] Lay = Enumerable.Range(0, 4).Select(i => City.Joaat("TextureSampler_layer" + i)).ToArray(); static readonly uint Cable = City.Joaat("cable"); static readonly HashSet<uint> Leaves = new HashSet<uint>(new[] { "trees", "trees_lod", "trees_lod2", "trees_normal", "trees_normal_spec", "trees_normal_spec_tnt", "trees_tnt", "trees_normal_diffspec", "trees_shadow_proxy", "grass", "grass_batch" }.Select(City.Joaat));
        static readonly string[] Leaf = { "tree", "hedge", "bush", "branch", "grass", "leaf", "leaves" };
        class Mat { public string Shader, Dif; public string[] Layers; }
        /// Where the model with this name's number starts in a .ydd, a file that holds many models. -1: not in it.
        public int InDict(uint name) { int h = P(0x20), l = P(0x30); if (h < 0 || l < 0) return -1; for (int i = 0; i < U16(0x28); i++) if (U32(h + 4 * i) == name) return P(l + 8 * i); return -1; }
        /// The finest look of a model. The ground's materials mix four pictures by point colours: every triangle takes the one that is strongest there.
        public Model4 Model(bool frag, string name, Dictionary<string, Tex> into, int at = -1)
        {
            int o = at >= 0 ? at : frag ? P(0x30) : 0; if (o < 0) throw new Oops(file + " has no model in it."); var m = new Model4 { Name = name, Lo = Fs(o + 0x30, 3), Hi = Fs(o + 0x40, 3) }; var sh = new List<Mat>(); int sg = P(o + 0x10);
            if (sg >= 0)
            {
                int l = P(sg + 0x10); for (int i = 0; i < U16(sg + 0x18); i++)
                {
                    int s = P(l + 8 * i), q = P(s), n = D[s + 0x10], bucket = D[s + 0x11], k = q + 16 * n; for (int j = 0; j < n; j++) k += 16 * D[q + 16 * j]; var t = new Dictionary<uint, string>(); for (int j = 0; j < n; j++) if (D[q + 16 * j] == 0) { int a = P(q + 16 * j + 8); if (a >= 0) t[U32(k + 4 * j)] = Text(P(a + 0x28)); }
                    var x = new Mat(); uint h = U32(s + 8); string d; t.TryGetValue(Dif, out d); string bump; if (bucket == 2 && d != null && t.TryGetValue(Bump, out bump) && bump == d) d = null; x.Dif = d; if (t.ContainsKey(Lay[0])) { x.Layers = Lay.Select(y => { string z; return t.TryGetValue(y, out z) ? z : null; }).ToArray(); x.Dif = x.Layers[0]; }
                    x.Shader = h == Cable ? "wire" : Leaves.Contains(h) || bucket == 3 && Plant(name) || bucket == 3 && Leaf.Any(y => (d ?? "").Contains(y)) ? "trees" : bucket == 3 ? "cutout" : bucket == 2 || x.Dif == null ? "decal" : bucket == 0 ? "gta_default" : "gta_glass"; sh.Add(x);
                }
                if (P(sg + 8) >= 0) Textures(P(sg + 8), into);
            }
            var bones = Bones(P(o + 0x18)); int c = P(o + 0x50); if (c < 0) return m; if (Second(o, name)) c = P(o + 0x58); int ms = P(c); for (int i = 0; i < U16(c + 8); i++)
            {
                int mo = P(ms + 8 * i), gs = P(mo + 8), map = P(mo + 0x20); uint hang = U32(mo + 0x28); int bone = (int)(hang >> 24); float[] on = (hang >> 8 & 255) == 0 && bone < bones.Count ? bones[bone] : null; for (int j = 0; j < U16(mo + 0x10); j++)
                {
                    int g = P(gs + 8 * j), vb = P(g + 0x18), ib = P(g + 0x38), st = U16(vb + 8), n = (int)U32(vb + 0x18), vd = P(vb + 0x10), de = P(vb + 0x30), ni = (int)U32(ib + 8) / 3 * 3, id = P(ib + 0x10); if (n == 0 || ni == 0) continue; uint fl = U32(de); Room(de + 8, 8); ulong ty = BitConverter.ToUInt64(D, de + 8); Room(vd, (long)n * st); Room(id, 2L * ni); if (n > 65535) throw new Oops(file + " has a part with too many points.");
                    var off = new int[16]; int a = 0; for (int k = 0; k < 16; k++) { off[k] = -1; if ((fl >> k & 1) == 0) continue; off[k] = a; a += Sizes[(int)(ty >> 4 * k) & 15]; } if (a != st || off[0] != 0) throw new Oops(file + " has a part in a layout this program does not know.");
                    var p = new Part { P = new float[3 * n], N = off[3] >= 0 ? new float[3 * n] : null, UV = off[6] >= 0 ? new float[2 * n] : null, T = new ushort[ni] }; Buffer.BlockCopy(D, id, p.T, 0, 2 * ni); foreach (ushort t in p.T) if (t >= n) throw new Oops(file + " is damaged (a triangle without points).");
                    for (int v = 0; v < n; v++) { int q = vd + v * st; Buffer.BlockCopy(D, q, p.P, 12 * v, 12); if (p.N != null) Buffer.BlockCopy(D, q + off[3], p.N, 12 * v, 12); if (p.UV != null) Buffer.BlockCopy(D, q + off[6], p.UV, 8 * v, 8); }
                    if (on != null) Hang(p, on); Raise(p, name); Upright(p); if (name.StartsWith("prop_tree", StringComparison.OrdinalIgnoreCase) || name.StartsWith("h4_prop_tree", StringComparison.OrdinalIgnoreCase)) NoBall(p); int x = map < 0 ? 0 : U16(map + 2 * j); if (x >= sh.Count) { m.Parts.Add(p); continue; } Mat mt = sh[x]; p.Shader = mt.Shader; p.Dif = mt.Dif; City5.Back(p, name); if (mt.Shader == "wire") { p = Tube(p); if (p != null) m.Parts.Add(p); continue; } if (mt.Layers == null || off[5] < 0) { m.Parts.Add(p); continue; }
                    var by = new List<ushort>[4]; var sum = new int[4]; int main = 0; for (int pass = 0; pass < 2; pass++, main = Array.IndexOf(sum, sum.Max())) for (int t = 0; t < ni; t += 3)      // hard edges only where another picture clearly wins
                    {
                        double gr = 0, bl = 0; for (int k = 0; k < 3; k++) { int q = vd + p.T[t + k] * st + off[5]; gr += D[q + 1] / 765.0; bl += D[q + 2] / 765.0; } var w = new[] { (1 - gr) * (1 - bl), (1 - gr) * bl, gr * (1 - bl), gr * bl }; int best = 0; for (int k = 1; k < 4; k++) if (w[k] > w[best] && mt.Layers[k] != null) best = k; if (pass == 0) { sum[best]++; continue; } if (best != main && w[best] < 0.7) best = main; if (by[best] == null) by[best] = new List<ushort>(); for (int k = 0; k < 3; k++) by[best].Add(p.T[t + k]);
                    }
                    for (int k = 0; k < 4; k++) if (by[k] != null) m.Parts.Add(Only(p, by[k], mt.Layers[k]));
                }
            }
            return m;
        }
        /// Overhead wires are kept as a line of points, each there twice, with the way the line runs (its light direction) and how thick it is (its picture place): here thin three-sided tubes, seen but not solid.
        public const string Line = "line", LinePic = "lck_wire";
        static Part Tube(Part q)
        {
            if (q.N == null || q.UV == null) return null; var at = new Dictionary<string, int>(); var P = new List<float>(); var N = new List<float>(); var mid = new List<int>(); var no = new int[q.P.Length / 3]; for (int v = 0; v < no.Length; v++)
            {
                string k = q.P[3 * v].ToString("0.000") + " " + q.P[3 * v + 1].ToString("0.000") + " " + q.P[3 * v + 2].ToString("0.000"); if (at.TryGetValue(k, out no[v])) continue; at[k] = no[v] = mid.Count; mid.Add(v); double x = q.N[3 * v], y = q.N[3 * v + 1], z = q.N[3 * v + 2], l = Math.Sqrt(x * x + y * y + z * z), r = Math.Abs(q.UV[2 * v]); if (!(l > 1e-6)) { x = 1; y = z = 0; l = 1; } if (!(r > 0.03)) r = 0.03; if (r > 0.12) r = 0.12; x /= l; y /= l; z /= l;
                double[] s = Math.Abs(z) > 0.95 ? new[] { 0, z, -y } : new[] { y, -x, 0 }; double w = Math.Sqrt(s.Sum(e => e * e)); for (int e = 0; e < 3; e++) s[e] /= w; double[] u = { s[1] * z - s[2] * y, s[2] * x - s[0] * z, s[0] * y - s[1] * x }; for (int c = 0; c < 3; c++) { double g = Math.PI / 2 + c * 2 * Math.PI / 3; for (int e = 0; e < 3; e++) { double d = Math.Cos(g) * s[e] + Math.Sin(g) * u[e]; N.Add((float)d); P.Add((float)(q.P[3 * v + e] + r * d)); } }
            }
            var had = new HashSet<long>(); var T = new List<ushort>(); for (int t = 0; t < q.T.Length; t += 3) for (int e = 0; e < 3; e++)
            {
                int a = no[q.T[t + e]], b = no[q.T[t + (e + 1) % 3]]; if (a == b || !had.Add(((long)Math.Min(a, b) << 32) + Math.Max(a, b))) continue; for (int c = 0; c < 3; c++) { int d = (c + 1) % 3; foreach (var f in new[] { new[] { 3 * a + c, 3 * b + c, 3 * b + d }, new[] { 3 * a + c, 3 * b + d, 3 * a + d } })
                {
                    double[] i = { P[3 * f[1]] - P[3 * f[0]], P[3 * f[1] + 1] - P[3 * f[0] + 1], P[3 * f[1] + 2] - P[3 * f[0] + 2] }, j = { P[3 * f[2]] - P[3 * f[0]], P[3 * f[2] + 1] - P[3 * f[0] + 1], P[3 * f[2] + 2] - P[3 * f[0] + 2] }; double o = 0; for (int k = 0; k < 3; k++) o += (i[(k + 1) % 3] * j[(k + 2) % 3] - i[(k + 2) % 3] * j[(k + 1) % 3]) * (N[3 * f[0] + k] + N[3 * f[1] + k] + N[3 * f[2] + k]); if (P.Count / 3 > 65535) return null; T.Add((ushort)f[0]); T.Add((ushort)f[o < 0 ? 2 : 1]); T.Add((ushort)f[o < 0 ? 1 : 2]);
                } }
            }
            return T.Count == 0 ? null : new Part { Shader = Line, Dif = LinePic, P = P.ToArray(), N = N.ToArray(), UV = new float[P.Count / 3 * 2], T = T.ToArray() };
        }
        /// The plain dark picture of the wires.
        public static Tex Dark() { var d = new byte[(256 + 64 + 16 + 4 + 1) * 8]; for (int k = 0; k < d.Length; k += 8) { d[k] = 0xC3; d[k + 1] = 0x18; } return new Tex { Name = LinePic, W = 64, H = 64, Levels = 5, At = 0, D = d }; }
        /// Triangles of a look that are see-through sheets (material group 3).
        int Sheets(int o, int l)
        {
            int n = 0, sg = P(o + 0x10); if (l < 0 || sg < 0) return 0; int s = P(sg + 0x10), a = P(l); for (int i = 0; i < U16(l + 8); i++) { int mo = P(a + 8 * i), g = P(mo + 8), map = P(mo + 0x20); for (int j = 0; j < U16(mo + 0x10); j++) { int x = map < 0 ? 0 : U16(map + 2 * j); if (x < U16(sg + 0x18) && D[P(s + 8 * x) + 0x11] == 3) n += (int)U32(P(P(g + 8 * j) + 0x38) + 8) / 3; } } return n;
        }
        /// Everything see-through on a plant is leaves. (trees_shadow_proxy: GTA V's unseen balls round a tree that only throw its shadow.)
        static bool Plant(string name) { return (name.StartsWith("prop_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("h4_prop_", StringComparison.OrdinalIgnoreCase)) && name.IndexOf("street", StringComparison.OrdinalIgnoreCase) < 0 && Plants.Any(x => name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0); }
        static readonly string[] Plants = { "tree", "palm", "bush", "weed", "plant" };
        int Tris(int l) { int n = 0; if (l < 0) return 0; int a = P(l); for (int i = 0; i < U16(l + 8); i++) { int mo = P(a + 8 * i), g = P(mo + 8); for (int j = 0; j < U16(mo + 0x10); j++) n += (int)U32(P(P(g + 8 * j) + 0x38) + 8) / 3; } return n; }
        /// Small street things modelled to the last bolt (a trolley: 6,352 triangles) are taken in the game's own second look, if that is still a good one. Lamps and signals stay in their finest.
        bool Second(int o, string name)
        {
            if (!name.StartsWith("prop_", StringComparison.OrdinalIgnoreCase) || name.IndexOf("light", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("traffic", StringComparison.OrdinalIgnoreCase) >= 0) return false; int b = P(o + 0x58); if (b < 0) return false; int hi = Tris(P(o + 0x50)), lo = Tris(b); if (hi < 900 || lo >= hi) return false; if (!Plants.Any(x => name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0) && Sheets(o, b) > Sheets(o, P(o + 0x50))) return false; /* its steel (pylons, cranes) is only a see-through sheet there */ return lo >= 350 || lo >= 150 && Plants.Any(x => name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        /// Where the bones of a model stand, as 3 x 4 numbers: a lamp, an arm or a signal box is kept round its own bone and has to be moved there. null = stands where it is.
        List<float[]> Bones(int s)
        {
            var l = new List<float[]>(); if (s < 0) return l; int b = P(s + 0x20), n = U16(s + 0x5e); if (b < 0) return l; for (int i = 0; i < n; i++)
            {
                float[] q = Fs(b + 80 * i, 4), t = Fs(b + 80 * i + 16, 3), z = Fs(b + 80 * i + 32, 3); int up = (short)U16(b + 80 * i + 0x32); double w = Math.Sqrt(q.Sum(v => (double)v * v)); if (!(w > 0.5)) { q = new float[] { 0, 0, 0, 1 }; w = 1; } double x = q[0] / w, y = q[1] / w, k = q[2] / w, r = q[3] / w; if (z.Any(v => !(Math.Abs(v) > 1e-4f))) z = new[] { 1f, 1f, 1f };
                double[] a = { (1 - 2 * (y * y + k * k)) * z[0], 2 * (x * y - k * r) * z[1], 2 * (x * k + y * r) * z[2], t[0], 2 * (x * y + k * r) * z[0], (1 - 2 * (x * x + k * k)) * z[1], 2 * (y * k - x * r) * z[2], t[1], 2 * (x * k - y * r) * z[0], 2 * (y * k + x * r) * z[1], (1 - 2 * (x * x + y * y)) * z[2], t[2] };
                float[] f = up >= 0 && up < i ? l[up] : null; if (f != null) { var c = new double[12]; for (int e = 0; e < 3; e++) for (int d = 0; d < 4; d++) c[4 * e + d] = f[4 * e] * a[d] + f[4 * e + 1] * a[4 + d] + f[4 * e + 2] * a[8 + d] + (d == 3 ? f[4 * e + 3] : 0); a = c; } l.Add(a.Select(v => (float)v).ToArray());
            }
            for (int i = 0; i < l.Count; i++) if (l[i].Select((v, e) => Math.Abs(v - (e % 5 == 0 ? 1 : 0))).Max() < 1e-5f) l[i] = null; return l;
        }
        /// The red and white arm of a guard booth's barrier (prop_sec_barier_02a..04b with its post, prop_sec_barrier_ld_01a / 02a the arm alone; Cayo: h4_prop_h4_sec_barrier_ld_01a) stands upright, 86 degrees up from its hinge; the post stays. The arm = all connected pieces that lie wholly over 0.5 m.
        static void Raise(Part p, string name)
        {
            string n = name.ToLowerInvariant(); bool alone = n.StartsWith("prop_sec_barrier_ld_0") || n.StartsWith("h4_prop_h4_sec_barrier_ld_0"); if (!alone && !(n.StartsWith("prop_sec_barier_0") && n.Length == 19 && n[17] >= '2' && n[17] <= '4')) return; bool left = !alone && n[18] == 'a'; double px = alone || n[17] == '2' ? 0 : left ? -0.051 : 0.051, pz = alone ? 0 : n[17] == '2' ? 0.865 : n[17] == '3' ? 0.895 : 1.001, g = 86 * Math.PI / 180, k = Math.Cos(g), s = Math.Sin(g) * (left ? -1 : 1);
            int c = p.P.Length / 3; var to = Enumerable.Range(0, c).ToArray(); Func<int, int> top = v => { while (to[v] != v) v = to[v] = to[to[v]]; return v; }; var at = new Dictionary<string, int>(); for (int v = 0; v < c; v++) { string q = p.P[3 * v].ToString("0.000") + " " + p.P[3 * v + 1].ToString("0.000") + " " + p.P[3 * v + 2].ToString("0.000"); int o; if (at.TryGetValue(q, out o)) to[top(v)] = top(o); else at[q] = v; } for (int t = 0; t < p.T.Length; t += 3) { to[top(p.T[t])] = top(p.T[t + 1]); to[top(p.T[t + 1])] = top(p.T[t + 2]); }
            var low = new Dictionary<int, float>(); for (int v = 0; v < c; v++) { float z; int o = top(v); if (!low.TryGetValue(o, out z) || p.P[3 * v + 2] < z) low[o] = p.P[3 * v + 2]; }
            for (int v = 0; v < c; v++) { if (!alone && low[top(v)] < 0.5) continue; double x = p.P[3 * v] - px, z = p.P[3 * v + 2] - pz; p.P[3 * v] = (float)(px + k * x - s * z); p.P[3 * v + 2] = (float)(pz + s * x + k * z); if (p.N != null) { x = p.N[3 * v]; z = p.N[3 * v + 2]; p.N[3 * v] = (float)(k * x - s * z); p.N[3 * v + 2] = (float)(s * x + k * z); } }
        }
        static void Hang(Part p, float[] a)
        {
            for (int v = 0; v < p.P.Length; v += 3) { float x = p.P[v], y = p.P[v + 1], z = p.P[v + 2]; for (int e = 0; e < 3; e++) p.P[v + e] = a[4 * e] * x + a[4 * e + 1] * y + a[4 * e + 2] * z + a[4 * e + 3]; }
            if (p.N != null) for (int v = 0; v < p.N.Length; v += 3) { float x = p.N[v], y = p.N[v + 1], z = p.N[v + 2]; double[] n = Enumerable.Range(0, 3).Select(e => (double)a[4 * e] * x + a[4 * e + 1] * y + a[4 * e + 2] * z).ToArray(); double l = Math.Sqrt(n.Sum(e => e * e)); if (l > 1e-9) for (int e = 0; e < 3; e++) p.N[v + e] = (float)(n[e] / l); }
        }
        /// The names of the pictures in a picture file, without unpacking the pictures themselves.
        public static List<string> Names(string f)
        {
            var l = new List<string>(); byte[] h = new byte[16]; using (var s = File.OpenRead(f))
            {
                if (s.Read(h, 0, 16) < 16 || BitConverter.ToUInt32(h, 0) != 0x37435352) return l; int n = Size(BitConverter.ToUInt32(h, 8)); var d = new byte[n]; int got = 0; try { using (var z = new DeflateStream(s, CompressionMode.Decompress)) for (int k; got < n && (k = z.Read(d, got, n - got)) > 0; ) got += k; } catch (InvalidDataException) { return l; } if (got < n) return l;
                Func<int, int> at = o => { if (o < 0 || o + 8 > n) return -1; ulong q = BitConverter.ToUInt64(d, o); return q >> 28 == 5 && (int)(q & 0xfffffff) < n ? (int)(q & 0xfffffff) : -1; }; int b = at(0x30), c = n > 0x3a ? BitConverter.ToUInt16(d, 0x38) : 0; for (int i = 0; b >= 0 && i < c; i++) { int t = at(b + 8 * i), a = t < 0 ? -1 : at(t + 0x28); if (a < 0) continue; int e = a; while (e < n && d[e] != 0 && e - a < 300) e++; l.Add(Encoding.ASCII.GetString(d, a, e - a).ToLowerInvariant()); }
            }
            return l;
        }
        /// A big closed ball of few triangles in the crown, that only darkens the leaves from inside (prop_tree_lficus_05: 48 triangles, 6.7 m wide): without leaves it hangs in the air. Found with research/treeballs.py.
        static void NoBall(Part p)
        {
            var up = new Dictionary<string, string>(); var key = new string[p.P.Length / 3]; for (int v = 0; v < key.Length; v++) { key[v] = p.P[3 * v].ToString("0.000") + " " + p.P[3 * v + 1].ToString("0.000") + " " + p.P[3 * v + 2].ToString("0.000"); up[key[v]] = key[v]; }
            Func<string, string> root = k => { while (up[k] != k) { up[k] = up[up[k]]; k = up[k]; } return k; }; for (int t = 0; t < p.T.Length; t += 3) { string a = root(key[p.T[t]]); up[root(key[p.T[t + 1]])] = a; up[root(key[p.T[t + 2]])] = root(a); }
            var by = Enumerable.Range(0, p.T.Length / 3).GroupBy(t => root(key[p.T[3 * t]])).ToList(); var bad = new HashSet<int>(); foreach (var g in by)
            {
                var l = g.ToList(); if (l.Count > 200) continue; double vol = 0, box = 1, least = 1e9; foreach (int t in l) { int a = 3 * p.T[3 * t], b = 3 * p.T[3 * t + 1], c = 3 * p.T[3 * t + 2]; vol += (p.P[a] * (p.P[b + 1] * p.P[c + 2] - p.P[b + 2] * p.P[c + 1]) - p.P[a + 1] * (p.P[b] * p.P[c + 2] - p.P[b + 2] * p.P[c]) + p.P[a + 2] * (p.P[b] * p.P[c + 1] - p.P[b + 1] * p.P[c])) / 6.0; }
                for (int e = 0; e < 3; e++) { var x = l.SelectMany(t => new[] { p.P[3 * p.T[3 * t] + e], p.P[3 * p.T[3 * t + 1] + e], p.P[3 * p.T[3 * t + 2] + e] }).ToList(); double w = x.Max() - x.Min(); box *= w; least = Math.Min(least, w); } if (least > 2.5 && Math.Abs(vol) > 0.3 * box) bad.UnionWith(l);
            }
            if (bad.Count > 0) p.T = Enumerable.Range(0, p.T.Length / 3).Where(t => !bad.Contains(t)).SelectMany(t => new[] { p.T[3 * t], p.T[3 * t + 1], p.T[3 * t + 2] }).ToArray();
        }
        /// Cloth keeps its light directions in another form: broken ones are worked out from the triangles.
        static void Upright(Part p)
        {
            if (p.N == null) return; int n = p.N.Length / 3; var bad = new bool[n]; bool any = false; for (int v = 0; v < n; v++) { float a = p.N[3 * v], b = p.N[3 * v + 1], c = p.N[3 * v + 2], s = a * a + b * b + c * c; if (!(s > 0.25f && s < 4f)) any = bad[v] = true; } if (!any) return; var sum = new double[3 * n];
            for (int t = 0; t < p.T.Length; t += 3) { int i = 3 * p.T[t], j = 3 * p.T[t + 1], k = 3 * p.T[t + 2]; double[] u = { p.P[j] - p.P[i], p.P[j + 1] - p.P[i + 1], p.P[j + 2] - p.P[i + 2] }, w = { p.P[k] - p.P[i], p.P[k + 1] - p.P[i + 1], p.P[k + 2] - p.P[i + 2] }, m = { u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0] }; foreach (int q in new[] { i, j, k }) for (int e = 0; e < 3; e++) sum[q + e] += m[e]; }
            for (int v = 0; v < n; v++) if (bad[v]) { double l = Math.Sqrt(sum[3 * v] * sum[3 * v] + sum[3 * v + 1] * sum[3 * v + 1] + sum[3 * v + 2] * sum[3 * v + 2]); for (int e = 0; e < 3; e++) p.N[3 * v + e] = l > 1e-9 ? (float)(sum[3 * v + e] / l) : e == 2 ? 1 : 0; }
        }
        static Part Only(Part q, List<ushort> T, string dif)
        {
            var at = new Dictionary<ushort, ushort>(); var from = new List<int>(); var t = new ushort[T.Count]; for (int i = 0; i < t.Length; i++) { ushort n; if (!at.TryGetValue(T[i], out n)) { at[T[i]] = n = (ushort)from.Count; from.Add(T[i]); } t[i] = n; }
            Func<float[], int, float[]> pick = (a, w) => { if (a == null) return null; var o = new float[from.Count * w]; for (int i = 0; i < from.Count; i++) Array.Copy(a, from[i] * w, o, i * w, w); return o; }; return new Part { Shader = q.Shader, Dif = dif, P = pick(q.P, 3), N = pick(q.N, 3), UV = pick(q.UV, 2), T = t };
        }
        public void Textures(int o, Dictionary<string, Tex> into)
        {
            if (o < 0) return; int l = P(o + 0x30); for (int i = 0; i < U16(o + 0x38); i++)
            {
                int t = P(l + 8 * i), w = U16(t + 0x50), h = U16(t + 0x52), at = P(t + 0x70), lev = Math.Max(1, (int)D[t + 0x5d]); uint f = U32(t + 0x58); if (at < 0 || f != 0x31545844 && f != 0x35545844) continue; var x = new Tex { Name = Text(P(t + 0x28)), W = w, H = h, Levels = lev, At = at, D = D, Dxt5 = f == 0x35545844 };
                long z = 0; for (int k = 0; k < lev; k++) z += Math.Max(1, (Math.Max(1, w >> k) + 3) / 4) * Math.Max(1, (Math.Max(1, h >> k) + 3) / 4) * (x.Dxt5 ? 16 : 8); Room(at, z); if (Math.Max(w, h) < 16) { int bs = x.Dxt5 ? 16 : 8; var d = new byte[(256 + 64 + 16 + 4 + 1) * bs]; for (int k = 0; k < d.Length; k += bs) Buffer.BlockCopy(D, at, d, k, bs); x.D = d; x.At = 0; x.W = x.H = 64; x.Levels = 5; }      // a plain colour of one block: as an ordinary picture
                if (!into.ContainsKey(x.Name)) into[x.Name] = x;
            }
        }
    }

    public static class City5
    {
        const uint Ent = 3461354627, Plain = 2195127427, Time = 1991296364, Mlo = 273704021, MloAt = 164374718;
        public static bool Is(string export) { return !string.IsNullOrEmpty(export) && Directory.Exists(export) && Directory.EnumerateFiles(export, "*.ymap", SearchOption.AllDirectories).Any(); }
        public static City Load(string export, Action<string> log)
        {
            var c = new City { Five = true }; var maps = new List<string>(); var types = new List<string>(); var names = new Dictionary<uint, string>(); foreach (string f in Directory.EnumerateFiles(export, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                string e = Path.GetExtension(f).ToLowerInvariant(), n = Path.GetFileName(f); if (c.Files.ContainsKey(n)) continue; int cut = n.LastIndexOf('('); if (cut > 0 && n.IndexOf(").", cut) > cut + 1 && n.Substring(cut + 1, n.IndexOf(").", cut) - cut - 1).All(char.IsDigit) && File.Exists(Path.Combine(Path.GetDirectoryName(f), n.Substring(0, cut) + e))) continue;      /* OpenIV's second copy "name(1).ymap": everything would stand twice */ if (e == ".ymap" || e == ".ytyp") { var four = new byte[4]; using (var s4 = File.OpenRead(f)) s4.Read(four, 0, 4); if (four[0] != 'R' || four[1] != 'S' || four[2] != 'C') { c.Notes.Add(n + " is in the other format (PSIN), left out"); continue; } } if (e == ".ymap") maps.Add(f); else if (e == ".ytyp") types.Add(f); else if (e != ".ydr" && e != ".yft" && e != ".ytd" && e != ".ydd") continue; c.Files[n] = f; if (e != ".ymap" && e != ".ytyp") names[City.Joaat(Path.GetFileNameWithoutExtension(n))] = Path.GetFileNameWithoutExtension(n).ToLowerInvariant();
            }
            Func<uint, string> nm = h => { string s; return h == 0 ? "null" : names.TryGetValue(h, out s) ? s : "0x" + h.ToString("x8"); }; var inner = new Dictionary<uint, KeyValuePair<string, List<Place>>>();
            Func<Rsc7, int, string, Place> place = (r, o, area) => { var p = new Place { Hash = r.U32(o + 8), X = r.F(o + 32), Y = r.F(o + 36), Z = r.F(o + 40), Q = r.Fs(o + 48, 4), SXY = r.F(o + 64), SZ = r.F(o + 68), Level = (int)r.U32(o + 84), Lod = -1, Area = area }; float l = (float)Math.Sqrt(p.Q.Sum(x => x * x)); if (float.IsNaN(l) || l < 0.5f) { c.Notes.Add(area + ": a placement has no proper turn"); p.Q = new float[] { 0, 0, 0, 1 }; } else for (int k = 0; k < 4; k++) p.Q[k] /= l; Obj q; if (c.Objs.TryGetValue(p.Hash, out q)) p.O = q; return p; };
            foreach (string f in types) { var r = new Rsc7(f); string from = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); c.Lists++; foreach (var k in new[] { new { H = Plain, S = 144 }, new { H = Time, S = 160 }, new { H = Mlo, S = 240 } }) foreach (int o in r.Of(k.H, k.S)) { uint h = r.U32(o + 88); c.Objs[h] = new Obj { Timed = k.H == Time, Name = nm(h), Txd = nm(r.U32(o + 92)), Draw = r.F(o + 8), Flags = r.U32(o + 12), Lo = r.Fs(o + 32, 3), Hi = r.Fs(o + 48, 3), Wdd = nm(r.U32(o + 100)), From = from }; if (k.H == Mlo) inner[h] = new KeyValuePair<string, List<Place>>(from, null); } }
            foreach (string f in types) { string from = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); foreach (uint h in inner.Keys.ToList()) if (inner[h].Key == from) { var r = new Rsc7(f); var part = Sets(r); var own = Own(r, h); inner[h] = new KeyValuePair<string, List<Place>>(from, r.Of(Ent, 128).Where(o => own == null || own.Contains(o)).Select(o => { Place q = place(r, o, from); uint s; if (part.TryGetValue(o, out s)) q.Set = s; return q; }).ToList()); } }      // a list file can hold more than one interior: each takes its own things
            foreach (string f in maps)
            {
                var r = new Rsc7(f); string area = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); c.Layouts++; foreach (int o in r.Of(Ent, 128)) if ((r.U32(o + 12) & Unseen) == 0) c.Places.Add(place(r, o, area)); foreach (int o in r.Of(MloAt, 160))
                {
                    Place p = place(r, o, area); KeyValuePair<string, List<Place>> t; if (!inner.TryGetValue(p.Hash, out t)) continue; p.Q = new[] { -p.Q[0], -p.Q[1], -p.Q[2], p.Q[3] };      // an interior's own turn is not kept the other way round
                    foreach (Place q in t.Value) { float[] s = p.Turn(q.X, q.Y, q.Z), A = q.Q, B = p.Q; c.Inner.Add(new Place { Set = q.Set, Area = area, Inside = t.Key, Hash = q.Hash, O = q.O, SXY = q.SXY, SZ = q.SZ, Level = 0, Lod = -1, X = s[0], Y = s[1], Z = s[2], Q = new[] { A[3] * B[0] + A[0] * B[3] + A[1] * B[2] - A[2] * B[1], A[3] * B[1] - A[0] * B[2] + A[1] * B[3] + A[2] * B[0], A[3] * B[2] + A[0] * B[1] - A[1] * B[0] + A[2] * B[3], A[3] * B[3] - A[0] * B[0] - A[1] * B[1] - A[2] * B[2] } }); }
                }
            }
            // what no list file names: the entry is made from the model itself
            c.Places.AddRange(City5.Puts); var made = new HashSet<uint>(); foreach (Place p in c.Places.Concat(c.Inner)) { if (p.O != null) continue; Obj q; if (!c.Objs.TryGetValue(p.Hash, out q)) { string s, f; if (!names.TryGetValue(p.Hash, out s) || !made.Add(p.Hash)) continue; bool frag = false; if (!c.Files.TryGetValue(s + ".ydr", out f)) frag = c.Files.TryGetValue(s + ".yft", out f); if (f == null) continue; try { var r = new Rsc7(f); int o = frag ? r.P(0x30) : 0; if (o < 0) continue; q = new Obj { Name = s, Txd = c.Files.ContainsKey(s + ".ytd") ? s : "null", Draw = 100, Lo = r.Fs(o + 0x30, 3), Hi = r.Fs(o + 0x40, 3), Wdd = "null", From = "(no list)" }; } catch (Oops e) { c.Notes.Add(e.Message); continue; } c.Objs[p.Hash] = q; } p.O = q; }
            log("GTA V: " + made.Count + " kinds of things are in no list file: worked out from their models"); shared = null; log("GTA V: " + c.Lists + " object lists, " + c.Objs.Count + " objects, " + c.Layouts + " placement lists, " + c.Places.Count + " placements, " + c.Inner.Count + " inside interiors"); return c;
        }
        /// The story versions of an interior (its named sets): where each of their things stands in the list file, and the hash of the set's name.
        static Dictionary<int, uint> Sets(Rsc7 r)
        {
            var d = new Dictionary<int, uint>(); foreach (int o in r.Of(3601308153, 48)) foreach (int e in Refs(r, o + 32)) d[e] = r.U32(o + 8); return d;
        }
        /// A pointer inside a list file: block number and place in the block.
        static int At(Rsc7 r, int o) { uint v = r.U32(o); int b = (int)(v & 0xfff) - 1; return b < 0 || b >= r.U16(0x4c) ? -1 : r.P(r.P(0x30) + 16 * b + 8) + (int)((v >> 12) & 0xfffff); }
        static IEnumerable<int> Refs(Rsc7 r, int o) { int n = r.U16(o + 8), q = At(r, o); if (q >= 0) for (int i = 0; i < n; i++) { int e = At(r, q + 8 * i); if (e >= 0) yield return e; } }
        /// The things of one interior of a list file (also those of its sets); null = the file holds only this one, all are its own.
        static HashSet<int> Own(Rsc7 r, uint mlo)
        {
            var all = r.Of(Mlo, 240).ToList(); if (all.Count < 2) return null; var d = new HashSet<int>(); foreach (int o in all) if (r.U32(o + 88) == mlo) { foreach (int e in Refs(r, o + 152)) d.Add(e); int n = r.U16(o + 208), q = At(r, o + 200); if (q >= 0) for (int i = 0; i < n; i++) foreach (int e in Refs(r, q + 48 * i + 32)) d.Add(e); } return d;
        }
        /// Everything the player sees near by: the finest look, not the far copies (their own flag says which).
        public static bool Near(Place p) { return p.O != null && !p.O.Timed && (p.O.Flags & 2048) == 0 && (p.Level == 0 || p.Level == 5); }
        /// The far view (slots word "skyline 2 2"): GTA V's own coarse blocks. Level 1 = one building, 2 = a block of houses, 3 = a quarter, 4 = a district.
        public static bool Far(Place p, double[] sky) { return p.O != null && !p.O.Timed && (p.O.Flags & 2048) == 0 && p.Level >= sky[0] && p.Level <= sky[1]; }
        static readonly Dictionary<string, Rsc7> dicts = new Dictionary<string, Rsc7>();
        /// Marks of a placement the game never shows by itself: only in shadows (bit 23), only in reflections (25), only in water (27), only in mirrors (29). Kinds of things that only throw a shadow have bit 11 (2048) in the type list.
        const uint Unseen = 0x2A800000;
        public static Model4 Get(City c, Place p, Dictionary<string, Tex> pics, HashSet<string> open, SortedSet<string> missing, SortedSet<string> broken)
        {
            string f; Model4 m = null; bool frag = false; List<float> sheet; if (Sheets.TryGetValue(p.O.Name, out sheet)) { Find(c, p.O.Txd, pics, broken); return Sheet(p.O, sheet); } if (!c.Files.TryGetValue(p.O.Name + ".ydr", out f)) frag = c.Files.TryGetValue(p.O.Name + ".yft", out f); Rsc7 dict; int at; if (f == null && p.Level >= 1 && p.Level <= 4 && c.Files.TryGetValue(p.O.Wdd + ".ydd", out f)) try { if (!dicts.TryGetValue(f, out dict)) dicts[f] = dict = new Rsc7(f); at = dict.InDict(p.Hash); if (at < 0) missing.Add(p.O.Name + " in " + p.O.Wdd + ".ydd"); else m = dict.Model(false, p.O.Name, pics, at); } catch (Oops e) { broken.Add(e.Message); } else if (f == null) missing.Add(p.O.Name + ".ydr"); else try { m = new Rsc7(f).Model(frag, p.O.Name, pics); } catch (Oops e) { broken.Add(e.Message); }
            string t; foreach (string big in new[] { p.O.Name + "+hidr.ytd", p.O.Name + "+hifr.ytd", p.O.Txd + "+hidr.ytd", p.O.Txd + "+hi.ytd" }) if (open.Add(big) && c.Files.TryGetValue(big, out f)) try { new Rsc7(f).Textures(0, pics); } catch (Oops e) { broken.Add(e.Message); } t = p.O.Txd + ".ytd"; if (p.O.Txd != "null" && open.Add(t)) { if (!c.Files.TryGetValue(t, out f)) missing.Add(t); else try { new Rsc7(f).Textures(0, pics); } catch (Oops e) { broken.Add(e.Message); } } if (m != null) foreach (Part q in m.Parts) { Find(c, q.Dif, pics, broken); Twin(c, q, pics, broken); } return m;
        }
        /// A picture that is in no file of the export, but its own twin is (the same picture under a name with another ending).
        static void Twin(City c, Part q, Dictionary<string, Tex> pics, SortedSet<string> broken)
        {
            if (string.IsNullOrEmpty(q.Dif) || pics.ContainsKey(q.Dif)) return; foreach (string end in new[] { "_ng", "v" }) if (q.Dif.EndsWith(end, StringComparison.OrdinalIgnoreCase)) { string t = q.Dif.Substring(0, q.Dif.Length - end.Length); Find(c, t, pics, broken); if (pics.ContainsKey(t)) { q.Dif = t; return; } }
        }
        static Dictionary<string, string> shared;
        /// A picture that is not in the thing's own files: GTA V keeps shared ones (roads, pavements) in files that whole districts lean on. Found by name; the export's gtxd folder comes first, the sharper files before the plain ones.
        static void Find(City c, string d, Dictionary<string, Tex> pics, SortedSet<string> broken)
        {
            if (string.IsNullOrEmpty(d) || pics.ContainsKey(d)) return; if (d == "dark_glass") { var b = new byte[(256 + 64 + 16 + 4 + 1) * 8]; for (int k = 0; k < b.Length; k += 8) { b[k] = b[k + 2] = 0xA3; b[k + 1] = b[k + 3] = 0x10; } pics[d] = new Tex { Name = d, W = 64, H = 64, Levels = 5, At = 0, D = b }; return; }
            if (shared == null)
            {
                Func<string, int> rank = f => { string s = Path.GetFileName(Path.GetDirectoryName(f)).ToLowerInvariant(); return (s.Contains("gtxd") || s.Contains("global") ? 0 : 2) + (Path.GetFileNameWithoutExtension(f).Contains("+hi") ? 0 : 1); }; var l = c.Files.Values.Where(f => f.EndsWith(".ytd", StringComparison.OrdinalIgnoreCase)).OrderBy(rank).ThenBy(f => f, StringComparer.OrdinalIgnoreCase).ToList(); var found = new List<string>[l.Count]; System.Threading.Tasks.Parallel.For(0, l.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { found[i] = Rsc7.Names(l[i]); }); shared = new Dictionary<string, string>(); for (int i = 0; i < l.Count; i++) foreach (string s in found[i]) if (!shared.ContainsKey(s)) shared[s] = l[i];
            }
            string at, own = d; if (!shared.ContainsKey(d) && d.StartsWith("prop_tree_bark_02")) d = d.Replace("prop_tree_bark_02", "prop_douglas_fir_bark");     // the bark of test_tree_forest_trunk_01 is in no exported file
            if (!shared.TryGetValue(d, out at)) return; var all = new Dictionary<string, Tex>(); try { new Rsc7(at).Textures(0, all); } catch (Oops e) { broken.Add(e.Message); } Tex x; if (all.TryGetValue(d, out x)) pics[own] = x;
        }
        /// Flat pieces of our own (slots word sheet): four points a piece, in the export's numbers. Upright ones (window panes) are seen from both sides, flat ones (ground) from above.
        public static readonly Dictionary<string, List<float>> Sheets = new Dictionary<string, List<float>>();
        public static Place NewSheet(string pic, List<float> v)
        {
            if (v.Count == 0 || v.Count % 12 != 0) throw new Oops("a sheet needs four points a piece"); string n = "sheet_" + Sheets.Count; Sheets[n] = v; float[] lo = new float[3], hi = new float[3]; for (int k = 0; k < 3; k++) { var x = v.Where((_, i) => i % 3 == k).ToList(); lo[k] = x.Min(); hi[k] = x.Max(); } var mid = lo.Select((x, k) => (x + hi[k]) / 2).ToArray(); for (int i = 0; i < v.Count; i++) v[i] -= mid[i % 3];
            return new Place { Hash = City.Joaat(n), X = mid[0], Y = mid[1], Z = mid[2], Q = new float[] { 0, 0, 0, 1 }, Level = 0, Lod = -1, Area = "sheets", O = new Obj { Name = n, Txd = pic, Draw = 300, Wdd = "null", From = "sheets", Lo = lo.Select((x, k) => x - mid[k]).ToArray(), Hi = hi.Select((x, k) => x - mid[k]).ToArray() } };
        }
        static Model4 Sheet(Obj o, List<float> v)
        {
            var m = new Model4 { Name = o.Name, Lo = o.Lo, Hi = o.Hi }; var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<ushort>(); for (int i = 0; i < v.Count; i += 12)
            {
                Func<int, int, double> d = (a, k) => v[i + 3 * a + k] - v[i + k]; double[] n = { d(1, 1) * d(2, 2) - d(1, 2) * d(2, 1), d(1, 2) * d(2, 0) - d(1, 0) * d(2, 2), d(1, 0) * d(2, 1) - d(1, 1) * d(2, 0) }; double l = Math.Sqrt(n.Sum(x => x * x)); if (l < 1e-6) continue; for (int k = 0; k < 3; k++) n[k] /= l; bool up = Math.Abs(n[2]) > 0.5; double run = Math.Sqrt(d(1, 0) * d(1, 0) + d(1, 1) * d(1, 1)); foreach (int side in up ? new[] { n[2] > 0 ? 1 : -1 } : new[] { 1, -1 })
                {
                    int b = P.Count / 3; for (int a = 0; a < 4; a++) { P.AddRange(v.GetRange(i + 3 * a, 3)); for (int k = 0; k < 3; k++) N.Add((float)(n[k] * side)); if (up) { U.Add(v[i + 3 * a] / 4); U.Add(v[i + 3 * a + 1] / 4); } else { U.Add((float)(run < 1e-6 ? 0 : (d(a, 0) * d(1, 0) + d(a, 1) * d(1, 1)) / run / 3)); U.Add(-v[i + 3 * a + 2] / 3); } }
                    foreach (int q in side > 0 ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }) T.Add((ushort)(b + q));
                }
            }
            m.Parts.Add(new Part { Shader = "gta_default", Dif = o.Txd, P = P.ToArray(), N = N.ToArray(), UV = U.ToArray(), T = T.ToArray() }); return m;
        }
        /// Upright pieces of wall that the export lacks (slots word patch), in the numbers of the thing they are added to. Seen from the right-hand side of the way from the first place to the second.
        /// A second skin that lies exactly in the plane of the real wall (GTA V's glow layers) flickers: moved back behind it by so many metres, with the wall's own picture. Recipe word: behind <model> <picture> <metres> <picture instead>
        public static readonly List<string[]> Skins = new List<string[]>();
        public static void Back(Part p, string name) { foreach (string[] w in Skins) if (p.Dif != null && w[1].Equals(name, StringComparison.OrdinalIgnoreCase) && w[2].Equals(p.Dif, StringComparison.OrdinalIgnoreCase)) { float m = float.Parse(w[3], System.Globalization.CultureInfo.InvariantCulture); if (p.N != null) for (int v = 0; v < p.P.Length; v++) p.P[v] -= m * p.N[v]; p.Dif = w[4].ToLowerInvariant(); return; } }
        public class Wall { public string Name, Dif; public float[] V; }
        public static readonly List<Wall> Walls = new List<Wall>();
        /// Things no placement list has because the game's own scripts put them there (the big wheel on the pier): "put <model> x y z" in the recipe, standing straight.
        public static readonly List<Place> Puts = new List<Place>();
        public static Model4 Patched(Model4 m, string name)
        {
            foreach (Wall w in Walls.Where(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                if (m == null) throw new Oops("patch: " + name + " is not in the export"); int at = m.Parts.FindIndex(x => w.Dif.Equals(x.Dif, StringComparison.OrdinalIgnoreCase) && x.UV != null); if (at < 0) throw new Oops("patch: " + name + " has no material with the picture " + w.Dif);
                Part q = m.Parts[at]; float[] v = w.V; float dx = v[2] - v[0], dy = v[3] - v[1], l = (float)Math.Sqrt(dx * dx + dy * dy); int n = q.P.Length / 3; if (l < 0.01f || n + 4 > 65535) throw new Oops("patch: a wall of no length, or too many points in " + name);
                var r = new Part { Shader = q.Shader, Dif = q.Dif, P = q.P.Concat(new[] { v[0], v[1], v[4], v[2], v[3], v[4], v[2], v[3], v[5], v[0], v[1], v[5] }).ToArray(), UV = q.UV.Concat(new[] { v[6], v[8], v[7], v[8], v[7], v[9], v[6], v[9] }).ToArray(), T = q.T.Concat(new[] { 0, 1, 2, 2, 3, 0 }.Select(x => (ushort)(n + x))).ToArray() };
                if (q.N != null) r.N = q.N.Concat(Enumerable.Range(0, 4).SelectMany(x => new[] { dy / l, -dx / l, 0f })).ToArray(); m.Parts[at] = r;
            }
            return m;
        }
        /// A placement can be stretched: a copy of the model in its size.
        public static Model4 Stretch(Model4 m, Place p)
        {
            if (m == null || p.SXY == 1 && p.SZ == 1) return m; var s = new[] { p.SXY, p.SXY, p.SZ }; return new Model4 { Name = m.Name, Lo = m.Lo.Select((x, i) => x * s[i]).ToArray(), Hi = m.Hi.Select((x, i) => x * s[i]).ToArray(), Parts = m.Parts.Select(q => new Part { Shader = q.Shader, Dif = q.Dif, N = q.N, UV = q.UV, T = q.T, P = q.P.Select((x, i) => x * s[i % 3]).ToArray() }).ToList() };
        }
    }
}
