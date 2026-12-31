// LCK Map Maker - writes a GTA IV building as a GTA 6 static model, in the frame of one of the game's own static props.
// The packed formats follow LCK Car Maker's writer (after Vehicle Forge's compiler, zexrox, GPL-3.0; triangle groups after OpenRage, MIT). See source\shared.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LckCarMaker;

namespace LckMapMaker
{
    public class Prop6
    {
        const uint Plain = 0xbcf03fc1, Diffuse = 0xc8e8c282, Spec = 0xc6f46e79, Bump = 0x1e77bf4c, Mask = 0x2c8d7182;
        readonly byte[] D; readonly List<byte> V; readonly int Virt, R, bone = -1; readonly MemoryStream G = new MemoryStream(); readonly Action<string> log;
        readonly int like, geo, vbuf, decl; readonly int[] slotOf = new int[52]; readonly uint[] head = new uint[20]; readonly byte[] headRaw; readonly byte[] density;
        readonly SortedDictionary<uint, int> dict = new SortedDictionary<uint, int>(); readonly Dictionary<string, int> record = new Dictionary<string, int>(); readonly List<int> mats = new List<int>(); int digest = 1;

        public Prop6(byte[] donor, Action<string> l)
        {
            D = donor; log = l; R = Root(D); Virt = FindVirt(D); if (Virt < 0) throw new LckCarMaker.Oops("the stock prop is laid out in a way this program does not know"); V = new List<byte>(LckCarMaker.B.Sub(D, 0, Virt)); like = -1;
            int lv = P(R + 0x50), mo = P(P(lv)), n = B.U16(D, mo + 16), tab = P(P(R + 16) + 16);
            for (int i = 0; i < n && like < 0; i++) { int m = B.U16(D, P(mo + 32) + 2 * i), r = P(tab + 8 * m); if (B.U32(D, r) != Plain || D[r + 57] != 0) continue; like = r; geo = P(P(mo + 8) + 8 * i); density = B.Sub(D, P(P(R + 0xb0)) + 16 * i, 16); }
            if (like < 0) throw new LckCarMaker.Oops("the stock prop has no plain picture material"); vbuf = P(geo + 8); decl = P(vbuf + 64); int at = Virt + (int)(B.U64(D, vbuf + 24) - 0x60000000); headRaw = B.Sub(D, at, 128);
            for (int k = 0; k < 20; k++) head[k] = B.U32(headRaw, 4 * k); for (int c = 0; c < 52; c++) { slotOf[c] = -1; if (W(c) > 0) for (int k = 0; k < 20; k++) if (head[k] != 0 && (head[k] >> 8) * 2 == B.U32(D, decl + 4 * c)) slotOf[c] = k; }
            if (W(0) != 8 || W(4) != 4 || W(28) == 0 || D[R + 0xb8] != 3) throw new LckCarMaker.Oops("the stock prop's plain material has another point layout");
            if (W(20) > 0)
            {
                // a prop that breaks: its points hang on bones. The whole building hangs on the one that carries most of the stock prop.
                if (W(16) != 4 || W(20) != 4) throw new LckCarMaker.Oops("the stock prop's points hang on bones in another way"); int count = (int)(B.U64(D, decl + 312) >> 10), a16 = at + (int)B.U32(D, decl + 64), a20 = at + (int)B.U32(D, decl + 80); var use = new int[256];
                for (int i = 0; i < count; i++) for (int k = 0; k < 4; k++) use[D[a20 + 4 * i + k]] += D[a16 + 4 * i + k]; bone = Array.IndexOf(use, use.Max()); int sk = P(R + 24); if (sk < 0 || bone >= B.U16(D, sk + 108)) throw new LckCarMaker.Oops("the stock prop has no such bone");
                int inv = P(sk + 48) + 64 * bone; for (int k = 0; k < 12; k++) if (k % 4 != 3 && Math.Abs(BitConverter.ToSingle(D, inv + 4 * k) - (k % 5 == 0 ? 1 : 0)) > 0.001f) throw new LckCarMaker.Oops("the stock prop's main bone is turned"); log("all of it hangs on bone " + bone);
            }
        }
        int W(int c) { return D[decl + 208 + c]; }
        int P(int o) { return Ptr(D, o); }
        static int Ptr(byte[] b, int o) { if (o < 0 || o + 8 > b.Length) return -1; ulong q = B.U64(b, o) & ~7UL; return q < 0x50000000 || q - 0x50000000 >= (ulong)b.Length ? -1 : (int)(q - 0x50000000); }

        /// Where the model itself starts: at the top in a plain prop, behind a pointer in one that breaks (and in a car).
        public static int Root(byte[] b) { if (B.U64(b, 0x50) != 0) return 0; int r = Ptr(b, 24); if (r < 0 || Ptr(b, r + 0x50) < 0) throw new LckCarMaker.Oops("the stock prop is of a kind this program does not know"); return r; }
        /// The size of the first part: where every section's points and triangles show the headers their descriptions promise.
        public static int FindVirt(byte[] v)
        {
            var vb = new List<int>(); var ib = new List<int>(); int far = 0, R = Root(v); for (int l = 0; l < 4; l++) { int lv = Ptr(v, R + 0x50 + 8 * l); if (lv < 0) continue; for (int m = 0; m < B.U16(v, lv + 8); m++) { int mo = Ptr(v, Ptr(v, lv) + 8 * m); for (int i = 0; i < B.U16(v, mo + 16); i++) { int g = Ptr(v, Ptr(v, mo + 8) + 8 * i), b = Ptr(v, g + 8); vb.Add(b); ib.Add(Ptr(v, Ptr(v, g + 64))); far = Math.Max(far, Math.Max(g + 80, Math.Max(b + 80, Ptr(v, b + 64) + 320))); } } }
            if (vb.Count == 0) return -1; for (long x = (far + 15) & ~15; x < v.Length; x += 16)
            {
                bool ok = true; for (int s = 0; s < vb.Count && ok; s++)
                {
                    long a = x + (long)B.U64(v, vb[s] + 24) - 0x60000000, t = x + (long)B.U64(v, ib[s] + 24) - 0x60000000; if (a + 128 > v.Length || t + 12 > v.Length || a < x || t < x || B.U32(v, (int)t) >> 31 != 1 || B.U32(v, (int)t + 4) > 65535 || B.U32(v, (int)a + 108) > 2) { ok = false; break; }
                    int de = Ptr(v, vb[s] + 64); for (int c = 0; c < 52 && ok; c++) { if (v[de + 208 + c] == 0) continue; bool one = false; for (int k = 0; k < 20 && !one; k++) one = (B.U32(v, (int)a + 4 * k) >> 8) * 2 == B.U32(v, de + 4 * c); ok = one; }
                }
                if (ok) return (int)x;
            }
            return -1;
        }

        int Add(byte[] b) { while (V.Count % 16 != 0) V.Add(0); int a = V.Count; V.AddRange(b); return a; }
        int Clone(int o, int n) { return Add(B.Sub(D, o, n)); }
        void Link(int at, int to) { B.P64(V, at, 0x50000000UL + (uint)to); }
        uint AddG(byte[] b, int align) { while (G.Length % align != 0) G.WriteByte(0); uint a = (uint)G.Length; G.Write(b, 0, b.Length); return a; }
        void Put(int at, params float[] v) { for (int i = 0; i < v.Length; i++) B.P32(V, at + 4 * i, BitConverter.ToUInt32(BitConverter.GetBytes(v[i]), 0)); }
        void Two(int at, int v) { V[at] = (byte)v; V[at + 1] = (byte)(v >> 8); }

        // ---- pictures and materials ----
        /// The biggest picture side kept: copies that are only seen from far away need less.
        public int Largest = 1024;
        /// The solid shape a plain model takes along, its ground's surface word and record, and the finished model's box (lo x3, hi x3).
        public List<Mesh6> Shape; public uint ShapeSurface; public byte[] ShapeGround; public float[] Size;
        Pic From(Tex t)
        {
            var p = new Pic { Name = t.Name, W = t.W, H = t.H, Format = t.Dxt5 ? 77 : 71 }; int a = t.At; for (int l = 0; l < t.Levels; l++) { int z = p.LevelSize(l); p.Levels.Add(B.Sub(t.D, a, z)); a += z; }
            if (t.Name.StartsWith(Sheet4.Mark)) return p;        // a sheet of many small pictures: already in the right form
            while (Math.Max(p.W, p.H) > Largest && p.Levels.Count > 1 && Math.Min(p.W, p.H) > 8) { p.Levels.RemoveAt(0); p.W /= 2; p.H /= 2; }
            if (t.Dxt5) { byte[] x = Pics.Open(p, 0); return Pics.Pack(t.Name, x, p.W, p.H, 1024, false); }        // solid walls: what is see-through in the picture is not used
            Pic r = Pics.Ready(p, 1024, false); if (r == null) throw new LckCarMaker.Oops("the picture " + t.Name + " is of another kind"); return r;
        }
        int Texture(Pic p, bool srgb)
        {
            int f = p.Format; switch (f) { case 71: case 72: f = srgb ? 72 : 71; break; case 77: case 78: f = srgb ? 78 : 77; break; case 87: case 91: f = srgb ? 91 : 87; break; default: throw new LckCarMaker.Oops("the picture " + p.Name + " is of another kind"); }
            string key = "lckmap_" + H.Name64(p.Name + "|" + p.W + "x" + p.H + "|" + f + "|" + H.Fnv(p.Levels[0])).ToString("x16"); int at; if (record.TryGetValue(key, out at)) return at; string first = key; uint h32 = H.Joaat(key); while (dict.ContainsKey(h32)) { key += "x"; h32 = H.Joaat(key); }
            byte[] g = Pics.Tile(new Pic { W = p.W, H = p.H, Format = f, Levels = p.Levels }); uint ph = AddG(g, 4096); int n = Pic.Bytes(f);
            var b = new byte[144]; B.P64(b, 0, 6); B.P32(b, 8, h32); B.P64(b, 24, H.Name64(key)); int t = 32; B.P32(b, t + 8, (uint)(g.Length / n)); b[t + 12] = (byte)n; b[t + 14] = 8; B.P32(b, t + 16, 0x980); B.P64(b, t + 24, 0x60000000UL + ph); b[t + 56] = (byte)p.W; b[t + 57] = (byte)(p.W >> 8); b[t + 58] = (byte)p.H; b[t + 59] = (byte)(p.H >> 8); b[t + 60] = 1; b[t + 62] = 1; b[t + 63] = (byte)f; b[t + 64] = 5; b[t + 66] = (byte)p.Levels.Count; b[t + 70] = 1; b[t + 76] = 2; b[t + 96] = 0x41; b[t + 97] = 2; for (int i = 98; i < 104; i++) b[t + i] = 255;
            at = Add(b); Link(at + 16, at + 5); Link(at + 72, at + 112); Link(at + 80, at + 16); dict[h32] = at + 32; return record[first] = at + 16;
        }
        /// A slot's own record and its own copy of the name: the game turns each address once.
        void Slot(int at, int stub, int name, bool fresh) { int c = Clone(stub, 80), own = Add(fresh ? V.GetRange(name - 16, 32).ToArray() : B.Sub(D, name - 16, 32)); Link(own + 16, own + 5); Link(c + 48, own + 16); Link(at, c); }
        int Material(Tex t)
        {
            int inf = P(like + 32), blk = P(like + 8), sl = P(like + 16), slots = D[inf + 1], span = sl - blk; if (span < 0) throw new LckCarMaker.Oops("the stock prop's materials are laid out in another way");
            int r = Clone(like, 64), nb = Clone(blk, span + 8 * slots); Link(r + 8, nb); Link(r + 16, nb + span); for (int k = 0; k < D[inf]; k++) Link(nb + 8 * k, nb + P(blk + 8 * k) - blk); Link(r + 32, Clone(inf, 8 + 8 * D[inf + 4])); int found = 0;
            for (int k = 0; k < D[inf + 4]; k++)
            {
                uint key = B.U32(D, inf + 8 + 8 * k), x = B.U32(D, inf + 12 + 8 * k); if ((x & 3) != 0) continue; int n = (int)(x >> 2), stub = P(sl + 8 * n), at = nb + span + 8 * n; if (n >= slots || stub < 0) continue;
                if (key == Diffuse) { Slot(at, stub, Texture(From(t), true), true); found++; } else if (key == Spec) { Slot(at, stub, Texture(Pics.Flat("lckmap_spec", 255, 217, 0, 255, 87, 4), false), true); found++; } else if (key == Bump) { Slot(at, stub, Texture(Pics.Flat("lckmap_flat", 255, 128, 128, 255, 87, 4), false), true); found++; }
                else if (key == Mask) B.P64(V, at, 0);                          // the wall's own dirt: stock signs of this material have none
                else Slot(at, stub, P(stub + 48), false);
            }
            if (found != 3) throw new LckCarMaker.Oops("the stock prop's plain material has other picture slots"); mats.Add(r); return mats.Count - 1;
        }

        // ---- geometry ----
        class Sec { public int Geo, Mat, Points, Tris; public float[] Box; }
        static int Q10(float v) { return Math.Max(0, Math.Min(1023, (int)Math.Round((v + 1) * 511.5))); }
        static uint NormalWord(float x, float y, float z) { float s = Math.Abs(x) + Math.Abs(y) + Math.Abs(z); if (!(s > 1e-6f)) { x = y = 0; z = s = 1; } x /= s; y /= s; if (z < 0) { float a = (1 - Math.Abs(y)) * (x < 0 ? -1 : 1), b = (1 - Math.Abs(x)) * (y < 0 ? -1 : 1); x = a; y = b; } return 0x80000000u | (uint)Q10(y) << 10 | (uint)Q10(x); }
        static byte[] Positions(float[] P, out byte[] rec, out float[] box)
        {
            box = new[] { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; for (int i = 0; i < P.Length; i++) { int a = i % 3; if (P[i] < box[a]) box[a] = P[i]; if (P[i] > box[a + 3]) box[a + 3] = P[i]; } float[] ex = { box[3] - box[0], box[4] - box[1], box[5] - box[2] }; int ax = ex[0] <= ex[1] && ex[0] <= ex[2] ? 0 : ex[1] <= ex[2] ? 1 : 2; int[] or = new[] { new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 0, 1, 2 } }[ax], mx = { 0xffffff, 0xffffff, 0xffff }; var st = new float[3]; rec = new byte[32];
            for (int k = 0; k < 3; k++) { st[k] = Math.Max(ex[or[k]], 1e-12f) * (float)(1.0 / mx[k]); Buffer.BlockCopy(BitConverter.GetBytes(box[or[k]]), 0, rec, 4 * k, 4); Buffer.BlockCopy(BitConverter.GetBytes(st[k]), 0, rec, 16 + 4 * k, 4); } B.P32(rec, 12, (uint)ax); B.P32(rec, 28, 0x40800000);
            var o = new byte[P.Length / 3 * 8]; for (int i = 0; i < P.Length / 3; i++) { var v = new uint[3]; for (int k = 0; k < 3; k++) v[k] = (uint)Math.Min(mx[k], Math.Max(0, Math.Floor(((double)P[3 * i + or[k]] - box[or[k]]) / st[k] + 0.5))); B.P32(o, 8 * i, v[0] << 8 | v[1] & 255); B.P32(o, 8 * i + 4, v[2] << 16 | v[1] >> 8); } return o;
        }
        Sec Section(int mat, float[] pt, float[] N, float[] U, int[] T, int g)
        {
            int n = pt.Length / 3; if (n > 65000) throw new LckCarMaker.Oops("a part of the building is too fine for one piece"); var ch = new byte[52][]; byte[] rec; float[] box; ch[0] = Positions(pt, out rec, out box); ch[4] = new byte[4 * n]; for (int i = 0; i < n; i++) B.P32(ch[4], 4 * i, NormalWord(N[3 * i], N[3 * i + 1], N[3 * i + 2])); if (W(24) == 4) ch[24] = Enumerable.Repeat((byte)255, 4 * n).ToArray(); if (bone >= 0) { ch[16] = new byte[4 * n]; ch[20] = new byte[4 * n]; for (int i = 0; i < n; i++) { ch[16][4 * i] = 255; ch[20][4 * i] = (byte)bone; } }
            bool wide = U.Any(x => Math.Abs(x) >= 3.99f) || W(28) == 8; ch[28] = new byte[(wide ? 8 : 4) * n]; if (wide) Buffer.BlockCopy(U, 0, ch[28], 0, 8 * n); else for (int i = 0; i < 2 * n; i++) { int v = (int)Math.Round(U[i] * 8192); ch[28][2 * i] = (byte)v; ch[28][2 * i + 1] = (byte)(v >> 8); }
            for (int c = 0; c < 52; c++) if (W(c) > 0 && ch[c] == null) throw new LckCarMaker.Oops("the stock prop's points carry something this program does not know (" + c + ")");
            var m = new MemoryStream(); byte[] h = (byte[])headRaw.Clone(); Buffer.BlockCopy(rec, 0, h, 96, 32); m.Write(h, 0, 128); int de = Clone(decl, 320), stride = 0; var words = new Dictionary<int, uint>();
            for (int c = 0; c < 52; c++) { if (ch[c] == null) continue; stride += ch[c].Length / n; while (m.Length % 4 != 0) m.WriteByte(0); uint at = (uint)m.Length; m.Write(ch[c], 0, ch[c].Length); uint f = head[slotOf[c]] & 255; if (c == 28 && wide) { f = 0x42; V[de + 208 + c] = 8; V[de + 260 + c] = 16; } B.P32(V, de + 4 * c, at); words[slotOf[c]] = at / 2 << 8 | f; }
            byte[] vb = m.ToArray(); foreach (var x in words) B.P32(vb, 4 * x.Key, x.Value); B.P64(V, de + 312, (ulong)n << 10 | (uint)(stride << 2) | B.U64(D, decl + 312) & 3);
            byte[] ib = Groups(pt, T); int nv = g + 80, oh = P(geo + 64), nh = Clone(oh, 16), ni = Buf(P(oh), ib, Add(new byte[80])); for (int i = 0; i < 80; i++) V[g + i] = D[geo + i]; Buf(vbuf, vb, nv); Link(nv + 64, de); Link(g + 8, nv); Link(g + 64, nh); Link(nh, ni); Two(nh + 8, B.U16(ib, 0)); Two(nh + 10, (int)B.U32(ib, 4)); B.P32(V, nh + 12, B.U32(ib, 8) << 8 | B.U32(D, oh + 12) & 255);
            B.P64(V, g + 48, (H.Fnv(vb) ^ (ulong)digest++ * 0x9e3779b97f4a7c15UL) & ~0x1ffUL); return new Sec { Geo = g, Mat = mat, Points = n, Tris = T.Length / 3, Box = box };
        }
        int Buf(int from, byte[] data, int b) { for (int i = 0; i < 80; i++) V[b + i] = D[from + i]; int x = P(from + 40); if (x >= 0) Link(b + 40, Clone(x, 32)); B.P32(V, b + 8, (uint)(data.Length / 4)); B.P64(V, b + 24, 0x60000000UL + AddG(data, 16)); return b; }
        /// Triangles in groups of at most 128 with at most 128 points.
        static byte[] Groups(float[] P, int[] T)
        {
            var gs = new List<byte[]>(); var words = new MemoryStream(); var ids = new MemoryStream(); var map = new Dictionary<int, int>(); var order = new List<int>(); var tri = new List<int>(); int nw = 0, ne = 0; Action end = () =>
            {
                if (tri.Count == 0) return; float[] b = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (int i in order) for (int k = 0; k < 3; k++) { b[k] = Math.Min(b[k], P[3 * i + k]); b[k + 3] = Math.Max(b[k + 3], P[3 * i + k]); } double step = 0; var f = new int[3]; int ex = 0; for (; ex < 16; ex++) { step = Math.Pow(2, ex - 4); bool ok = true; for (int k = 0; k < 3; k++) { f[k] = 2048 + (int)Math.Floor((b[k] + b[k + 3]) / 2.0 / step); ok &= f[k] >= 0 && f[k] < 4096; } if (ok) break; }
                if (ex == 16) throw new LckCarMaker.Oops("the building is far too big"); double r = 0; foreach (int i in order) { double x = P[3 * i] - (f[0] - 2048) * step, y = P[3 * i + 1] - (f[1] - 2048) * step, z = P[3 * i + 2] - (f[2] - 2048) * step; r = Math.Max(r, Math.Sqrt(x * x + y * y + z * z)); } var h = new byte[16]; B.P32(h, 0, (uint)(order.Count - 1) | (uint)(tri.Count / 3 - 1) << 7 | (uint)HalfUp(r) << 16); h[4] = (byte)ne; h[5] = (byte)(ne >> 8); h[6] = (byte)nw; h[7] = (byte)(nw >> 8); B.P32(h, 8, (uint)f[0] | (uint)f[1] << 12 | (uint)ex << 28); B.P32(h, 12, (uint)f[2]);
                for (int i = 0; i < tri.Count; i += 3) words.Write(BitConverter.GetBytes((uint)gs.Count << 21 | (uint)tri[i + 2] << 14 | (uint)tri[i + 1] << 7 | (uint)tri[i]), 0, 4); foreach (int i in order) { ids.WriteByte((byte)i); ids.WriteByte((byte)(i >> 8)); } nw += tri.Count / 3; ne += order.Count; gs.Add(h); map.Clear(); order.Clear(); tri.Clear();
            };
            for (int i = 0; i < T.Length; i += 3) { int add = 0; for (int k = 0; k < 3; k++) if (!map.ContainsKey(T[i + k])) add++; if (tri.Count == 384 || order.Count + add > 128) end(); for (int k = 0; k < 3; k++) { int m; if (!map.TryGetValue(T[i + k], out m)) { m = order.Count; map[T[i + k]] = m; order.Add(T[i + k]); } tri.Add(m); } } end();
            if (ne > 65535 || gs.Count > 2048 || T.Length / 3 > 65535) throw new LckCarMaker.Oops("a part of the building is too fine for the game"); var o = new MemoryStream(); o.Write(BitConverter.GetBytes(0x80000000u | (uint)gs.Count), 0, 4); o.Write(BitConverter.GetBytes(T.Length / 3), 0, 4); o.Write(BitConverter.GetBytes(ne), 0, 4); foreach (var g in gs) o.Write(g, 0, 16); words.WriteTo(o); ids.WriteTo(o); while (o.Length % 16 != 0) o.WriteByte(0); return o.ToArray();
        }
        static int HalfUp(double r) { if (r <= 0) return 0; int e = Math.Max(-14, (int)Math.Floor(Math.Log(r, 2))), m = (int)Math.Ceiling((r / Math.Pow(2, e) - 1) * 1024); if (m >= 1024) { m = 0; e++; } return (e + 15) << 10 | Math.Max(0, m); }

        // ---- the whole job ----
        /// `move`: what is added to every point, so the building stands on the prop's own spot.
        public Model Make(Model4 m, Dictionary<string, Tex> pics, float[] move, bool mesh)
        {
            // All materials come first and the part records then lie in one block, 160 bytes apart, as in the game's own files.
            // The game leaves out every part that does not keep the first one's 32-byte step: with materials in between, every second wall was missing.
            var secs = new List<Sec>(); var groups = m.Parts.Where(p => p.T.Length > 0).GroupBy(p => p.Dif).SelectMany(Split).ToList(); var matOf = new List<int>(); var made = new Dictionary<string, int>(); foreach (var g in groups) { Tex t; string dif = g[0].Dif; if (dif == null || !pics.TryGetValue(dif, out t)) throw new LckCarMaker.Oops("the picture " + (dif ?? "(none)") + " is not in the export"); int had; if (!made.TryGetValue(dif, out had)) made[dif] = had = Material(t); matOf.Add(had); }
            var sp = new List<float>(); var sn = new List<float>(); var si = new List<int>(); while (V.Count % 32 != 0) V.Add(0); int block = Add(new byte[160 * groups.Count]); foreach (var g in groups)
            {
                int mat = matOf[secs.Count]; var pt = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<int>();
                foreach (Part p in g) { int from = pt.Count / 3, n = p.P.Length / 3; if (p.UV == null) throw new LckCarMaker.Oops("a part of the building has no picture places"); for (int i = 0; i < 3 * n; i++) { pt.Add(p.P[i] + move[i % 3]); N.Add(p.N == null ? (i % 3 == 2 ? 1 : 0) : p.N[i]); } foreach (float f in p.UV) { if (float.IsNaN(f) || Math.Abs(f) > 4096) throw new LckCarMaker.Oops("a part of the building has broken picture places"); U.Add(f); } for (int i = 0; i < p.T.Length; i += 3) if (p.T[i] != p.T[i + 1] && p.T[i + 1] != p.T[i + 2] && p.T[i] != p.T[i + 2]) for (int k = 0; k < 3; k++) T.Add(from + p.T[i + k]); }
                int sf = sp.Count / 3; sp.AddRange(pt); sn.AddRange(N); foreach (int x in T) si.Add(sf + x); secs.Add(Section(mat, pt.ToArray(), N.ToArray(), U.ToArray(), T.ToArray(), block + 160 * secs.Count));
            }
            if (secs.Count == 0) throw new LckCarMaker.Oops("the building is empty"); int c = secs.Count, mo = Clone(P(P(P(R + 0x50))), 64); var a = new List<byte>();
            foreach (Sec s in secs) a.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)s.Geo)); Link(mo + 8, Add(a.ToArray())); a.Clear(); foreach (Sec s in secs) a.AddRange(BitConverter.GetBytes((ushort)s.Mat)); Link(mo + 32, Add(a.ToArray())); a.Clear(); float[] w = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (Sec s in secs) for (int k = 0; k < 3; k++) { w[k] = Math.Min(w[k], s.Box[k]); w[k + 3] = Math.Max(w[k + 3], s.Box[k + 3]); } Eight(a, w); foreach (Sec s in secs) Eight(a, s.Box); Link(mo + 24, Add(a.ToArray()));
            foreach (int at in new[] { 16, 18, 54 }) Two(mo + at, c); if (bone < 0) { Two(mo + 22, c); V[mo + 53] = (byte)(2 * c); } else if (B.U64(D, P(P(P(R + 0x50))) + 40) != 0) throw new LckCarMaker.Oops("the stock prop keeps a list of bones this program does not know"); int one = Add(BitConverter.GetBytes(0x50000000UL + (uint)mo)); var lv = new byte[16]; B.P64(lv, 0, 0x50000000UL + (uint)one); lv[8] = lv[10] = 1;
            // one level of detail, seen from any distance; only solid surfaces
            Link(R + 0x50, Add(lv)); for (int l = 1; l < 4; l++) B.P64(V, R + 0x50 + 8 * l, 0); Put(R + 0x70, 9998, 9998, 9998, 9998); B.P32(V, R + 0x80, 0xff01); for (int l = 1; l < 4; l++) B.P32(V, R + 0x80 + 4 * l, 0);
            // materials: only the new ones, no palette, as on the game's own signs
            int gr = P(R + 16); a.Clear(); foreach (int r in mats) a.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)r)); Link(gr + 16, Add(a.ToArray())); Two(gr + 24, mats.Count); Two(gr + 26, mats.Count); B.P64(V, gr + 48, 0); int di = P(gr + 8); if (di >= 0 && B.U16(D, di + 56) > 0) throw new LckCarMaker.Oops("the stock prop has pictures of its own inside");
            var hs = new List<byte>(); var ts = new List<byte>(); foreach (var x in dict) { hs.AddRange(BitConverter.GetBytes(x.Key)); ts.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)x.Value)); } int nd = Add(new byte[64]); V[nd + 24] = 1; Link(nd + 32, Add(hs.ToArray())); Link(nd + 48, Add(ts.ToArray())); foreach (int at in new[] { 40, 42, 56, 58 }) Two(nd + at, dict.Count); Link(gr + 8, nd);
            float[] mid = { (w[0] + w[3]) / 2, (w[1] + w[4]) / 2, (w[2] + w[5]) / 2 }; float ra = (float)Math.Sqrt((w[3] - mid[0]) * (w[3] - mid[0]) + (w[4] - mid[1]) * (w[4] - mid[1]) + (w[5] - mid[2]) * (w[5] - mid[2])); if (R > 0) { for (int k = 0; k < 16; k++) if (D[0x80 + k] != D[R + 0x20 + k]) throw new LckCarMaker.Oops("the stock prop's outer size is kept in another way"); Put(0x80, mid[0], mid[1], mid[2], ra); } Put(R + 0x20, mid[0], mid[1], mid[2], ra); Put(R + 0x30, w[0], w[1], w[2]); Put(R + 0x40, w[3], w[4], w[5]);
            Size = w; if (Shape != null) { if (R != 0 || B.U64(D, 0xc8) != 0) throw new LckCarMaker.Oops("the stock model has a solid shape already"); Link(0xc8, MapSlot.Body(V, Shape, ShapeSurface, ShapeGround)); } else if (R > 0) Solids(sp, sn, si, mesh); else log("not solid: only a stock prop that breaks has room for that");
            // what is on screen how big
            int st = P(R + 0xb0); var r0 = new List<byte>(); var r4 = new List<byte>(); foreach (Sec s in secs) { r0.AddRange(density); Eight(r4, s.Box); foreach (float f in new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0 }) r4.AddRange(BitConverter.GetBytes(f)); } Func<IEnumerable<int>, byte[]> pack = x => x.SelectMany(v => BitConverter.GetBytes((ushort)v)).ToArray();
            Row(st, 0, r0.ToArray(), 4 * c); Row(st, 1, pack(new[] { 0, 1 }), 1); Row(st, 2, pack(new[] { 0, c }), 1); Row(st, 3, pack(Enumerable.Range(0, c).SelectMany(i => new[] { i, i + 1 })), c); Row(st, 4, r4.ToArray(), c);
            // nothing uses the old graphics data any more
            // (only the addresses that are known to be graphics: a hash can look just like one)
            var known = new HashSet<int>(); for (int l = 0; l < 4; l++) { int x = P(R + 0x50 + 8 * l); if (x < 0) continue; for (int k = 0; k < B.U16(D, x + 8); k++) { int y = P(P(x) + 8 * k); for (int i = 0; i < B.U16(D, y + 16); i++) { int ge = P(P(y + 8) + 8 * i); known.Add(P(ge + 8) + 24); known.Add(P(P(ge + 64)) + 24); } } } int pal = P(gr + 48); if (pal >= 0 && P(pal) >= 0) known.Add(P(pal) + 24);
            for (int o = 0; o + 8 <= Virt; o += 8) { ulong q = B.U64(D, o); if (q < 0x60000000 || q >= 0x60000000UL + (ulong)(D.Length - Virt)) continue; if (known.Contains(o)) B.P64(V, o, 0x60000000); else if (q % 16 == 0) throw new LckCarMaker.Oops("the stock prop keeps graphics this program does not know (" + o.ToString("x") + ")"); }
            while (V.Count % 65536 != 0) V.Add(0); while (G.Length % 65536 != 0) G.WriteByte(0); int map = P(8); V[map + 8] = 1; V[map + 9] = 1; byte[] gb = G.ToArray(), all = new byte[V.Count + gb.Length]; V.CopyTo(all); Buffer.BlockCopy(gb, 0, all, V.Count, gb.Length);
            log(m.Name + ": " + secs.Sum(s => s.Points) + " points, " + secs.Sum(s => s.Tris) + " triangles, " + c + " parts, " + dict.Count + " pictures, " + (all.Length / 1048576.0).ToString("0.00") + " MB, size " + string.Join(" x ", Enumerable.Range(0, 3).Select(k => (w[k + 3] - w[k]).ToString("0.0")).ToArray()) + " m"); var r1 = new Model { Bytes = all, Virt = V.Count }; Loads(r1); return r1;
        }
        /// One picture's parts, in lots the game's part format can hold.
        static IEnumerable<List<Part>> Split(IEnumerable<Part> g) { var l = new List<Part>(); int n = 0; Func<Part, bool> big = q => q.UV != null && q.UV.Any(u => Math.Abs(u) >= 3.99f); foreach (Part p in g) { if (l.Count > 0 && (n + p.P.Length / 3 > 30000 || big(p) != big(l[0]))) { yield return l; l = new List<Part>(); n = 0; } l.Add(p); n += p.P.Length / 3; } if (l.Count > 0) yield return l; }
        /// A building: boxes. A block: meshes for all of it, and the big walls also as boxes wholly behind the surface, should the game not take the meshes.
        void Solids(List<float> sp, List<float> sn, List<int> si, bool mesh)
        {
            var ms = mesh ? Mesh6.Cut(sp, si) : new List<Mesh6>(); int room = Solid6.Room(D) - ms.Count; var bx = mesh ? Solid6.Behind(sp, si, Solid6.Walls(sp, sn, si, 400, s => { }), Math.Max(0, room)) : Solid6.Walls(sp, sn, si, room, log); Solid6.Write(V, D, bx, ms, bone, log);
        }
        void Row(int st, int i, byte[] b, int n) { int f = st + 16 * i; Link(f, Add(b)); Two(f + 8, n); Two(f + 10, n); B.P32(V, f + 12, 0); }
        static void Eight(List<byte> a, float[] b) { foreach (float f in new[] { b[0], b[1], b[2], 0, b[3], b[4], b[5], 0 }) a.AddRange(BitConverter.GetBytes(f)); }

        /// Follows the finished model the way the game does: every address must be inside, and every record turned only once.
        public static void Loads(Model m)
        {
            byte[] b = m.Bytes; int v = m.Virt, R = Root(b); var done = new HashSet<int>(); Func<int, int> to = o => { ulong q = B.U64(b, o) & ~7UL; if (q == 0) return -1; if (q < 0x50000000 || q - 0x50000000 >= (ulong)v) throw new LckCarMaker.Oops("the finished model has a bad address in it (" + o.ToString("x") + ")"); return (int)(q - 0x50000000); }; Func<int, int> turn = o => { int q = to(o); if (q >= 0 && !done.Add(o)) throw new LckCarMaker.Oops("the finished model uses one record twice (" + o.ToString("x") + ")"); return q; };
            int pages = to(8); if (v % 65536 != 0 || (b.Length - v) % 65536 != 0 || b[pages + 8] != 1 || b[pages + 9] != 1) throw new LckCarMaker.Oops("the finished model is not in whole blocks");
            int g = to(R + 16), td = to(g + 8), ts = to(td + 48); uint last = 0; for (int i = 0; i < B.U16(b, td + 56); i++) { uint h = B.U32(b, to(td + 32) + 4 * i); if (i > 0 && h <= last) throw new LckCarMaker.Oops("the pictures are not in order"); last = h; int t = turn(ts + 8 * i); long p = (long)B.U64(b, t + 24) - 0x60000000; if (p < 0 || p + (long)B.U32(b, t + 8) * b[t + 12] > b.Length - v) throw new LckCarMaker.Oops("a picture is outside the model"); for (int q = turn(t + 48); q >= 0; q = turn(q)) { } }
            int ms = to(g + 16), n = B.U16(b, g + 24); for (int i = 0; i < n; i++) { int r = turn(ms + 8 * i), sl = turn(r + 16), inf = turn(r + 32); turn(r + 8); for (int k = 0; k < b[inf + 1]; k++) { int t = turn(sl + 8 * k); if (t < 0) continue; for (int q = turn(t + 48); q >= 0; q = turn(q)) { } } }
            int mo = turn(turn(turn(R + 0x50))), first = to(to(mo + 8)); for (int i = 0; i < B.U16(b, mo + 16); i++) { int ge = to(to(mo + 8) + 8 * i); if ((ge - first) % 32 != 0 || (to(ge + 8) - to(first + 8)) % 32 != 0 || (b[ge + 48]) != 0) throw new LckCarMaker.Oops("the parts are not in step: the game would leave some of them out"); } for (int i = 0; i < B.U16(b, mo + 16); i++) { int ge = turn(to(mo + 8) + 8 * i); if (B.U16(b, to(mo + 32) + 2 * i) >= n) throw new LckCarMaker.Oops("a part has no material"); foreach (int bf in new[] { turn(ge + 8), turn(turn(ge + 64)) }) { long p = (long)B.U64(b, bf + 24) - 0x60000000; if (p < 0 || p + 4L * B.U32(b, bf + 8) > b.Length - v) throw new LckCarMaker.Oops("a part is outside the model"); } }
        }
    }
}
