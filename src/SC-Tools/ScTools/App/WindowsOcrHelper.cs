using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using ScTools.Core;

namespace ScTools.App;

public static class WindowsOcrHelper
{
    public static byte[] BitmapToRgb24(Bitmap source, out int width, out int height)
    {
        width = source.Width;
        height = source.Height;
        using var bgr = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bgr))
        {
            g.DrawImage(source, 0, 0, width, height);
        }

        var rect = new Rectangle(0, 0, width, height);
        var data = bgr.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            byte[] raw = new byte[stride * height];
            Marshal.Copy(data.Scan0, raw, 0, raw.Length);

            byte[] rgb = new byte[width * height * 3];
            for (int y = 0; y < height; y++)
            {
                int srcRow = y * stride;
                int dstRow = y * width * 3;
                for (int x = 0; x < width; x++)
                {
                    int s = srcRow + x * 3;
                    int d = dstRow + x * 3;
                    rgb[d] = raw[s + 2];
                    rgb[d + 1] = raw[s + 1];
                    rgb[d + 2] = raw[s];
                }
            }
            return rgb;
        }
        finally
        {
            bgr.UnlockBits(data);
        }
    }

    /// <summary>3.1.1 crop: 2x upscale, black text on white. Kept as the first header variant and for the sub-header.</summary>
    public static Bitmap CreateOcrCropBitmap(Bitmap source, (int X, int Y, int W, int H) r)
    {
        return CreateOcrVariantBitmap(source, r, OcrCropStyle.Upscale2xBlackOnWhite);
    }

    public static Bitmap CreateOcrVariantBitmap(Bitmap source, (int X, int Y, int W, int H) r, OcrCropStyle style)
    {
        double scale = 1.0;
        switch (style)
        {
            case OcrCropStyle.Upscale2xBlackOnWhite:
            case OcrCropStyle.Upscale2xWhiteOnBlack:
                scale = 2.0;
                break;
            case OcrCropStyle.Downscale075Gray:
                scale = 0.75;
                break;
            case OcrCropStyle.Downscale050Gray:
                scale = 0.5;
                break;
        }
        int x0 = Math.Max(0, Math.Min(source.Width - 1, r.X));
        int y0 = Math.Max(0, Math.Min(source.Height - 1, r.Y));
        int cw = Math.Max(1, Math.Min(source.Width - x0, r.W));
        int ch = Math.Max(1, Math.Min(source.Height - y0, r.H));
        int sw = Math.Max(1, (int)Math.Round(cw * scale));
        int sh = Math.Max(1, (int)Math.Round(ch * scale));

        // White border around the text: OCR engines read isolated lines better with some margin.
        int pad = Math.Max(8, sh / 3);
        int outW = sw + 2 * pad;
        int outH = sh + 2 * pad;
        var output = new Bitmap(outW, outH, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(output))
        {
            g.Clear(Color.White);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            g.DrawImage(source, new Rectangle(pad, pad, sw, sh), new Rectangle(x0, y0, cw, ch), GraphicsUnit.Pixel);
        }

        var lockRect = new Rectangle(0, 0, outW, outH);
        var data = output.LockBits(lockRect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            byte[] buf = new byte[stride * outH];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < outH; y++)
            {
                int row = y * stride;
                for (int x = 0; x < outW; x++)
                {
                    int p = row + x * 3;
                    bool border = x < pad || y < pad || x >= pad + sw || y >= pad + sh;
                    byte val;
                    if (border)
                    {
                        // Match the border to the crop background so inverted crops are not framed by a bright edge.
                        val = style == OcrCropStyle.Upscale2xWhiteOnBlack ? (byte)0 : (byte)255;
                    }
                    else
                    {
                        int lum = (buf[p + 2] * 30 + buf[p + 1] * 59 + buf[p] * 11) / 100;
                        switch (style)
                        {
                            case OcrCropStyle.Upscale2xBlackOnWhite:
                                val = lum > 130 ? (byte)0 : (byte)255;
                                break;
                            case OcrCropStyle.Upscale2xWhiteOnBlack:
                                val = lum > 130 ? (byte)255 : (byte)0;
                                break;
                            case OcrCropStyle.NativeGrayInverted:
                                val = (byte)(255 - lum);
                                break;
                            default:
                                val = (byte)lum;
                                break;
                        }
                    }
                    buf[p] = val;
                    buf[p + 1] = val;
                    buf[p + 2] = val;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally
        {
            output.UnlockBits(data);
        }
        return output;
    }

    public static Bitmap CreateOcrHeaderBitmap(Bitmap source)
    {
        return CreateOcrCropBitmap(source, DelphiScreenshotScanner.GetFactionHeaderCropRect(source.Width, source.Height));
    }

    public static Bitmap CreateOcrSubHeaderBitmap(Bitmap source)
    {
        return CreateOcrCropBitmap(source, DelphiScreenshotScanner.GetSubHeaderCropRect(source.Width, source.Height));
    }

    /// <summary>Set by the Rep tab from settings: save every OCR crop to a debug folder.</summary>
    public static bool SaveDebugCrops { get; set; }

    /// <summary>Folder used when SaveDebugCrops is on.</summary>
    public static string DebugCropFolder { get; set; } = "";

    private sealed class ScanWork
    {
        public DelphiScanResult Scan;
        public List<string> VariantNames = new List<string>();
        public List<string> VariantPaths = new List<string>();
        public string SubPath = "";
        public string DebugDir = "";
    }

    public static Task<List<DelphiScanResult>> ScanFilesAsync(IReadOnlyList<string> files, RepContractsDb db)
    {
        return Task.Run(() => ScanFilesSync(files, db));
    }

    public static Task<DelphiScanResult> ScanImageAsync(Image img, string sourceName, RepContractsDb db)
    {
        return Task.Run(() =>
        {
            using var bmp = new Bitmap(img);
            byte[] rgb = BitmapToRgb24(bmp, out int w, out int h);
            var scan = DelphiScreenshotScanner.AnalyzeRgb24(rgb, w, h);
            scan.SourceFile = sourceName ?? "Clipboard";
            if (!scan.Success)
                return scan;

            string tempDir = Path.Combine(Path.GetTempPath(), "sc-tools-ocr-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var paths = new List<string>();
                var work = PrepareCrops(bmp, scan, tempDir, 0, paths);
                var batch = RunWindowsOcrBatch(paths);
                ApplyOcr(work, batch, db, allowFileNameFallback: false);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
            return scan;
        });
    }

    private static List<DelphiScanResult> ScanFilesSync(IReadOnlyList<string> files, RepContractsDb db)
    {
        var results = new List<DelphiScanResult>();
        if (files == null || files.Count == 0) return results;

        string tempDir = Path.Combine(Path.GetTempPath(), "sc-tools-ocr-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var cropPaths = new List<string>();
            var work = new List<ScanWork>();

            for (int i = 0; i < files.Count; i++)
            {
                string file = files[i];
                try
                {
                    using var bmp = new Bitmap(file);
                    byte[] rgb = BitmapToRgb24(bmp, out int w, out int h);
                    var scan = DelphiScreenshotScanner.AnalyzeRgb24(rgb, w, h);
                    scan.SourceFile = Path.GetFileName(file);
                    results.Add(scan);

                    if (scan.Success)
                        work.Add(PrepareCrops(bmp, scan, tempDir, i, cropPaths));
                }
                catch (Exception ex)
                {
                    results.Add(new DelphiScanResult
                    {
                        Success = false,
                        SourceFile = Path.GetFileName(file),
                        Error = "Could not open image: " + ex.Message
                    });
                }
            }

            if (cropPaths.Count > 0)
            {
                var batch = RunWindowsOcrBatch(cropPaths);
                foreach (var item in work)
                    ApplyOcr(item, batch, db, allowFileNameFallback: true);
            }
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
        return results;
    }

    private static string SafeName(string s)
    {
        if (string.IsNullOrEmpty(s)) return "image";
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');
        return Path.GetFileNameWithoutExtension(s);
    }

    private static ScanWork PrepareCrops(Bitmap bmp, DelphiScanResult scan, string tempDir, int index, List<string> paths)
    {
        var work = new ScanWork { Scan = scan };
        if (SaveDebugCrops && !string.IsNullOrWhiteSpace(DebugCropFolder))
        {
            try
            {
                work.DebugDir = Path.Combine(DebugCropFolder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + index + "_" + SafeName(scan.SourceFile));
                Directory.CreateDirectory(work.DebugDir);
                bmp.Save(Path.Combine(work.DebugDir, "source.png"), ImageFormat.Png);
            }
            catch (Exception ex)
            {
                scan.OcrError = "Could not save debug crops: " + ex.Message;
                work.DebugDir = "";
            }
        }

        var variants = FactionOcrVariants.HeaderVariants(bmp.Width, bmp.Height);
        for (int v = 0; v < variants.Count; v++)
        {
            string p = Path.Combine(tempDir, "hdr_" + index + "_v" + v + ".png");
            using (var crop = CreateOcrVariantBitmap(bmp, variants[v].Rect, variants[v].Style))
            {
                crop.Save(p, ImageFormat.Png);
                if (work.DebugDir != "")
                {
                    try { crop.Save(Path.Combine(work.DebugDir, "header_v" + v + "_" + variants[v].Name.Replace(' ', '_').Replace('.', '_') + ".png"), ImageFormat.Png); } catch { }
                }
            }
            work.VariantNames.Add(variants[v].Name);
            work.VariantPaths.Add(p);
            paths.Add(p);
        }

        work.SubPath = Path.Combine(tempDir, "sub_" + index + ".png");
        using (var sub = CreateOcrSubHeaderBitmap(bmp))
        {
            sub.Save(work.SubPath, ImageFormat.Png);
            if (work.DebugDir != "")
            {
                try { sub.Save(Path.Combine(work.DebugDir, "subheader.png"), ImageFormat.Png); } catch { }
            }
        }
        paths.Add(work.SubPath);
        return work;
    }

    private static void ApplyOcr(ScanWork work, OcrBatchResult batch, RepContractsDb db, bool allowFileNameFallback)
    {
        var scan = work.Scan;
        var texts = new List<string>();
        foreach (string p in work.VariantPaths)
        {
            batch.Texts.TryGetValue(p, out string t);
            texts.Add(t ?? "");
        }
        batch.Texts.TryGetValue(work.SubPath, out string ocrSub);
        scan.RawOcrSubHeader = ocrSub ?? "";
        scan.RawOcrHeader = texts.Count > 0 ? texts[0] : "";
        scan.OcrVariants = FactionOcrVariants.DescribeTexts(work.VariantNames, texts);
        if (!string.IsNullOrEmpty(batch.Error))
            scan.OcrError = string.IsNullOrEmpty(scan.OcrError) ? batch.Error : (scan.OcrError + "; " + batch.Error);

        var f = FactionOcrVariants.PickMatch(db, texts, scan.RawOcrSubHeader, out int vi);
        if (f != null)
        {
            scan.MatchedFactionId = f.Id;
            scan.MatchedFactionName = f.Name;
            scan.OcrVariantUsed = work.VariantNames[vi];
            if (!string.IsNullOrWhiteSpace(texts[vi]))
                scan.RawOcrHeader = texts[vi];
        }
        else
        {
            // Show whatever text any variant read, so the log is not blank when only a later variant saw something.
            foreach (string t in texts)
            {
                if (!string.IsNullOrWhiteSpace(t)) { scan.RawOcrHeader = t; break; }
            }
        }

        if (allowFileNameFallback && string.IsNullOrEmpty(scan.MatchedFactionId) && !string.IsNullOrEmpty(scan.SourceFile))
        {
            string stem = Path.GetFileNameWithoutExtension(scan.SourceFile);
            var ff = RepDb.MatchFactionByText(db, stem, scan.RawOcrSubHeader);
            if (ff != null)
            {
                scan.MatchedFactionId = ff.Id;
                scan.MatchedFactionName = ff.Name;
                scan.OcrVariantUsed = "file name";
            }
        }

        if (work.DebugDir != "")
        {
            try
            {
                var lines = new List<string>
                {
                    "source: " + scan.SourceFile,
                    "sub-header OCR: '" + scan.RawOcrSubHeader + "'",
                    "header variants: " + scan.OcrVariants,
                    "matched: " + (scan.MatchedFactionName ?? "") + (string.IsNullOrEmpty(scan.OcrVariantUsed) ? "" : " (via " + scan.OcrVariantUsed + ")"),
                    "OCR error: " + (scan.OcrError ?? "")
                };
                File.WriteAllLines(Path.Combine(work.DebugDir, "ocr-results.txt"), lines, Encoding.UTF8);
            }
            catch { }
        }
    }

    public sealed class OcrBatchResult
    {
        public Dictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string Error = "";
    }

    private static void AddError(OcrBatchResult r, string msg)
    {
        if (string.IsNullOrWhiteSpace(msg)) return;
        msg = msg.Trim();
        if (r.Error.Length > 0) r.Error += "; ";
        r.Error += msg;
    }

    private static OcrBatchResult RunWindowsOcrBatch(List<string> imagePaths)
    {
        var result = new OcrBatchResult();
        if (imagePaths == null || imagePaths.Count == 0)
            return result;

        string listFile = Path.Combine(Path.GetTempPath(), "sctools-ocr-list-" + Guid.NewGuid().ToString("N") + ".txt");
        string scriptFile = Path.Combine(Path.GetTempPath(), "sctools-ocr-run-" + Guid.NewGuid().ToString("N") + ".ps1");
        try
        {
            File.WriteAllLines(listFile, imagePaths, Encoding.UTF8);

            string ps = WindowsOcrScript.Build();
            File.WriteAllText(scriptFile, ps, new UTF8Encoding(true));

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + scriptFile + "\" -ListPath \"" + listFile + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            Process proc;
            try
            {
                proc = Process.Start(psi);
            }
            catch (Exception ex)
            {
                AddError(result, "Could not start powershell.exe for Windows OCR: " + ex.Message);
                return result;
            }
            if (proc == null)
            {
                AddError(result, "Could not start powershell.exe for Windows OCR.");
                return result;
            }
            using (proc)
            {
                var errTask = proc.StandardError.ReadToEndAsync();
                string stdout = proc.StandardOutput.ReadToEnd();
                int timeoutMs = Math.Min(240000, 20000 + 400 * imagePaths.Count);
                if (!proc.WaitForExit(timeoutMs))
                {
                    try { proc.Kill(); } catch { }
                    AddError(result, "Windows OCR timed out after " + (timeoutMs / 1000) + " s.");
                }
                string stderr = "";
                try { stderr = errTask.Result ?? ""; } catch { }

                int fileErrors = 0;
                string firstFileError = "";
                foreach (string line in stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line.StartsWith("#SCT-OCR-ERROR\t", StringComparison.Ordinal))
                    {
                        AddError(result, line.Substring("#SCT-OCR-ERROR\t".Length));
                        continue;
                    }
                    if (line.StartsWith("#SCT-OCR-INFO\t", StringComparison.Ordinal))
                        continue;
                    if (line.StartsWith("#SCT-OCR-FILE-ERROR\t", StringComparison.Ordinal))
                    {
                        fileErrors++;
                        if (firstFileError == "")
                        {
                            var bits = line.Split('\t');
                            firstFileError = bits.Length > 2 ? bits[2] : "unknown error";
                        }
                        continue;
                    }
                    int tab = line.IndexOf('\t');
                    if (tab > 0)
                    {
                        string path = line.Substring(0, tab).Trim();
                        string text = line.Substring(tab + 1).Trim();
                        result.Texts[path] = text;
                    }
                }
                if (fileErrors > 0)
                    AddError(result, fileErrors + " crop(s) failed OCR: " + firstFileError);
                if (proc.HasExited && proc.ExitCode != 0 && result.Error.Length == 0)
                    AddError(result, "PowerShell OCR script exited with code " + proc.ExitCode + (string.IsNullOrWhiteSpace(stderr) ? "" : ": " + stderr.Trim()));
                else if (!string.IsNullOrWhiteSpace(stderr) && result.Texts.Count == 0 && result.Error.Length == 0)
                    AddError(result, "PowerShell OCR error: " + stderr.Trim().Split('\n')[0]);
                if (result.Texts.Count == 0 && result.Error.Length == 0)
                    AddError(result, "Windows OCR returned no results.");
            }
        }
        catch (Exception ex)
        {
            AddError(result, "Windows OCR failed: " + ex.Message);
        }
        finally
        {
            try { if (File.Exists(listFile)) File.Delete(listFile); } catch { }
            try { if (File.Exists(scriptFile)) File.Delete(scriptFile); } catch { }
        }
        return result;
    }
}
