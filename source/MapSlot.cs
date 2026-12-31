// LCK Map Maker - puts a GTA IV block into one of the game's own streamed maps: the looks in the place of a stock map model, the solid ground added to a stock map collision file.
// A map collision file (.#bn) is a set of type 5 meshes standing at their real place in the world. The game's files are only read.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LckCarMaker;

namespace LckMapMaker
{
    public static class MapSlot
    {
        // Freedom City (the zombie mini game's island, one button in the menu). The slot is its overhead street cables; the collision file covers the streets below the block.
        // The block floats just above the zombie city (its highest thing there ends at 171.5), on the middle of the cables' own box, so that the game does not hide it.
        public const string Pack = "pack/shared_minigame000/shared_minigame000.rpf", Arc = "fbd1fe32ad3be835", LookSlot = "769df7a089ba4952", LookFrame = "597ca04091028602", SolidSlot = "a15fd3042beb6904";
        static readonly double[] Stands = { 2223.375, -6486.8926, 157.74527 }, Spot = { 2222, -6506, 171.7 };

        public static byte[] Get(string tool, string gta6, string name) { return Get(tool, gta6, name, Pack, Arc); }
        public static byte[] Get(string tool, string gta6, string name, string pack, string arc)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "lckmap_" + Guid.NewGuid().ToString("N") + ".bin"), said; try { int code = Maker.Run(tool, "--get " + Maker.Q(gta6) + " " + pack + " " + arc + " " + name + " " + Maker.Q(tmp), 120000, out said); if (code != 0 || !File.Exists(tmp)) throw new Oops("could not read " + name + " from the game: " + said.Trim()); return File.ReadAllBytes(tmp); } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        static int Ptr(IList<byte> b, int o) { ulong q = 0; for (int i = 7; i >= 0; i--) q = q << 8 | b[o + i]; q &= ~7UL; return q < 0x50000000 || q - 0x50000000 >= (ulong)b.Count ? -1 : (int)(q - 0x50000000); }
        static float Fl(byte[] b, int o) { return BitConverter.ToSingle(b, o); }
        static void Put(List<byte> b, int at, params double[] v) { for (int i = 0; i < v.Length; i++) { byte[] x = BitConverter.GetBytes((float)v[i]); for (int k = 0; k < 4; k++) b[at + 4 * i + k] = x[k]; } }
        static void S(IList<byte> b, int at, int v) { b[at] = (byte)v; b[at + 1] = (byte)(v >> 8); }
        static int Add(List<byte> o, byte[] b) { while (o.Count % 16 != 0) o.Add(0); int a = o.Count; o.AddRange(b); return a; }
        static void Link(List<byte> o, int at, int to) { byte[] b = BitConverter.GetBytes(0x50000000UL + (uint)to); for (int i = 0; i < 8; i++) o[at + i] = b[i]; }

        /// The settings of plain hard ground (the 16 flag bytes, the surface word), as in the stock files that have some.
        static readonly byte[] HardFlags = { 0x3e, 0, 0, 0, 0, 0, 0, 0, 0x40, 0x3e, 0xf3, 0x07, 0x20, 0, 0, 0 };
        public static bool Hard(byte[] D, out uint surface, out byte[] place) { surface = 0; place = null; int kids = Ptr(D, 0x70), xf = Ptr(D, 0x78), fl = Ptr(D, 0x88), n = D[0x98] | D[0x99] << 8, hard = -1; for (int i = 0; i < n; i++) if (BitConverter.ToUInt32(D, fl + 16 * i) == 0x3e) hard = i; if (hard < 0) return false; surface = BitConverter.ToUInt32(D, Ptr(D, Ptr(D, kids + 8 * hard) + 0xf0)); place = B.Sub(D, xf + 64 * hard, 64); return true; }
        /// Whether a stock collision file has a plain, unturned ground whose settings can be used, and the layout this program knows.
        public static bool HasGround(byte[] D) { uint s; byte[] p; try { return Hard(D, out s, out p); } catch (Oops) { return false; } catch (ArgumentException) { return false; } catch (IndexOutOfRangeException) { return false; } }

        /// The stock file's pieces, and the new meshes behind them. Of a piece that reaches over `top` only the triangles wholly below it are kept, as plain ground.
        /// A `top` of -1e9 leaves nothing of the stock file.
        /// `ground`: the surface word and placement record of plain ground, for files that have none of their own.
        public static byte[] Solid(byte[] D, List<Mesh6> ms, double top, uint groundSurface, byte[] groundPlace, Action<string> log)
        {
            var o = new List<byte>(D); int n = D[0x98] | D[0x99] << 8, kids = Ptr(D, 0x70), xf = Ptr(D, 0x78), fl = Ptr(D, 0x88); if (D[16] != 6 || n != (D[0x9a] | D[0x9b] << 8) || kids < 0 || xf < 0 || fl < 0 || xf != Ptr(D, 0x80)) throw new Oops("the stock collision file is laid out in a way this program does not know");
            uint surface; byte[] pl; if (!Hard(D, out surface, out pl)) { surface = groundSurface; pl = groundPlace; } if (pl == null) throw new Oops("no plain ground to copy"); for (int k = 0; k < 15; k++) if (k % 4 != 3 && Math.Abs(Fl(pl, 4 * k) - (k % 5 == 0 ? 1 : 0)) > 1e-6) throw new Oops("the stock ground is turned or moved");
            var kid = new List<byte>(); var place = new List<byte>(); var flag = new List<byte>(); int kept = 0, cut = 0, gone = 0, rest = 0; var add = new List<Mesh6>(); for (int i = 0; i < n; i++)
            {
                if (top < -1e8) { cut++; continue; } int a0 = Ptr(D, kids + 8 * i); if (Fl(D, a0 + 40) <= top) { kid.AddRange(B.Sub(D, kids + 8 * i, 8)); place.AddRange(B.Sub(D, xf + 64 * i, 64)); flag.AddRange(B.Sub(D, fl + 16 * i, 16)); kept++; continue; }
                if (D[a0 + 16] != 5) throw new Oops("a stock piece that has to be cut is no mesh"); for (int k = 0; k < 15; k++) if (k % 4 != 3 && Math.Abs(Fl(D, xf + 64 * i + 4 * k) - (k % 5 == 0 ? 1 : 0)) > 1e-6) throw new Oops("a stock piece that has to be cut is turned or moved");
                cut++; int nv = BitConverter.ToInt32(D, a0 + 0xd0), nt = BitConverter.ToInt32(D, a0 + 0xd4), pv = Ptr(D, a0 + 0xb0), pt = Ptr(D, a0 + 0x88); var P = new List<float>(); var T = new List<int>(); double[] md = { Fl(D, a0 + 0xa0), Fl(D, a0 + 0xa4), Fl(D, a0 + 0xa8) };
                for (int v = 0; v < nv; v++) for (int k = 0; k < 3; k++) P.Add(BitConverter.ToInt16(D, pv + 6 * v + 2 * k) * Fl(D, a0 + 0x90 + 4 * k)); for (int t = 0; t < nt; t++) { var c = new int[3]; bool low = D[pt + 16 * t + 3] == 0; for (int k = 0; k < 3; k++) { c[k] = BitConverter.ToUInt16(D, pt + 16 * t + 4 + 2 * k); low &= c[k] < nv && P[3 * c[k] + 2] + md[2] <= top; } if (low) { T.AddRange(c); rest++; } else gone++; }
                if (T.Count > 0) foreach (Mesh6 m in Mesh6.Cut(P, T)) { for (int k = 0; k < 3; k++) m.Mid[k] += md[k]; add.Add(m); }
            }
            add.AddRange(ms); int all = kept + add.Count; if (all == 0) throw new Oops("nothing is left of the collision file"); foreach (Mesh6 m in add) { int at = m.Write(o, surface, m.Mid); kid.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)at)); place.AddRange(pl); flag.AddRange(HardFlags); }
            Frame(o, 0, all, kid, place, flag);
            while (o.Count % 65536 != 0) o.Add(0); int pg = Ptr(o, 8); o[pg + 8] = 1; o[pg + 9] = 0; log("solid ground: " + kept + " stock pieces kept, " + cut + " cut at " + top.ToString("0.0") + " (" + gone + " triangles gone, " + rest + " kept), " + ms.Count + " meshes with " + ms.Sum(m => m.Tris) + " triangles added, " + (o.Count / 1048576.0).ToString("0.00") + " MB"); return o.ToArray();
        }
        /// The solid shape of a model of our own, in the model's own frame: a plain list of meshes with a search tree, as in the stock props that have one (their record is the same as a collision file's, without the file's page list). Gives back where it stands.
        public static int Body(List<byte> o, List<Mesh6> ms, uint surface, byte[] ground)
        {
            if (ms.Count == 0 || ms.Count > 32000) throw new Oops("a model cannot carry " + ms.Count + " solid pieces"); int at = Add(o, new byte[0xb0]); o[at + 0x10] = 6; o[at + 0x11] = 1; Buffer4(o, at + 0x2c, 0x3ba3d70a); o[at + 0x3c] = 1; Put(o, at + 0x60, 1, 1, 1, ms.Count); o[at + 0x9c] = 5; var kid = new List<byte>(); var place = new List<byte>(); var flag = new List<byte>();
            foreach (Mesh6 m in ms) { kid.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)m.Write(o, surface, m.Mid, false))); place.AddRange(ground); flag.AddRange(HardFlags); } Frame(o, at, ms.Count, kid, place, flag); return at;
        }
        static void Frame(List<byte> o, int s0, int all, List<byte> kid, List<byte> place, List<byte> flag)
        {
            int a = Add(o, kid.ToArray()); Link(o, s0 + 0x70, a); a = Add(o, place.ToArray()); Link(o, s0 + 0x78, a); Link(o, s0 + 0x80, a); a = Add(o, flag.ToArray()); Link(o, s0 + 0x88, a); S(o, s0 + 0x98, all); S(o, s0 + 0x9a, all);
            // the box round everything, and the search tree over all pieces
            byte[] R = o.ToArray(); var w = new double[all][]; for (int i = 0; i < all; i++) { int k = Ptr(R, Ptr(R, s0 + 0x70) + 8 * i); w[i] = new double[6]; for (int j = 0; j < 3; j++) { w[i][j] = Fl(R, k + 48 + 4 * j); w[i][j + 3] = Fl(R, k + 32 + 4 * j); } }
            double[] lo = Enumerable.Range(0, 3).Select(j => w.Min(x => x[j]) - 0.005).ToArray(), hi = Enumerable.Range(0, 3).Select(j => w.Max(x => x[j + 3]) + 0.005).ToArray(), mid = Enumerable.Range(0, 3).Select(j => (lo[j] + hi[j]) / 2).ToArray(), step = Enumerable.Range(0, 3).Select(j => (hi[j] - lo[j]) / 2 / 32766).ToArray();
            Put(o, s0 + 0x14, Math.Sqrt(Enumerable.Range(0, 3).Sum(j => (hi[j] - mid[j]) * (hi[j] - mid[j]))) + 0.01); Put(o, s0 + 0x20, hi); Put(o, s0 + 0x30, lo); Put(o, s0 + 0x40, mid);
            var tr = new List<byte>(new byte[0x70]); Put(tr, 0, lo); tr[0x0c] = 1; Put(tr, 0x10, hi); Buffer4(tr, 0x1c, 0x3ba3d70a); Put(tr, 0x20, mid); Buffer4(tr, 0x2c, 0x3b23d70a); Put(tr, 0x30, 1 / step[0], 1 / step[1], 1 / step[2]); Buffer4(tr, 0x3c, 0x4b47fe70); Put(tr, 0x40, step); Buffer4(tr, 0x4c, 0x33a3d852); S(tr, 0x58, 2 * all - 1); S(tr, 0x5c, 2 * all + 1);
            var nodes = new List<byte[]>(); Node(nodes, w, mid, step, Enumerable.Range(0, all).ToList()); if (nodes.Count != 2 * all - 1) throw new Oops("the search tree came out wrong"); nodes.Add(new byte[16]); nodes.Add(new byte[16]); int th = Add(o, tr.ToArray()); Link(o, th + 0x50, Add(o, nodes.SelectMany(x => x).ToArray())); Link(o, s0 + 0xa0, th);
        }
        static void Buffer4(List<byte> b, int at, uint v) { byte[] x = BitConverter.GetBytes(v); for (int k = 0; k < 4; k++) b[at + k] = x[k]; }
        static void Node(List<byte[]> o, double[][] w, double[] mid, double[] step, List<int> l)
        {
            int at = o.Count; var me = new byte[16]; o.Add(me); for (int j = 0; j < 3; j++) { S(me, 2 * j, (int)Math.Max(-32768, Math.Floor((l.Min(i => w[i][j]) - mid[j]) / step[j]))); S(me, 6 + 2 * j, (int)Math.Min(32767, Math.Ceiling((l.Max(i => w[i][j + 3]) - mid[j]) / step[j]))); }
            if (l.Count == 1) { S(me, 12, l[0]); S(me, 14, 1); return; } int ax = 0; double big = -1; for (int j = 0; j < 3; j++) { double e = l.Max(i => w[i][j] + w[i][j + 3]) - l.Min(i => w[i][j] + w[i][j + 3]); if (e > big) { big = e; ax = j; } } var s = l.OrderBy(i => w[i][ax] + w[i][ax + 3]).ToList(); int h = s.Count / 2; Node(o, w, mid, step, s.GetRange(0, h)); Node(o, w, mid, step, s.GetRange(h, s.Count - h)); S(me, 12, o.Count - at); S(me, 14, 0); // how far to skip
        }

        public static void Make(string gta4, string export, string block, string gta6, string tool, string dir, string name, int solidType, Action<string> log)
        {
            if (File.Exists(Path.Combine(dir, "shared.json"))) throw new Oops("there is already a shared.json in " + dir); City c = City.Load(gta4, export, log); var load = new Loader(c); Model4 m = PropMod.Block(c, load, block.TrimEnd('*'), log);
            float[] b = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (Part p in m.Parts) for (int i = 0; i < p.P.Length; i++) { b[i % 3] = Math.Min(b[i % 3], p.P[i]); b[i % 3 + 3] = Math.Max(b[i % 3 + 3], p.P[i]); }
            double[] mv = { Spot[0] - (b[0] + b[3]) / 2.0, Spot[1] - (b[1] + b[4]) / 2.0, Spot[2] - b[2] }; float[] move = Enumerable.Range(0, 3).Select(k => (float)(mv[k] - Stands[k])).ToArray();
            Model look = new Prop6(Get(tool, gta6, LookFrame), log).Make(m, load.Pics, move, false);
            // the same triangles, cut round their own middle first (single numbers are too coarse this far out), then moved to their place in the world
            var P = new List<float>(); var T = new List<int>(); foreach (Part p in m.Parts) { int from = P.Count / 3; for (int i = 0; i < p.P.Length; i++) P.Add(p.P[i] + move[i % 3]); foreach (int t in p.T) T.Add(from + t); } List<Mesh6> ms = Mesh6.Cut(P, T); foreach (Mesh6 x in ms) for (int k = 0; k < 3; k++) x.Mid[k] += Stands[k];
            byte[] solid = Solid(Get(tool, gta6, SolidSlot), ms, 1e9, 0, null, log); Func<string, int, int, string, string> row = (slot, ty, virt, file) => "  {\"file\": \"" + Pack + "\", \"archive\": \"" + Arc + "\", \"name\": \"" + slot + "\", \"ty\": " + ty + ", \"virt\": " + virt + ", \"path\": \"" + file + "\"}";
            Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, name + ".zdr"), look.Bytes); File.WriteAllBytes(Path.Combine(dir, name + ".zbn"), solid); File.WriteAllText(Path.Combine(dir, "shared.json"), "{\n \"grafts\": [\n" + row(LookSlot, 2, look.Virt, name + ".zdr") + ",\n" + row(SolidSlot, solidType, solid.Length, name + ".zbn") + "\n ]\n}\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, PropMod.Mark), "made by LCK Map Maker\r\nblock=" + block + "\r\nplace=Freedom City Dezombifier island, " + string.Join(" ", Spot.Select(x => x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).ToArray()) + "\r\nTo take it out: close the game and delete this \"shared\" folder. The loader then rebuilds without it.\r\n"); log("written: " + dir);
        }
    }
}
