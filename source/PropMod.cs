// LCK Map Maker - puts one GTA IV building in the place of one of the game's own props, as a mod of its own. The game's files are only read.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LckCarMaker;

namespace LckMapMaker
{
    public static class PropMod
    {
        // The slot must be a model the running game knows by name, that is one from the menu's prop list. The game hides a prop by the slot's own box and view distance, so the box has to hold the building.
        public const string Slot = "prop_am_coke_bales_coa_raid_01a", Folder = "levels/americas/props/level_design/am_ld_drugs", Mark = "lckmap.txt";
        /// Every building of a block (all names that begin like this) where GTA IV places it, as one model around the block's own middle.
        /// Left out: far-away models, things that only show at night, and the see-through stickers on top of the walls.
        public static Model4 Block(City c, Loader load, string start, Action<string> log)
        {
            var ps = c.Places.Where(p => p.O != null && p.O.Name.StartsWith(start, StringComparison.OrdinalIgnoreCase)).ToList(); if (ps.Count == 0) throw new LckCarMaker.Oops("nothing in GTA IV is called " + start + "..."); var use = ps.Where(p => !p.IsLod && p.O.Draw < 300 && !p.O.Timed && (p.O.Flags & 0x2000) == 0).ToList(); if (use.Count == 0) throw new LckCarMaker.Oops("that block has no buildings");
            double[] mid = { use.Average(p => (double)p.X), use.Average(p => (double)p.Y), use.Average(p => (double)p.Z) }; var r = new Model4 { Name = start + "*" }; int night = 0; foreach (Place p in use)
            {
                Model4 m = load.Get(p); if (m == null) throw new LckCarMaker.Oops(p.Name + " is not in the export"); int tris = 0; var at = new Place { X = (float)(p.X - mid[0]), Y = (float)(p.Y - mid[1]), Z = (float)(p.Z - mid[2]), Q = p.Q }; var turn = new Place { Q = p.Q };
                foreach (Part q in m.Parts)
                {
                    if ((q.Shader ?? "").IndexOf("emissivenight", StringComparison.OrdinalIgnoreCase) >= 0) { night += q.T.Length / 3; continue; } var n = new Part { Shader = q.Shader, Dif = q.Dif, UV = q.UV, T = q.T, P = new float[q.P.Length], N = q.N == null ? null : new float[q.N.Length] };
                    for (int i = 0; i < q.P.Length; i += 3) { at.Turn(q.P[i], q.P[i + 1], q.P[i + 2]).CopyTo(n.P, i); if (n.N != null) turn.Turn(q.N[i], q.N[i + 1], q.N[i + 2]).CopyTo(n.N, i); } r.Parts.Add(n); tris += q.T.Length / 3;
                }
                log("  " + p.Name + ": " + tris + " triangles");
            }
            // a picture that was not exported: the one whose name begins most alike stands in for it, if the block has one
            foreach (var g in r.Parts.Where(p => p.Dif == null || !load.Pics.ContainsKey(p.Dif)).GroupBy(p => p.Dif ?? "").ToList())
            {
                Func<string, int> same = x => { int k = 0; while (k < x.Length && k < g.Key.Length && char.ToLowerInvariant(x[k]) == char.ToLowerInvariant(g.Key[k])) k++; return k; }; string by = load.Pics.Keys.OrderByDescending(same).ThenBy(x => x, StringComparer.Ordinal).FirstOrDefault(); int n = g.Sum(p => p.T.Length / 3); if (by == null || same(by) < 5) throw new LckCarMaker.Oops("the picture " + g.Key + " (" + n + " triangles) is not in the export"); log("note: the picture " + g.Key + " is not in the export (" + n + " triangles): " + by + " stands in for it"); foreach (Part p in g) p.Dif = by;
            }
            log(start + "*: " + use.Count + " of " + ps.Count + " placed models used, left out: " + string.Join(", ", ps.Except(use).Select(p => p.Name).Distinct().ToArray()) + "; " + night + " triangles of night light left out"); return r;
        }
        /// Two solid pieces of the stock prop cannot be moved: they stay on the spot, up to 6 m high. So the block is moved until that spot lies inside a building or under the ground.
        static void Hide(Model4 m, float[] move, Action<string> log)
        {
            const float High = 6; const double Wide = 2.6; var cell = new Dictionary<long, List<float[]>>(); Func<int, int, long> key = (x, y) => (long)x << 32 | (uint)y;
            foreach (Part p in m.Parts) for (int t = 0; t < p.T.Length; t += 3) { var v = new float[9]; for (int k = 0; k < 9; k++) v[k] = p.P[3 * p.T[t + k / 3] + k % 3] + move[k % 3]; int x0 = (int)Math.Floor(Math.Min(v[0], Math.Min(v[3], v[6]))), x1 = (int)Math.Floor(Math.Max(v[0], Math.Max(v[3], v[6]))), y0 = (int)Math.Floor(Math.Min(v[1], Math.Min(v[4], v[7]))), y1 = (int)Math.Floor(Math.Max(v[1], Math.Max(v[4], v[7]))); for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) { List<float[]> l; if (!cell.TryGetValue(key(x, y), out l)) cell[key(x, y)] = l = new List<float[]>(); l.Add(v); } }
            // straight up from the ground: nothing in the way, and the first thing above is seen from its back
            Func<double, double, bool> covered = (x, y) =>
            {
                List<float[]> l; if (!cell.TryGetValue(key((int)Math.Floor(x), (int)Math.Floor(y)), out l)) return false; double first = 1e9; bool up = false; foreach (var v in l) { double ar = (double)(v[3] - v[0]) * (v[7] - v[1]) - (double)(v[4] - v[1]) * (v[6] - v[0]); if (Math.Abs(ar) < 1e-9) continue; double e = ((v[3] - v[0]) * (y - v[1]) - (v[4] - v[1]) * (x - v[0])) / ar, f = ((x - v[0]) * (v[7] - v[1]) - (y - v[1]) * (v[6] - v[0])) / ar; if (e < 0 || f < 0 || e + f > 1) continue; double z = v[2] * (1 - e - f) + f * v[5] + e * v[8]; if (z < -0.1) continue; if (z < High) return false; if (z < first) { first = z; up = ar > 0; } } return up;
            };
            double best = 1e9, bx = 0, by = 0; for (int x = -40; x <= 40; x++) for (int y = -40; y <= 40; y++) { double d = Math.Sqrt(x * x + y * y); if (d >= best) continue; bool ok = covered(x, y); for (int k = 0; k < 24 && ok; k++) { double r = Wide * (k % 2 == 0 ? 1 : 0.5), w = Math.PI * k / 12; ok = covered(x + 0.013 + r * Math.Cos(w), y + 0.017 + r * Math.Sin(w)); } if (ok) { best = d; bx = x; by = y; } }
            if (best > 1e8) { log("note: no room was found to hide the stock prop's own last pieces: an invisible lump stays in the middle"); return; } move[0] -= (float)bx; move[1] -= (float)by; log("moved " + best.ToString("0") + " m, so the stock prop's own last pieces are hidden inside (" + bx + ", " + by + ")");
        }
        /// Writes the loader's "shared" folder (shared.json and the model) to `dir`: no car of its own in the game's list. Never writes over one that is already there.
        public static void Make(string gta4, string export, string building, string gta6, string tool, string dir, string name, string slot, string folder, Action<string> log)
        {
            if (File.Exists(Path.Combine(dir, "shared.json"))) throw new LckCarMaker.Oops("there is already a shared.json in " + dir);
            City c = City.Load(gta4, export, log); var load = new Loader(c); bool block = building.EndsWith("*"); string label = building; Model4 m; if (block) m = Block(c, load, building.TrimEnd('*'), log); else { Obj o = c.Objs.Values.FirstOrDefault(x => x.Name.Equals(building, StringComparison.OrdinalIgnoreCase)); if (o == null) throw new LckCarMaker.Oops("there is no " + building + " in GTA IV's lists"); label = o.Name; m = load.Get(new Place { O = o, Hash = City.Joaat(o.Name), Q = new float[] { 0, 0, 0, 1 } }); if (m == null) throw new LckCarMaker.Oops(building + " is not in the export"); }
            // it stands on the prop's own spot: middle on the middle, its lowest point on the ground
            float[] b = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (Part p in m.Parts) for (int i = 0; i < p.P.Length; i++) { b[i % 3] = Math.Min(b[i % 3], p.P[i]); b[i % 3 + 3] = Math.Max(b[i % 3 + 3], p.P[i]); } float[] move = { -(b[0] + b[3]) / 2, -(b[1] + b[4]) / 2, -b[2] };
            if (block) Hide(m, move, log);
            string tmp = Path.Combine(Path.GetTempPath(), "lckmap_" + Guid.NewGuid().ToString("N") + ".bin"), said; byte[] stock; try { int code = Maker.Run(tool, "--get " + Maker.Q(gta6) + " levels.rpf " + H.Hex(H.Name64(folder)) + " " + H.Hex(H.Name64(slot)) + " " + Maker.Q(tmp), 120000, out said); if (code != 0 || !File.Exists(tmp)) throw new LckCarMaker.Oops("could not read the stock prop from the game: " + said.Trim()); stock = File.ReadAllBytes(tmp); } finally { if (File.Exists(tmp)) File.Delete(tmp); }
            int at0 = Prop6.Root(stock); string ext = at0 == 0 ? ".zdr" : ".zft"; float[] room = new float[6]; for (int i = 0; i < 3; i++) { room[i] = BitConverter.ToSingle(stock, at0 + 0x30 + 4 * i); room[i + 3] = BitConverter.ToSingle(stock, at0 + 0x40 + 4 * i); }
            for (int i = 0; i < 3; i++) if (b[i] + move[i] < room[i] - 0.5f || b[i + 3] + move[i] > room[i + 3] + 0.5f) log("note: the building sticks out of the slot's own box, so the game may hide it at the edge of the screen (" + "xyz"[i] + ")");
            Model r = new Prop6(stock, log).Make(m, load.Pics, move, block);
            string json = "{\n \"grafts\": [\n  {\"file\": \"levels.rpf\", \"archive\": \"" + H.Hex(H.Name64(folder)) + "\", \"name\": \"" + H.Hex(H.Name64(slot)) + "\", \"ty\": " + (at0 == 0 ? 2 : 3) + ", \"virt\": " + r.Virt + ", \"path\": \"" + name + ext + "\"}\n ]\n}\n";
            Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, name + ext), r.Bytes); File.WriteAllText(Path.Combine(dir, "shared.json"), json, new UTF8Encoding(false)); File.WriteAllText(Path.Combine(dir, Mark), "made by LCK Map Maker\r\nbuilding=" + label + "\r\nslot=" + slot + "\r\nTo take it out: close the game and delete this \"shared\" folder. The loader then rebuilds without it.\r\n"); log("written: " + dir);
        }
    }
}
