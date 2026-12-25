// ScDigitReader.cs - v1.3.0 "Fast" mining scan reader for SC Tools (C# 5, .NET Framework 4.x, System.Drawing only).
//
// PORTED FILE: the reading method (masks over several channels and brightness thresholds, 8-connected blobs,
// digit rows shaped N,NNN / NN,NNN with a thousands comma, splitting joined digits, peeling a joined comma,
// 4x7 area-sampled correlation against stored digit glyphs, preferring a reading that is a real rock signature)
// is ported from Smart Citizen's src/utils/sco_digit_reader.py, and the bundled glyphs in digit-samples.txt come
// from its src/utils/sco_digit_samples.py.
// Smart Citizen: Copyright 2026 Osiris DevWorks, LLC. Licensed under the Apache License, Version 2.0
// (see THIRD-PARTY-NOTICES.txt). Changes: rewritten in C# 5, signature check takes the overlay's own table,
// glyphs are read from a text file so new ones can be added without a rebuild, plus a timing/CLI helper.
// SC Tools v1.3.0 change: the unit guard from Smart Citizen's release/4.0.0 branch (commit f912032, _has_trailing_text,
// issue #592 / PR #597) is ported too: a number with a glyph right after its last digit (the "uSCU" of a cargo
// size such as "12,000 uSCU") is a unit, not a scan readout, so that row is not read.
using System;
using System.Collections.Generic;
using System.Drawing;
#if !SC_NO_GDI
using System.Drawing.Imaging;
#endif
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace ScOverlay
{
    public class DigitReading
    {
        public string Text;      // "12,345"
        public int Value;        // 12345
        public double Score;
        public bool Decoded;     // a real rock signature
        public Rectangle Box;    // in capture pixels
        public string Pass;      // e.g. "red>=180"
    }

    public class DigitReader
    {
        public const double DigitHeightAt1600 = 11.0;
        static readonly int[] Thresholds = { 180, 210, 150 };
        static readonly int[] BlueThresholds = { 210, 230, 180, 245 };
        static readonly int[] GreenThresholds = { 250 };
        static readonly double[] DigitScales = { 1.0, 0.7 };
        const int GridW = 4, GridH = 7;
        const double AltMargin = 0.15; const int AltCount = 4;
        const double MinReadingScore = 0.80, MinUndecodedScore = 0.85;
        const int FringePx = 2; const double WhiteLevel = 0.7, MinWhiteFraction = 0.45;
        const double DigitTallMin = 0.75, DigitTallMax = 1.35;
        const double CommaMaxHeight = 0.6, CommaMaxWidth = 0.5, CommaJoinedMax = 1.7;
        const double MaxJoinedWidth = 2.6, MinPartWidth = 0.3;
        // v1.3.0 unit guard (#592): a glyph starting within TrailingGap digit heights after the last digit, on its line
        // and at least TrailingMin of a digit tall (its tail may drop TrailingDrop below the line), is a unit.
        public const double TrailingGap = 1.0, TrailingMinHeight = 0.4, TrailingDrop = 0.4;

        readonly List<KeyValuePair<string, double[]>> refs = new List<KeyValuePair<string, double[]>>();
        readonly int[] sigBases; readonly int[] sigMax;

        public int SampleCount { get { return refs.Count; } }

        // samplesPath: lines "digit width height hex [source]"; '#' comments. bases/maxCounts: rock signature table
        // (a reading decodes when it is count * base with 1 <= count <= max for some row).
        public DigitReader(string samplesPath, int[] bases, int[] maxCounts)
        {
            sigBases = bases ?? new int[0]; sigMax = maxCounts ?? new int[0];
            foreach (string line in File.ReadAllLines(samplesPath)) AddSampleLine(line);
        }

        public bool AddSampleLine(string line)
        {
            string t = (line ?? "").Trim();
            if (t.Length == 0 || t.StartsWith("#")) return false;
            string[] p = t.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 4) return false;
            int w = int.Parse(p[1], CultureInfo.InvariantCulture), h = int.Parse(p[2], CultureInfo.InvariantCulture);
            string hex = p[3];
            if (hex.Length != w * h * 2) return false;
            int[,] px = new int[h, w];
            for (int i = 0; i < w * h; i++) px[i / w, i % w] = Convert.ToInt32(hex.Substring(i * 2, 2), 16);
            refs.Add(new KeyValuePair<string, double[]>(p[0], Features(px)));
            return true;
        }

        public bool Decodes(int value)
        {
            if (value <= 0) return false;
            for (int i = 0; i < sigBases.Length; i++)
            {
                int b = sigBases[i];
                if (b <= 0 || value % b != 0) continue;
                int n = value / b;
                if (n >= 1 && n <= (i < sigMax.Length ? sigMax[i] : 1)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- capture helpers
        public static Rectangle RegionFromFraction(Rectangle screen, double fx, double fy, double fw, double fh)
        {
            return new Rectangle(screen.X + (int)Math.Round(fx * screen.Width), screen.Y + (int)Math.Round(fy * screen.Height),
                Math.Max(1, (int)Math.Round(fw * screen.Width)), Math.Max(1, (int)Math.Round(fh * screen.Height)));
        }

#if !SC_NO_GDI
        public static Bitmap Capture(Rectangle r)
        {
            Bitmap bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            return bmp;
        }

        public static void Channels(Bitmap bmp, out byte[] red, out byte[] green, out byte[] blue)
        {
            int w = bmp.Width, h = bmp.Height;
            red = new byte[w * h]; green = new byte[w * h]; blue = new byte[w * h];
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                byte[] row = new byte[Math.Abs(d.Stride)];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row, 0, row.Length);
                    int o = y * w;
                    for (int x = 0; x < w; x++) { blue[o + x] = row[x * 3]; green[o + x] = row[x * 3 + 1]; red[o + x] = row[x * 3 + 2]; }
                }
            }
            finally { bmp.UnlockBits(d); }
        }

        // digitPx: expected digit height in capture pixels (11 at 1600 lines of screen; scale by screen height).
        public DigitReading Read(Bitmap bmp, double digitPx)
        {
            byte[] r, g, b;
            Channels(bmp, out r, out g, out b);
            return Read(bmp.Width, bmp.Height, r, g, b, digitPx);
        }

#endif

        // ---------------------------------------------------------------- the reader
        class Row { public List<int[]> Boxes; public int Top, Base; }

        public DigitReading Read(int width, int height, byte[] red, byte[] green, byte[] blue, double digitPx)
        {
            if (width <= 0 || height <= 0 || red == null || red.Length != width * height) return null;
            bool colour = green != null && blue != null && green.Length == red.Length && blue.Length == red.Length;
            DigitReading undecoded = null;
            List<KeyValuePair<byte[], int[]>> passes = new List<KeyValuePair<byte[], int[]>>();
            passes.Add(new KeyValuePair<byte[], int[]>(red, Thresholds));
            if (colour) { passes.Add(new KeyValuePair<byte[], int[]>(blue, BlueThresholds)); passes.Add(new KeyValuePair<byte[], int[]>(green, GreenThresholds)); }
            string[] passNames = { "red", "blue", "green" };
            for (int pi = 0; pi < passes.Count; pi++)
            {
                byte[] ch = passes[pi].Key;
                List<DigitReading> decoded = new List<DigitReading>();
                foreach (int th in passes[pi].Value)
                {
                    List<DigitReading> readings = new List<DigitReading>();
                    foreach (Row row in RowsAtEachSize(width, height, ch, th, digitPx))
                    {
                        if (colour && !IsWhite(width, ch, green, blue, row, th)) continue;
                        DigitReading rd = ReadRow(width, ch, row, th);
                        if (rd == null) continue;
                        rd.Pass = passNames[pi] + ">=" + th.ToString(CultureInfo.InvariantCulture);
                        readings.Add(rd);
                    }
                    foreach (DigitReading rd in readings) if (rd.Decoded) decoded.Add(rd);
                    if (readings.Count > 0 && undecoded == null) undecoded = readings.OrderByDescending(x => x.Score).First();
                }
                if (decoded.Count > 0) return decoded.OrderByDescending(x => x.Score).First();
            }
            return undecoded;
        }

        // Cuts the digits of the first row with digitCount digits (for adding new glyphs). Each: width, height, pixels.
        public List<Tuple<int, int, byte[]>> CutGlyphs(int width, int height, byte[] red, byte[] green, byte[] blue, int digitCount, double digitPx)
        {
            bool colour = green != null && blue != null;
            List<KeyValuePair<byte[], int[]>> passes = new List<KeyValuePair<byte[], int[]>>();
            passes.Add(new KeyValuePair<byte[], int[]>(red, Thresholds));
            if (colour) { passes.Add(new KeyValuePair<byte[], int[]>(blue, BlueThresholds)); passes.Add(new KeyValuePair<byte[], int[]>(green, GreenThresholds)); }
            foreach (var pass in passes)
                foreach (int th in pass.Value)
                    foreach (Row row in RowsAtEachSize(width, height, pass.Key, th, digitPx))
                    {
                        if (row.Boxes.Count != digitCount) continue;
                        if (colour && !IsWhite(width, pass.Key, green, blue, row, th)) continue;
                        var outList = new List<Tuple<int, int, byte[]>>();
                        bool ok = true;
                        foreach (int[] box in row.Boxes)
                        {
                            int[,] px = GlyphPixels(width, pass.Key, box, row.Top, row.Base, th);
                            if (px == null) { ok = false; break; }
                            int gh = px.GetLength(0), gw = px.GetLength(1);
                            byte[] flat = new byte[gw * gh];
                            for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++) flat[y * gw + x] = (byte)px[y, x];
                            outList.Add(Tuple.Create(gw, gh, flat));
                        }
                        if (ok) return outList;
                    }
            return null;
        }

        static byte[] Mask(int width, int height, byte[] ch, int threshold, int maxRun)
        {
            byte[] m = new byte[width * height];
            for (int i = 0; i < m.Length; i++) m[i] = (byte)(ch[i] >= threshold ? 1 : 0);
            for (int y = 0; y < height; y++)
            {
                int o = y * width, x = 0;
                while (x < width)
                {
                    if (m[o + x] == 0) { x++; continue; }
                    int s = x;
                    while (x < width && m[o + x] == 1) x++;
                    if (x - s > maxRun) for (int k = s; k < x; k++) m[o + k] = 0;
                }
            }
            return m;
        }

        // 8-connected blobs as boxes {x, y, w, h}, by runs + union-find (same as the Python _components).
        static List<int[]> Components(int width, int height, byte[] mask)
        {
            List<int> parent = new List<int>();
            List<int[]> bbox = new List<int[]>();
            List<int[]> above = new List<int[]>();
            Func<int, int> find = null;
            find = delegate(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; };
            for (int y = 0; y < height; y++)
            {
                int o = y * width;
                List<int[]> current = new List<int[]>();
                int k = 0, nAbove = above.Count, x = 0;
                while (x < width)
                {
                    if (mask[o + x] == 0) { x++; continue; }
                    int x0 = x;
                    while (x < width && mask[o + x] == 1) x++;
                    int x1 = x - 1;
                    int rid = parent.Count;
                    parent.Add(rid);
                    int[] box = { x0, y, x1, y };
                    bbox.Add(box);
                    while (k < nAbove && above[k][1] < x0 - 1) k++;
                    int j = k, root = rid;
                    while (j < nAbove && above[j][0] <= x1 + 1)
                    {
                        int a = find(above[j][2]);
                        if (a != root)
                        {
                            parent[root] = a;
                            int[] ba = bbox[a];
                            if (box[0] < ba[0]) ba[0] = box[0];
                            if (box[1] < ba[1]) ba[1] = box[1];
                            if (box[2] > ba[2]) ba[2] = box[2];
                            if (box[3] > ba[3]) ba[3] = box[3];
                            root = a; box = ba;
                        }
                        j++;
                    }
                    current.Add(new int[] { x0, x1, rid });
                }
                above = current;
            }
            List<int[]> res = new List<int[]>();
            for (int i = 0; i < bbox.Count; i++)
                if (parent[i] == i) { int[] b = bbox[i]; res.Add(new int[] { b[0], b[1], b[2] - b[0] + 1, b[3] - b[1] + 1 }); }
            return res;
        }

        static bool IsDigitTall(int[] b, double px) { return DigitTallMin * px <= b[3] && b[3] <= DigitTallMax * px; }
        static bool IsCommaSized(int[] b, double h) { return b[3] <= CommaMaxHeight * h && b[2] <= CommaMaxWidth * h; }

        static List<int[]> SplitJoined(int width, byte[] mask, int[] box, double px)
        {
            int x0 = box[0], y0 = box[1], w = box[2], h = box[3];
            List<int[]> parts = new List<int[]>();
            if (w <= px) { parts.Add(box); return parts; }
            int minPart = Math.Max(2, (int)Math.Round(MinPartWidth * h, MidpointRounding.ToEven));
            if (w > MaxJoinedWidth * px || w < 2 * minPart + 1) return parts;
            int[] ink = new int[w];
            for (int i = 0; i < w; i++) for (int y = y0; y < y0 + h; y++) ink[i] += mask[y * width + x0 + i];
            int cut = -1;
            for (int i = minPart; i < w - minPart; i++)
                if (cut < 0 || ink[i] < ink[cut] || (ink[i] == ink[cut] && Math.Abs(2 * i + 1 - w) < Math.Abs(2 * cut + 1 - w))) cut = i;
            int[][] ranges = { new int[] { x0, x0 + cut }, new int[] { x0 + cut + 1, x0 + w } };
            foreach (int[] rg in ranges)
            {
                int[] part = Trimmed(width, mask, rg[0], rg[1], y0, y0 + h);
                if (part != null) parts.AddRange(SplitJoined(width, mask, part, px));
            }
            return parts;
        }

        static int[] Trimmed(int width, byte[] mask, int x0, int x1, int y0, int y1)
        {
            int first = -1, last = -1;
            for (int y = y0; y < y1; y++)
            {
                bool any = false;
                for (int x = x0; x < x1; x++) if (mask[y * width + x] != 0) { any = true; break; }
                if (any) { if (first < 0) first = y; last = y; }
            }
            if (first < 0) return null;
            return new int[] { x0, first, x1 - x0, last - first + 1 };
        }

        static int[][] PeelComma(int width, byte[] mask, int[] box)
        {
            int x0 = box[0], y0 = box[1], w = box[2], h = box[3];
            double mid = y0 + h / 2.0; int bottom = y0 + h - 1;
            for (int dir = 0; dir < 2; dir++)
            {
                List<int> xs = new List<int>(); bool reachesBottom = false;
                for (int n = 0; n < w; n++)
                {
                    int x = dir == 0 ? x0 + n : x0 + w - 1 - n;
                    int firstLit = -1, lastLit = -1;
                    for (int y = y0; y < y0 + h; y++) if (mask[y * width + x] != 0) { if (firstLit < 0) firstLit = y; lastLit = y; }
                    if (firstLit < 0 || firstLit < mid) break;
                    xs.Add(x);
                    if (lastLit == bottom) reachesBottom = true;
                }
                if (xs.Count == 0 || xs.Count > CommaMaxWidth * h || xs.Count == w || !reachesBottom) continue;
                int cx0 = xs.Min(), cx1 = xs.Max() + 1;
                int[] comma = Trimmed(width, mask, cx0, cx1, y0, y0 + h);
                int[] digit = cx0 == x0 ? Trimmed(width, mask, cx1, x0 + w, y0, y0 + h) : Trimmed(width, mask, x0, cx0, y0, y0 + h);
                if (digit != null && comma != null && comma[1] + comma[3] > digit[1] + digit[3]) return new int[][] { digit, comma };
            }
            return new int[][] { box, null };
        }

        static List<Row> CandidateRows(int width, int height, byte[] mask, double px, List<int[]> boxes)
        {
            List<int[]> commas = boxes.Where(b => IsCommaSized(b, DigitTallMax * px)).ToList();
            List<int[]> digits = new List<int[]>();
            foreach (int[] b0 in boxes)
            {
                int[] b = b0;
                if (!(DigitTallMin * px <= b[3] && b[3] <= CommaJoinedMax * px)) continue;
                if (!IsDigitTall(b, px) || b[2] > 0.5 * b[3])
                {
                    int[][] pc = PeelComma(width, mask, b);
                    b = pc[0];
                    if (pc[1] != null) commas.Add(pc[1]);
                }
                if (IsDigitTall(b, px)) foreach (int[] part in SplitJoined(width, mask, b, px)) if (IsDigitTall(part, px)) digits.Add(part);
            }
            digits.Sort((a, c) => { for (int i = 0; i < 4; i++) { int d = a[i].CompareTo(c[i]); if (d != 0) return d; } return 0; });
            List<Row> rows = new List<Row>();
            bool[] used = new bool[digits.Count];
            for (int i = 0; i < digits.Count; i++)
            {
                if (used[i]) continue;
                List<int[]> chain = new List<int[]>(); chain.Add(digits[i]); used[i] = true;
                for (int j = i + 1; j < digits.Count; j++)
                {
                    if (used[j]) continue;
                    int[] nxt = digits[j], last = chain[chain.Count - 1];
                    int gap = nxt[0] - (last[0] + last[2]);
                    if (gap > 1.6 * px) { if (nxt[0] > last[0] + 3 * px) break; continue; }
                    if (gap >= -1 && Math.Abs(nxt[1] - last[1]) <= 2 && Math.Abs(nxt[1] + nxt[3] - last[1] - last[3]) <= 2) { chain.Add(nxt); used[j] = true; }
                }
                if (chain.Count < 4) continue;
                List<int> bottoms = chain.Select(b => b[1] + b[3]).OrderBy(v => v).ToList();
                int bas = bottoms[bottoms.Count / 2];
                int top = chain.Min(b => b[1]);
                int tall = bas - top;
                for (int k = 0; k < chain.Count - 1; k++)
                {
                    int[] left = chain[k], right = chain[k + 1];
                    bool hasComma = commas.Any(c => left[0] + left[2] - 1 <= c[0] && c[0] + c[2] <= right[0] + 1
                        && bas - 2 <= c[1] + c[3] && c[1] + c[3] <= bas + 0.5 * tall && c[1] >= top + 0.5 * tall && IsCommaSized(c, tall));
                    if (hasComma && 1 <= k + 1 && k + 1 <= 2 && chain.Count - (k + 1) >= 3)
                    {
                        Row r = new Row(); r.Boxes = chain.GetRange(0, Math.Min(chain.Count, k + 4)); r.Top = top; r.Base = bas;
                        // v1.3.0 (#592): the readout stands alone. More digit-tall glyphs chained after it ("SCU"), or any
                        // glyph right after its last digit (the "u" of "uSCU", too short to chain), means a unit: not a readout.
                        if (chain.Count == r.Boxes.Count && !HasTrailingText(r.Boxes, top, bas, boxes)) rows.Add(r);
                        break;
                    }
                }
            }
            return rows;
        }

        // v1.3.0, ported from Smart Citizen release/4.0.0 _has_trailing_text (#592): true when a glyph-sized blob sits
        // right after the row's last digit on its line. Catches the "u" of "uSCU", which is too short to chain as a
        // digit; a bright patch of sky or snow further along the line does not count.
        public static bool HasTrailingText(List<int[]> row, int top, int bas, List<int[]> boxes)
        {
            int tall = bas - top;
            if (tall <= 0 || row == null || row.Count == 0 || boxes == null) return false;
            int right = row.Max(b => b[0] + b[2]);
            foreach (int[] b in boxes)
            {
                if (right - 1 <= b[0] && b[0] <= right + TrailingGap * tall
                    && TrailingMinHeight * tall <= b[3] && b[3] <= DigitTallMax * tall
                    && top - TrailingDrop * tall <= b[1] && b[1] < bas
                    && top + 0.5 * tall < b[1] + b[3] && b[1] + b[3] <= bas + TrailingDrop * tall) return true;
            }
            return false;
        }

        static IEnumerable<Row> RowsAtEachSize(int width, int height, byte[] ch, int threshold, double px)
        {
            byte[] mask = Mask(width, height, ch, threshold, (int)(1.2 * px * DigitScales.Max()));
            List<int[]> boxes = Components(width, height, mask);
            foreach (double sc in DigitScales) foreach (Row r in CandidateRows(width, height, mask, px * sc, boxes)) yield return r;
        }

        static double[] Features(int[,] px)
        {
            int h = px.GetLength(0), w = px.GetLength(1);
            int lo = 255, hi = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int v = px[y, x]; if (v < lo) lo = v; if (v > hi) hi = v; }
            double[] o = new double[GridW * GridH];
            int n = 0;
            for (int gy = 0; gy < GridH; gy++)
            {
                double y0 = gy * (double)h / GridH, y1 = (gy + 1) * (double)h / GridH;
                for (int gx = 0; gx < GridW; gx++)
                {
                    double x0 = gx * (double)w / GridW, x1 = (gx + 1) * (double)w / GridW;
                    double total = 0, area = 0;
                    for (int y = (int)y0; y < Math.Min(h, (int)(y1 + 0.999)); y++)
                    {
                        double wy = Math.Min(y + 1, y1) - Math.Max(y, y0);
                        for (int x = (int)x0; x < Math.Min(w, (int)(x1 + 0.999)); x++)
                        {
                            double wx = Math.Min(x + 1, x1) - Math.Max(x, x0);
                            total += wy * wx * px[y, x]; area += wy * wx;
                        }
                    }
                    o[n++] = (total / area - lo) / (hi - lo + 1e-9);
                }
            }
            double mean = o.Average(), norm = 0;
            for (int i = 0; i < o.Length; i++) { o[i] -= mean; norm += o[i] * o[i]; }
            norm = Math.Sqrt(norm); if (norm == 0) norm = 1;
            for (int i = 0; i < o.Length; i++) o[i] /= norm;
            return o;
        }

        List<KeyValuePair<double, string>> RankDigit(int[,] px)
        {
            double[] f = Features(px);
            Dictionary<string, double> best = new Dictionary<string, double>();
            foreach (var r in refs)
            {
                double s = 0; for (int i = 0; i < f.Length; i++) s += f[i] * r.Value[i];
                double cur; if (!best.TryGetValue(r.Key, out cur) || s > cur) best[r.Key] = s;
            }
            return best.Select(kv => new KeyValuePair<double, string>(kv.Value, kv.Key))
                .OrderByDescending(kv => kv.Key).ThenByDescending(kv => kv.Value, StringComparer.Ordinal).ToList();
        }

        static int[,] GlyphPixels(int width, byte[] ch, int[] box, int top, int bas, int threshold)
        {
            int c0 = -1, c1 = -1;
            for (int x = box[0]; x < box[0] + box[2]; x++)
            {
                bool any = false;
                for (int y = top; y < bas; y++) if (ch[y * width + x] >= threshold) { any = true; break; }
                if (any) { if (c0 < 0) c0 = x; c1 = x; }
            }
            if (c0 < 0 || bas <= top) return null;
            int[,] px = new int[bas - top, c1 - c0 + 1];
            for (int y = top; y < bas; y++) for (int x = c0; x <= c1; x++) px[y - top, x - c0] = ch[y * width + x];
            return px;
        }

        DigitReading ReadRow(int width, byte[] ch, Row row, int threshold)
        {
            List<List<KeyValuePair<double, string>>> options = new List<List<KeyValuePair<double, string>>>();
            foreach (int[] box in row.Boxes)
            {
                int[,] px = GlyphPixels(width, ch, box, row.Top, row.Base, threshold);
                if (px == null) return null;
                var ranked = RankDigit(px);
                if (ranked.Count == 0) return null;
                var opt = new List<KeyValuePair<double, string>>(); opt.Add(ranked[0]);
                for (int i = 1; i < Math.Min(AltCount, ranked.Count); i++) if (ranked[0].Key - ranked[i].Key <= AltMargin) opt.Add(ranked[i]);
                options.Add(opt);
            }
            double bestAnyScore = double.MinValue, bestAnyMin = 0, bestDecScore = double.MinValue;
            string bestAny = null, bestDec = null;
            int[] idx = new int[options.Count];
            while (true)
            {
                if (options[0][idx[0]].Value != "0")
                {
                    string text = ""; double sum = 0, min = double.MaxValue;
                    for (int i = 0; i < options.Count; i++) { var o = options[i][idx[i]]; text += o.Value; sum += o.Key; if (o.Key < min) min = o.Key; }
                    double score = sum / options.Count;
                    if (bestAny == null || score > bestAnyScore) { bestAny = text; bestAnyScore = score; bestAnyMin = min; }
                    int val;
                    if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out val) && Decodes(val) && (bestDec == null || score > bestDecScore)) { bestDec = text; bestDecScore = score; }
                }
                int k = options.Count - 1;
                while (k >= 0) { idx[k]++; if (idx[k] < options[k].Count) break; idx[k] = 0; k--; }
                if (k < 0) break;
            }
            string t; double sc; bool dec;
            if (bestDec != null && bestDecScore >= MinReadingScore) { t = bestDec; sc = bestDecScore; dec = true; }
            else if (bestAny != null && bestAnyMin >= MinUndecodedScore) { t = bestAny; sc = bestAnyScore; dec = false; }
            else return null;
            int x0 = row.Boxes[0][0], x1 = row.Boxes.Max(b => b[0] + b[2]);
            int split = t.Length - 3;
            DigitReading r = new DigitReading();
            r.Text = t.Substring(0, split) + "," + t.Substring(split);
            r.Value = int.Parse(t, CultureInfo.InvariantCulture);
            r.Score = sc; r.Decoded = dec;
            r.Box = new Rectangle(x0, row.Top, x1 - x0, row.Base - row.Top);
            return r;
        }

        static bool IsWhite(int width, byte[] ch, byte[] green, byte[] blue, Row row, int threshold)
        {
            int x0 = row.Boxes[0][0], x1 = row.Boxes.Max(b => b[0] + b[2]);
            int inked = 0, white = 0;
            for (int y = row.Top; y < row.Base; y++)
            {
                int line = y * width;
                for (int x = x0; x < x1; x++)
                {
                    int r = ch[line + x];
                    if (r < threshold) continue;
                    inked++;
                    int lo = Math.Max(0, x - FringePx), hi = Math.Min(width, x + FringePx + 1);
                    double need = WhiteLevel * r;
                    int mg = 0, mb = 0;
                    for (int xx = lo; xx < hi; xx++) { if (green[line + xx] > mg) mg = green[line + xx]; if (blue[line + xx] > mb) mb = blue[line + xx]; }
                    if (mg >= need && mb >= need) white++;
                }
            }
            return inked > 0 && white >= MinWhiteFraction * inked;
        }
    }
}
