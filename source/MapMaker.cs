// LCK Map Maker - the window: the whole city from above; drag a box over a block, save it.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LckMapMaker
{
    class View : Control
    {
        public City C; public bool Lods; public RectangleF Pick; public event Action Picked; float cx, cy, scale = 0.12f; Point down; bool pan, box;
        public View() { DoubleBuffered = true; BackColor = Color.FromArgb(18, 24, 34); SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); }
        public void Fit() { if (C == null || C.Places.Count == 0 || Width < 10) return; float a = C.Places.Min(p => p.X), b = C.Places.Max(p => p.X), c = C.Places.Min(p => p.Y), d = C.Places.Max(p => p.Y); cx = (a + b) / 2; cy = (c + d) / 2; scale = Math.Min(Width / (b - a + 100), Height / (d - c + 100)); Invalidate(); }
        PointF S(float x, float y) { return new PointF((x - cx) * scale + Width / 2f, (cy - y) * scale + Height / 2f); }
        PointF W(Point p) { return new PointF((p.X - Width / 2f) / scale + cx, cy - (p.Y - Height / 2f) / scale); }
        public IEnumerable<Place> Shown() { return C == null ? Enumerable.Empty<Place>() : C.Places.Where(p => Lods || !p.IsLod); }
        public List<Place> Inside() { return Shown().Where(p => p.X >= Pick.Left && p.X <= Pick.Right && p.Y >= Pick.Top && p.Y <= Pick.Bottom).ToList(); }
        static Color Tint(string s) { uint h = City.Joaat(s); return Color.FromArgb(150, 90 + (int)(h & 127), 90 + (int)(h >> 8 & 127), 90 + (int)(h >> 16 & 127)); }
        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }
        public void Draw(Graphics g)
        {
            g.Clear(BackColor); if (C == null) return; var pens = new Dictionary<string, Pen>();
            foreach (Place p in Shown())
            {
                PointF m = S(p.X, p.Y); if (m.X < -400 || m.Y < -400 || m.X > Width + 400 || m.Y > Height + 400) continue; Pen n; if (!pens.TryGetValue(p.Area, out n)) pens[p.Area] = n = new Pen(Tint(p.Area));
                if (p.O == null) { g.DrawRectangle(Pens.Red, m.X - 1, m.Y - 1, 2, 2); continue; } float[] a = p.O.Lo, b = p.O.Hi; var q = new[] { new[] { a[0], a[1] }, new[] { b[0], a[1] }, new[] { b[0], b[1] }, new[] { a[0], b[1] } }.Select(k => { float[] w = p.Turn(k[0], k[1], 0); return S(w[0], w[1]); }).ToArray(); g.DrawPolygon(n, q);
            }
            foreach (Pen n in pens.Values) n.Dispose(); if (Pick.Width > 0) { PointF a = S(Pick.Left, Pick.Bottom), b = S(Pick.Right, Pick.Top); using (var f = new SolidBrush(Color.FromArgb(50, 255, 190, 40))) g.FillRectangle(f, a.X, a.Y, b.X - a.X, b.Y - a.Y); g.DrawRectangle(Pens.Orange, a.X, a.Y, b.X - a.X, b.Y - a.Y); }
        }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); down = e.Location; box = e.Button == MouseButtons.Left; pan = !box; }
        protected override void OnMouseMove(MouseEventArgs e) { if (pan && e.Button != MouseButtons.None) { cx -= (e.X - down.X) / scale; cy += (e.Y - down.Y) / scale; down = e.Location; Invalidate(); } else if (box && e.Button == MouseButtons.Left) { PointF a = W(down), b = W(e.Location); Pick = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { if (box && Picked != null) Picked(); box = pan = false; }
        protected override void OnMouseWheel(MouseEventArgs e) { PointF a = W(e.Location); scale = Math.Max(0.02f, Math.Min(20f, scale * (e.Delta > 0 ? 1.25f : 0.8f))); PointF b = W(e.Location); cx += a.X - b.X; cy += a.Y - b.Y; Invalidate(); }
    }

    class Main : Form
    {
        readonly View view = new View { Dock = DockStyle.Fill }; readonly TextBox game = new TextBox { Width = 250 }, export = new TextBox { Width = 250 }, title = new TextBox { Width = 250, Text = "my block" }, to = new TextBox { Width = 250, Text = "0 0 0" }; readonly Label info = new Label { Width = 250, Height = 230 }; City c;
        public Main()
        {
            Text = "LCK Map Maker 0.1"; Width = 1180; Height = 780; var side = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 275, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8), AutoScroll = true }; Controls.Add(view); Controls.Add(side);
            Action<string, Control> row = (t, x) => { side.Controls.Add(new Label { Text = t, AutoSize = true }); side.Controls.Add(x); }; Func<string, Action, Button> but = (t, a) => { var b = new Button { Text = t, Width = 250, Height = 28 }; b.Click += (s, e) => Try(a); side.Controls.Add(b); return b; };
            row("GTA IV folder", game); but("Choose...", () => Ask(game)); row("Folder exported with OpenIV (may be empty)", export); but("Choose...", () => Ask(export)); but("LOAD THE MAP", LoadMap); var l = new CheckBox { Text = "Show far-away models too", AutoSize = true }; l.CheckedChanged += (s, e) => { view.Lods = l.Checked; view.Invalidate(); Tell(); }; side.Controls.Add(l);
            row("Name of the map", title); row("Where in GTA VI (x y z)", to); but("SHOW THE BLOCK IN 3D", Show3d); but("SAVE THE PICKED BLOCK", Save); side.Controls.Add(info); view.Picked += Tell; if (Directory.Exists(@"C:\games\GTA4")) game.Text = @"C:\games\GTA4"; info.Text = "Load the map, then drag a box over a block.\nWheel: zoom. Right button: move.";
        }
        void Try(Action a) { try { Cursor = Cursors.WaitCursor; a(); } catch (Exception e) { if (!(e is Oops || e is IOException || e is UnauthorizedAccessException || e is FormatException)) throw; MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); } finally { Cursor = Cursors.Default; } }
        void Ask(TextBox t) { using (var d = new FolderBrowserDialog { SelectedPath = t.Text }) if (d.ShowDialog(this) == DialogResult.OK) t.Text = d.SelectedPath; }
        void LoadMap() { string said = ""; c = City.Load(game.Text.Trim(), export.Text.Trim(), s => said = s); view.C = c; view.Pick = RectangleF.Empty; view.Fit(); info.Text = said + "\n\nDrag a box over a block."; }
        void Tell() { if (c == null || view.Pick.Width <= 0) return; List<Place> p = view.Inside(); List<string> miss, need = c.Needs(p, out miss); info.Text = p.Count + " pieces, " + p.Select(x => x.Hash).Distinct().Count() + " different models\n" + need.Count + " model and texture files, " + miss.Count + " not exported yet\n\nAreas: " + string.Join(", ", p.Select(x => x.Area).Distinct().Take(12).ToArray()); }
        void Show3d()
        {
            if (c == null || view.Pick.Width <= 0) throw new Oops("Load the map and drag a box over a block first."); if (c.Files.Count == 0) throw new Oops("Pick the folder you exported with OpenIV, then load the map again."); int n; long t; var l = new Loader(c); Bitmap b = Shot.Draw(c, view.Inside(), 1400, 900, true, l, out n, out t); if (n == 0) { b.Dispose(); throw new Oops("None of the models in that box are exported yet."); }
            using (b) using (var f = new Form { Text = n + " pieces, " + t + " triangles, " + l.Missing.Count + " files missing", ClientSize = new Size(1200, 780) }) { f.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = b, SizeMode = PictureBoxSizeMode.Zoom }); f.ShowDialog(this); }
        }
        void Save()
        {
            if (c == null || view.Pick.Width <= 0) throw new Oops("Load the map and drag a box over a block first."); List<Place> p = view.Inside(); if (p.Count == 0) throw new Oops("There is nothing in that box."); float[] t = to.Text.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray(); if (t.Length != 3) throw new Oops("The place needs three numbers: x y z.");
            using (var d = new SaveFileDialog { Filter = "LCK map|*.lckmap", FileName = string.Join("_", title.Text.Split(Path.GetInvalidFileNameChars())) }) { if (d.ShowDialog(this) != DialogResult.OK) return; Program.Write(c, p, title.Text, t, d.FileName); }
        }
    }

    static class Program
    {
        public static void Write(City c, List<Place> p, string title, float[] to, string file)
        {
            var from = new[] { (p.Min(x => x.X) + p.Max(x => x.X)) / 2, (p.Min(x => x.Y) + p.Max(x => x.Y)) / 2, p.Min(x => x.Z) }; File.WriteAllText(file, City.MapText(title, p, from, to), new UTF8Encoding(false)); List<string> miss; c.Needs(p, out miss); File.WriteAllLines(Path.ChangeExtension(file, ".needs.txt"), miss.ToArray());
        }
        [STAThread]
        static int Main(string[] a)
        {
            if (a.Length >= 3 && a[0] == "--report")      // --report <game> <folder> [export]: for tests, no window
            {
                try
                {
                    Directory.CreateDirectory(a[2]); var s = new StringBuilder(); City c = City.Load(a[1], a.Length > 3 ? a[3] : null, x => s.AppendLine(x)); s.AppendLine("placements without a known object: " + c.Places.Count(p => p.O == null)); s.AppendLine("far-away models: " + c.Places.Count(p => p.IsLod)); s.AppendLine("x " + c.Places.Min(p => p.X) + " .. " + c.Places.Max(p => p.X) + "  y " + c.Places.Min(p => p.Y) + " .. " + c.Places.Max(p => p.Y) + "  z " + c.Places.Min(p => p.Z) + " .. " + c.Places.Max(p => p.Z));
                    foreach (var g in c.Places.GroupBy(p => p.Area).OrderBy(g => g.Key)) s.AppendLine("  " + g.Key + ": " + g.Count() + " (" + g.Count(p => p.O == null) + " unknown, " + g.Count(p => p.IsLod) + " far)"); foreach (string n in c.Notes) s.AppendLine("note: " + n);
                    var b = c.Places.Where(p => p.Area == "brook_s3").ToList(); if (b.Count > 0) Write(c, b, "test", new float[] { 0, 0, 0 }, Path.Combine(a[2], "test.lckmap")); File.WriteAllText(Path.Combine(a[2], "report.txt"), s.ToString());
                    foreach (bool far in new[] { false, true }) using (var v = new View { Width = 1100, Height = 1000, C = c, Lods = far }) using (var m = new Bitmap(1100, 1000)) { v.Fit(); using (var g = Graphics.FromImage(m)) v.Draw(g); m.Save(Path.Combine(a[2], far ? "all.png" : "near.png")); } return 0;
                }
                catch (Exception e) { File.WriteAllText(Path.Combine(a[2], "report.txt"), e.ToString()); return 1; }
            }
            if (a.Length >= 7 && a[0] == "--prop")      // --prop <gta4> <export> <building> <gta6> <mods folder> <name> [s21build] [log] [slot] [slot folder] [out folder]: one building in the place of a stock prop
            {
                string logTo = Path.Combine(a[5], a[6] + "_log.txt"); var said = new System.Text.StringBuilder(); int code = 0;
                try { string tool = a.Length > 7 ? a[7] : Path.Combine(a[5], "s21carloader", "s21build.exe"); PropMod.Make(a[1], a[2], a[3], a[4], tool, a.Length > 11 ? a[11] : Path.Combine(a[5], "s21carloader", "shared"), a[6], a.Length > 9 ? a[9] : PropMod.Slot, a.Length > 10 ? a[10] : PropMod.Folder, s => said.AppendLine(s)); } catch (Exception e) { said.AppendLine(e is LckCarMaker.Oops || e is Oops ? "stopped: " + e.Message : e.ToString()); code = 1; }
                if (a.Length > 8) logTo = a[8]; File.WriteAllText(logTo, said.ToString()); return code;
            }
            if (a.Length >= 9 && a[0] == "--map")      // --map <gta4> <export> <block*> <gta6> <s21build> <out folder> <name> <log> [type number of #bn]: a block in the game's own streamed island
            {
                var said = new System.Text.StringBuilder(); int code = 0; try { MapSlot.Make(a[1], a[2], a[3], a[4], a[5], a[6], a[7], a.Length > 9 ? int.Parse(a[9]) : 6, s => said.AppendLine(s)); } catch (Exception e) { said.AppendLine(e is LckCarMaker.Oops || e is Oops ? "stopped: " + e.Message : e.ToString()); code = 1; }
                File.WriteAllText(a[8], said.ToString()); return code;
            }
            if (a.Length >= 16 && a[0] == "--city")      // --city <gta4> <export> <gta6> <s21build> <slots file> <out folder> <name> <log> <x from> <x to> <y from> <y to> <move x> <y> <z>: a rectangle of the map, cut into tiles
            {
                var said = new System.Text.StringBuilder(); int code = 0; try { double[] v = a.Skip(9).Take(7).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); MapCity.Make(a[1], a[2], a[3], a[4], a[5], a[6], a[7], v.Take(4).ToArray(), v.Skip(4).ToArray(), s => said.AppendLine(s)); } catch (Exception e) { said.AppendLine(e is LckCarMaker.Oops || e is Oops ? "stopped: " + e.Message : e.ToString()); code = 1; }
                File.WriteAllText(a[8], said.ToString()); return code;
            }
            if (a.Length >= 5 && a[0] == "--block")      // --block <game> <folder> <export> <area>: for tests, no window
            {
                try
                {
                    Directory.CreateDirectory(a[2]); var s = new StringBuilder(); City c = City.Load(a[1], a[3], x => s.AppendLine(x)); var ps = c.Places.Where(p => p.Area.StartsWith(a[4]) && !p.IsLod).ToList(); var l = new Loader(c); foreach (bool flip in new[] { true, false }) { int n; long t; using (Bitmap b = Shot.Draw(c, ps, 1500, 1100, flip, l, out n, out t)) b.Save(Path.Combine(a[2], flip ? "block.png" : "block_unflipped.png")); s.AppendLine((flip ? "flipped" : "as stored") + ": " + n + " of " + ps.Count + " pieces drawn, " + t + " triangles"); }
                    var parts = ps.Select(p => l.Get(p)).Where(m => m != null).Distinct().SelectMany(m => m.Parts).ToList(); s.AppendLine("parts " + parts.Count + ", without a texture name " + parts.Count(p => string.IsNullOrEmpty(p.Dif)) + ", texture not found " + parts.Count(p => !string.IsNullOrEmpty(p.Dif) && !l.Pics.ContainsKey(p.Dif)) + ", textures " + l.Pics.Count); s.AppendLine("missing files " + l.Missing.Count + ": " + string.Join(", ", l.Missing.Take(400).ToArray())); foreach (string x in l.Broken) s.AppendLine("broken: " + x); File.WriteAllText(Path.Combine(a[2], "block.txt"), s.ToString()); return 0;
                }
                catch (Exception e) { File.WriteAllText(Path.Combine(a[2], "block.txt"), e.ToString()); return 1; }
            }
            Application.EnableVisualStyles(); Application.Run(new Main()); return 0;
        }
    }
}
