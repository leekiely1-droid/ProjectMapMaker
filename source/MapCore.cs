// LCK Map Maker - reads the layout of the user's own GTA IV: object lists (.ide) and placements (.wpl).
// Holds no game data and opens no locked archive: what lies in an .img has to be exported first (OpenIV) and is read from that folder.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LckMapMaker
{
    public class Oops : Exception { public Oops(string m) : base(m) { } }

    public class Obj { public string Name, Txd, Wdd, From; public float Draw; public uint Flags; public bool Timed; public float[] Lo, Hi; }

    public class Place
    {
        public uint Hash; public Obj O; public string Area; public float X, Y, Z; public float[] Q; public int Lod, Level; public float SXY = 1, SZ = 1; public bool HasLower; public string Inside; public uint Set;
        public string Name { get { return O == null ? "0x" + Hash.ToString("x8") : O.Name; } }
        public bool IsLod { get { return O != null && (O.Name.StartsWith("lod", StringComparison.OrdinalIgnoreCase) || O.Name.StartsWith("slod", StringComparison.OrdinalIgnoreCase) || O.Name.StartsWith("suplod", StringComparison.OrdinalIgnoreCase)); } }
        /// GTA IV keeps the turn the other way round (the inverse), so it is flipped here.
        public float[] Turn(float x, float y, float z)
        {
            float a = -Q[0], b = -Q[1], c = -Q[2], w = Q[3], tx = 2 * (b * z - c * y), ty = 2 * (c * x - a * z), tz = 2 * (a * y - b * x);
            return new[] { x + w * tx + (b * tz - c * ty) + X, y + w * ty + (c * tx - a * tz) + Y, z + w * tz + (a * ty - b * tx) + Z };
        }
    }

    public class City
    {
        public readonly Dictionary<uint, Obj> Objs = new Dictionary<uint, Obj>(); public readonly List<Place> Places = new List<Place>();
        /// What stands in the assembled things (tunnels, rooms: "mlo" in the object lists), each part at its own spot; kept apart from Places.
        public readonly List<Place> Inner = new List<Place>(); readonly Dictionary<uint, KeyValuePair<string, List<Place>>> rooms = new Dictionary<uint, KeyValuePair<string, List<Place>>>();
        public readonly List<string> Notes = new List<string>(); public readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public bool Five; public int Lists, Layouts; public readonly Dictionary<string, string> TxdParent = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// A texture file and the shared ones above it.
        public List<string> TxdChain(string t) { var r = new List<string>(); while (!string.IsNullOrEmpty(t) && t != "null" && r.Count < 12 && !r.Contains(t, StringComparer.OrdinalIgnoreCase)) { r.Add(t); string up; t = TxdParent.TryGetValue(t, out up) ? up : null; } return r; }

        public static uint Joaat(string s) { uint h = 0; foreach (char ch in s.ToLowerInvariant()) { h += (byte)ch; h += h << 10; h ^= h >> 6; } h += h << 3; h ^= h >> 11; return h + (h << 15); }
        static float F(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        public static City Load(string game, string export, Action<string> log)
        {
            if (City5.Is(export)) return City5.Load(export, log); string maps = Path.Combine(game, "pc", "data", "maps"); if (!Directory.Exists(maps)) throw new Oops("This is not a GTA IV folder: pc\\data\\maps is not in it.");
            var c = new City(); var ide = Directory.GetFiles(maps, "*.ide", SearchOption.AllDirectories).ToList(); string common = Path.Combine(game, "common", "data"); if (Directory.Exists(common)) ide.AddRange(Directory.GetFiles(common, "*.ide"));
            var wpl = Directory.GetFiles(maps, "*.wpl", SearchOption.AllDirectories).ToList();
            if (!string.IsNullOrEmpty(export))
            {
                if (!Directory.Exists(export)) throw new Oops("The export folder is not there: " + export);
                foreach (string f in Directory.EnumerateFiles(export, "*", SearchOption.AllDirectories))
                {
                    string e = Path.GetExtension(f).ToLowerInvariant(), n = Path.GetFileName(f);
                    if (e == ".wpl") { if (!wpl.Any(x => Path.GetFileName(x).Equals(n, StringComparison.OrdinalIgnoreCase))) wpl.Add(f); } else if (e == ".wdr" || e == ".wdd" || e == ".wtd" || e == ".wbn" || e == ".wft") c.Files[n] = f;
                }
            }
            foreach (string f in ide) c.ReadIde(f); foreach (string f in wpl) c.ReadWpl(f);
            log(c.Lists + " object lists, " + c.Objs.Count + " objects, " + c.Layouts + " placement lists, " + c.Places.Count + " placements"); return c;
        }

        void ReadIde(string f)
        {
            string sec = null; int bad = 0; Lists++; List<Place> room = null;
            foreach (string raw in File.ReadLines(f, Encoding.Default))
            {
                string l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue; if (sec == null) { sec = l.ToLowerInvariant(); continue; } if (l.Equals("end", StringComparison.OrdinalIgnoreCase)) { sec = null; continue; }
                if (sec == "mlo")
                {
                    string[] m = l.Split(',').Select(x => x.Trim()).ToArray(); float n;
                    if (m[0].StartsWith("mlo", StringComparison.OrdinalIgnoreCase)) room = null;        // rooms, portals and the end: not needed
                    else if (m.Length == 8 && room == null && !float.TryParse(m[0], NumberStyles.Float, CultureInfo.InvariantCulture, out n)) rooms[Joaat(m[0])] = new KeyValuePair<string, List<Place>>(m[0], room = new List<Place>());
                    else if (m.Length >= 10 && room != null) try { room.Add(new Place { Hash = Joaat(m[0]), X = F(m[1]), Y = F(m[2]), Z = F(m[3]), Q = new[] { F(m[4]), F(m[5]), F(m[6]), F(m[7]) } }); } catch (FormatException) { bad++; }
                    continue;
                }
                if (sec == "txdp") { string[] t = l.Split(','); if (t.Length >= 2) TxdParent[t[0].Trim()] = t[1].Trim(); continue; }
                if (sec != "objs" && sec != "tobj" && sec != "anim" && sec != "tanm") continue;
                string[] w = l.Split(',').Select(x => x.Trim()).ToArray(); int s = sec == "anim" || sec == "tanm" ? 1 : 0;      // these have an animation's name as third
                try { var o = new Obj { Timed = sec[0] == 't', Name = w[0], Txd = w[1], Draw = F(w[2 + s]), Flags = (uint)long.Parse(w[3 + s], CultureInfo.InvariantCulture), Lo = new[] { F(w[5 + s]), F(w[6 + s]), F(w[7 + s]) }, Hi = new[] { F(w[8 + s]), F(w[9 + s]), F(w[10 + s]) }, Wdd = w.Length > 15 + s ? w[15 + s] : "null", From = Path.GetFileNameWithoutExtension(f).ToLowerInvariant() }; Objs[Joaat(o.Name)] = o; }
                catch (Exception e) { if (!(e is FormatException || e is IndexOutOfRangeException || e is OverflowException)) throw; bad++; }
            }
            if (bad > 0) Notes.Add(Path.GetFileName(f) + ": " + bad + " lines not understood");
        }

        void ReadWpl(string f)
        {
            byte[] b = File.ReadAllBytes(f); string area = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); if (b.Length < 0x44 || BitConverter.ToUInt32(b, 0) != 3) { Notes.Add(Path.GetFileName(f) + ": not a placement list this program knows"); return; }
            int n = BitConverter.ToInt32(b, 4); if (n < 0 || 0x44 + 48L * n > b.Length) { Notes.Add(Path.GetFileName(f) + ": cut short"); return; } Layouts++;
            for (int i = 0; i < n; i++)
            {
                int o = 0x44 + 48 * i; Func<int, float> v = k => BitConverter.ToSingle(b, o + 4 * k); var p = new Place { Area = area, X = v(0), Y = v(1), Z = v(2), Q = new[] { v(3), v(4), v(5), v(6) }, Hash = BitConverter.ToUInt32(b, o + 28), Lod = BitConverter.ToInt32(b, o + 36) };
                float l = (float)Math.Sqrt(p.Q.Sum(x => x * x)); if (float.IsNaN(l) || l < 0.5f || float.IsNaN(p.X + p.Y + p.Z)) { Notes.Add(Path.GetFileName(f) + ": placement " + i + " has no proper turn"); continue; } for (int k = 0; k < 4; k++) p.Q[k] /= l;
                Obj q; if (Objs.TryGetValue(p.Hash, out q)) p.O = q; Places.Add(p); KeyValuePair<string, List<Place>> r;
                if (rooms.TryGetValue(p.Hash, out r)) foreach (Place c in r.Value)       // a part's own turn, then the turn of the whole. Only the whole's is kept the other way round; the part's is as it is (seen on the doors of a flat)
                {
                    float[] s = p.Turn(c.X, c.Y, c.Z), A = new[] { -c.Q[0], -c.Q[1], -c.Q[2], c.Q[3] }, B = p.Q; var e = new Place { Area = area, Inside = r.Key, X = s[0], Y = s[1], Z = s[2], Hash = c.Hash, Lod = -1, Q = new[] { A[3] * B[0] + A[0] * B[3] + A[1] * B[2] - A[2] * B[1], A[3] * B[1] - A[0] * B[2] + A[1] * B[3] + A[2] * B[0], A[3] * B[2] + A[0] * B[1] - A[1] * B[0] + A[2] * B[3], A[3] * B[3] - A[0] * B[0] - A[1] * B[1] - A[2] * B[2] } };
                    if (Objs.TryGetValue(e.Hash, out q)) e.O = q; Inner.Add(e);
                }
            }
        }

        public static string Num(float v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }
        /// The map file: one placement a line, moved so that `from` (GTA IV) comes to lie on `to` (GTA VI).
        public static string MapText(string title, List<Place> ps, float[] from, float[] to)
        {
            var s = new StringBuilder("# LCK map file 1\r\n# model | x y z | turn x y z w | seen from (metres) | textures | area\r\n"); s.Append("title=" + title.Replace("\r", " ").Replace("\n", " ") + "\r\n").Append("origin=" + string.Join(" ", to.Select(Num).ToArray()) + "\r\n");
            foreach (Place p in ps) s.Append(string.Join(" | ", new[] { p.Name, Num(p.X - from[0] + to[0]) + " " + Num(p.Y - from[1] + to[1]) + " " + Num(p.Z - from[2] + to[2]), Num(-p.Q[0]) + " " + Num(-p.Q[1]) + " " + Num(-p.Q[2]) + " " + Num(p.Q[3]), Num(p.O == null ? 300 : p.O.Draw), p.O == null ? "" : p.O.Txd, p.Area })).Append("\r\n"); return s.ToString();
        }
        /// The files a pick needs, and which of them are not exported yet.
        public List<string> Needs(IEnumerable<Place> ps, out List<string> missing)
        {
            var r = new SortedSet<string>(StringComparer.OrdinalIgnoreCase); foreach (Place p in ps) { if (p.O == null) continue; r.Add(string.IsNullOrEmpty(p.O.Wdd) || p.O.Wdd == "null" ? p.O.Name + ".wdr" : p.O.Wdd + ".wdd"); foreach (string t in TxdChain(p.O.Txd)) r.Add(t + ".wtd"); }
            missing = r.Where(x => !Files.ContainsKey(x)).ToList(); return r.ToList();
        }
    }
}
