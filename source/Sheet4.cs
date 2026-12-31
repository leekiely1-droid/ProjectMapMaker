// LCK Map Maker - many rare pictures on one sheet. A model may use about 155 pictures; a piece of GTA IV uses up to a thousand, most of them on a sign or a door.
// Every rare picture gets a cell on a 2048 sheet, as big as it is seen; one that repeats a few times stands in its cell that many times. The surfaces stay the same, only the picture places change.
using System;
using System.Collections.Generic;
using System.Linq;
using LckCarMaker;

namespace LckMapMaker
{
    static class Sheet4
    {
        public const string Mark = "lckmap_sheet"; public const int Side = 2048, Edge = 4, Unit = 128, Room = (Side / Unit) * (Side / Unit), MostRepeats = 8, Lot = 28000, MostSheets = 7;      // more sheets would push a model past 64 MB: three stored pieces, which no working file has
        public class Cell { public string Pic; public List<Part> Parts; public int Rep, Size, Sheet, X, Y; public double Area; }

        /// How many repeats a triangle runs over, and where it starts.
        static int Span(Part p, int t, int[] at)
        {
            double r = 0; for (int k = 0; k < 2; k++) { double a = 1e9, b = -1e9; for (int j = 0; j < 3; j++) { double v = p.UV[2 * p.T[t + j] + k]; a = Math.Min(a, v); b = Math.Max(b, v); } at[k] = (int)Math.Floor(a + 0.02); r = Math.Max(r, b - at[k]); } return Math.Max(1, (int)Math.Ceiling(r - 0.02));
        }
        static double Size(Part p, int t, out double uv)
        {
            int a = p.T[t], b = p.T[t + 1], c = p.T[t + 2]; double x = p.P[3 * b] - p.P[3 * a], y = p.P[3 * b + 1] - p.P[3 * a + 1], z = p.P[3 * b + 2] - p.P[3 * a + 2], u = p.P[3 * c] - p.P[3 * a], v = p.P[3 * c + 1] - p.P[3 * a + 1], w = p.P[3 * c + 2] - p.P[3 * a + 2], i = y * w - z * v, j = z * u - x * w, k = x * v - y * u;
            uv = Math.Abs((p.UV[2 * b] - p.UV[2 * a]) * (p.UV[2 * c + 1] - p.UV[2 * a + 1]) - (p.UV[2 * b + 1] - p.UV[2 * a + 1]) * (p.UV[2 * c] - p.UV[2 * a])) / 2; return Math.Sqrt(i * i + j * j + k * k) / 2;
        }
        /// The cell a picture needs: enough repeats for 98 % of its surface (as far as that goes), about `fine` points a metre.
        public static Cell Plan(string pic, List<Part> parts, double fine)
        {
            var by = new double[MostRepeats + 2]; double all = 0, uv = 0; var at = new int[2]; foreach (Part p in parts) for (int t = 0; t < p.T.Length; t += 3) { double u, a = Size(p, t, out u); by[Math.Min(MostRepeats + 1, Span(p, t, at))] += a; all += a; uv += u; }
            int rep = 1; double sum = by[1]; while (rep < MostRepeats && sum < 0.98 * all) { rep++; sum += by[rep]; } if (rep > 2) rep = rep > 4 ? 8 : 4; double metres = uv > 1e-9 ? Math.Sqrt(all / uv) : 1, want = Math.Max(24, Math.Min(248, fine * metres)) * rep; int size = Unit; while (size < 512 && size - 2 * Edge < 0.7 * want) size *= 2; return new Cell { Pic = pic, Parts = parts, Rep = rep, Size = size, Area = all };
        }
        /// Sheets needed. Biggest cells first, so that cells of 512, 256 and 128 lie without gaps.
        public static int Lay(List<Cell> cells)
        {
            int n = 0; foreach (Cell c in cells.OrderByDescending(c => c.Size).ThenBy(c => c.Pic, StringComparer.Ordinal)) { int k = c.Size / Unit * (c.Size / Unit); c.Sheet = n / Room; int i = n % Room; c.X = c.Y = 0; for (int b = 0; b < 4; b++) { c.X |= (i >> (2 * b) & 1) << b; c.Y |= (i >> (2 * b + 1) & 1) << b; } c.X *= Unit; c.Y *= Unit; n += k; } return (n + Room - 1) / Room;
        }
        /// Paints the sheets and moves the picture places. Returns the triangles that repeat too often for their cell.
        public static List<Part> Paint(Model4 m, List<Cell> cells, Dictionary<string, Tex> pics, string name)
        {
            var rest = new List<Part>(); foreach (var g in cells.GroupBy(c => c.Sheet))
            {
                string id = Mark + "_" + name + "_" + g.Key; var px = new byte[Side * Side * 4]; for (int i = 3; i < px.Length; i += 4) px[i] = 255; Part to = null; List<float> P = null, N = null, U = null; List<ushort> T = null; Action close = () => { if (to == null) return; to.P = P.ToArray(); to.N = N.ToArray(); to.UV = U.ToArray(); to.T = T.ToArray(); if (to.T.Length > 0) m.Parts.Add(to); to = null; };
                Action open = () => { close(); to = new Part { Shader = "gta_default", Dif = id }; P = new List<float>(); N = new List<float>(); U = new List<float>(); T = new List<ushort>(); }; open();
                foreach (Cell c in g)
                {
                    int inner = c.Size - 2 * Edge, one = Math.Max(4, inner / c.Rep); byte[] s = Small(pics[c.Pic], one); int across = one * c.Rep; double fit = (double)across / Side; for (int y = 0; y < c.Size; y++) for (int x = 0; x < c.Size; x++)
                    {
                        int u = x - Edge, v = y - Edge; if (c.Rep == 1) { u = Math.Max(0, Math.Min(one - 1, u)); v = Math.Max(0, Math.Min(one - 1, v)); } else { u = ((u % one) + one) % one; v = ((v % one) + one) % one; } int a = 4 * (v * one + u), b = 4 * ((c.Y + y) * Side + c.X + x); px[b] = s[a]; px[b + 1] = s[a + 1]; px[b + 2] = s[a + 2];
                    }
                    double x0 = (double)(c.X + Edge) / Side, y0 = (double)(c.Y + Edge) / Side; var at = new int[2]; foreach (Part p in c.Parts)
                    {
                        var got = new Dictionary<long, ushort>(); var far = new List<ushort>(); for (int t = 0; t < p.T.Length; t += 3)
                        {
                            if (Span(p, t, at) > c.Rep) { far.Add(p.T[t]); far.Add(p.T[t + 1]); far.Add(p.T[t + 2]); continue; } if (P.Count / 3 > Lot) { open(); got.Clear(); }
                            for (int j = 0; j < 3; j++)
                            {
                                int v = p.T[t + j]; long key = ((long)v << 32) ^ ((long)(at[0] & 0xffff) << 16) ^ (uint)(at[1] & 0xffff); ushort n; if (!got.TryGetValue(key, out n))
                                {
                                    got[key] = n = (ushort)(P.Count / 3); for (int k = 0; k < 3; k++) { P.Add(p.P[3 * v + k]); N.Add(p.N == null ? (k == 2 ? 1 : 0) : p.N[3 * v + k]); }
                                    double uu = Math.Max(0, Math.Min(c.Rep, p.UV[2 * v] - at[0])) / c.Rep, vv = Math.Max(0, Math.Min(c.Rep, p.UV[2 * v + 1] - at[1])) / c.Rep; U.Add((float)(x0 + uu * fit)); U.Add((float)(y0 + vv * fit));
                                }
                                T.Add(n);
                            }
                        }
                        if (far.Count > 0) rest.Add(new Part { Shader = p.Shader, Dif = p.Dif, P = p.P, N = p.N, UV = p.UV, T = far.ToArray() }); p.T = new ushort[0];
                    }
                }
                close(); Pic made = Pics.Pack(id, px, Side, Side, Side, false); var d = new List<byte>(); int levels = made.Levels.Count; for (int l = 0; l < levels; l++) d.AddRange(made.Levels[l]); pics[id] = new Tex { Name = id, W = Side, H = Side, Levels = levels, At = 0, Dxt5 = false, D = d.ToArray() };
            }
            return rest;
        }
        /// A picture unpacked and brought to one size, from the nearest level that is not smaller.
        static byte[] Small(Tex t, int one)
        {
            var p = new Pic { Name = t.Name, W = t.W, H = t.H, Format = t.Dxt5 ? 77 : 71 }; int a = t.At, l = 0; for (int i = 0; i < t.Levels; i++) { int z = p.LevelSize(i); p.Levels.Add(B.Sub(t.D, a, z)); a += z; } while (l + 1 < p.Levels.Count && (t.W >> (l + 1)) >= one && (t.H >> (l + 1)) >= one) l++; return Pics.Size(Pics.Open(p, l), Math.Max(1, t.W >> l), Math.Max(1, t.H >> l), one, one);
        }
    }
}
