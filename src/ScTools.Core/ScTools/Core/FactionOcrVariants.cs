using System;
using System.Collections.Generic;

namespace ScTools.Core;

/// <summary>How a header crop is prepared before it is sent to OCR.</summary>
public enum OcrCropStyle
{
    /// <summary>2x upscale, grayscale, threshold at 130 to black text on white (the 3.1.1 crop).</summary>
    Upscale2xBlackOnWhite,
    /// <summary>2x upscale of the inverted threshold (white text on black).</summary>
    Upscale2xWhiteOnBlack,
    /// <summary>Native size, grayscale, no threshold.</summary>
    NativeGray,
    /// <summary>Native size, inverted grayscale (light text becomes dark text).</summary>
    NativeGrayInverted,
    /// <summary>75% size, grayscale.</summary>
    Downscale075Gray,
    /// <summary>50% size, grayscale.</summary>
    Downscale050Gray
}

public sealed class OcrHeaderVariant
{
    public string Name { get; set; } = "";
    public (int X, int Y, int W, int H) Rect { get; set; }
    public OcrCropStyle Style { get; set; }
}

/// <summary>
/// Header crop variants for the Delphi faction-name OCR, and the rule that picks the first
/// variant whose OCR text matches a faction. Windows OCR returned an empty string for the
/// single 2x black-on-white header crop in 3.1.1, so several preparations are tried in order.
/// </summary>
public static class FactionOcrVariants
{
    public static List<OcrHeaderVariant> HeaderVariants(int width, int height)
    {
        var list = new List<OcrHeaderVariant>();
        var baseRect = DelphiScreenshotScanner.GetFactionHeaderCropRect(width, height);
        var (vx, vy, vw, vh) = DelphiScreenshotScanner.ComputeViewport16x9(width, height);
        bool uw = DelphiScreenshotScanner.IsUltrawide(width, height);

        // Taller crop: on ultrawide screenshots the header text can extend below the 0.048 band.
        double extra = uw ? 0.014 : 0.008;
        var taller = baseRect;
        taller.H = Math.Min(height - taller.Y, baseRect.H + (int)Math.Round(vh * extra));

        // Wider crop: a little more room left and right.
        int dx = (int)Math.Round(vw * 0.03);
        int wx = Math.Max(0, baseRect.X - dx);
        var wider = (wx, baseRect.Y, Math.Min(width - wx, baseRect.W + (baseRect.X - wx) + dx), taller.H);

        // Slightly tighter crop: trims the edges where neighbouring UI can bleed in.
        int tx = (int)Math.Round(baseRect.W * 0.02);
        var tighter = (baseRect.X + tx, baseRect.Y, Math.Max(1, baseRect.W - 2 * tx), baseRect.H);

        list.Add(new OcrHeaderVariant { Name = "2x black-on-white", Rect = baseRect, Style = OcrCropStyle.Upscale2xBlackOnWhite });
        list.Add(new OcrHeaderVariant { Name = "native grayscale", Rect = taller, Style = OcrCropStyle.NativeGray });
        list.Add(new OcrHeaderVariant { Name = "native inverted grayscale", Rect = taller, Style = OcrCropStyle.NativeGrayInverted });
        list.Add(new OcrHeaderVariant { Name = "taller 2x black-on-white", Rect = taller, Style = OcrCropStyle.Upscale2xBlackOnWhite });
        list.Add(new OcrHeaderVariant { Name = "0.75x grayscale", Rect = taller, Style = OcrCropStyle.Downscale075Gray });
        list.Add(new OcrHeaderVariant { Name = "0.5x grayscale", Rect = taller, Style = OcrCropStyle.Downscale050Gray });
        list.Add(new OcrHeaderVariant { Name = "2x inverted", Rect = taller, Style = OcrCropStyle.Upscale2xWhiteOnBlack });
        list.Add(new OcrHeaderVariant { Name = "wider native grayscale", Rect = wider, Style = OcrCropStyle.NativeGray });
        list.Add(new OcrHeaderVariant { Name = "tighter 2x black-on-white", Rect = tighter, Style = OcrCropStyle.Upscale2xBlackOnWhite });
        return list;
    }

    /// <summary>
    /// Picks the first variant whose text matches a faction. Returns the faction (or null) and
    /// the index of the variant used (-1 when none matched). Empty texts are skipped.
    /// </summary>
    public static RepFaction PickMatch(RepContractsDb db, IList<string> headerTexts, string subHeaderText, out int variantIndex)
    {
        variantIndex = -1;
        if (db == null || headerTexts == null) return null;
        for (int i = 0; i < headerTexts.Count; i++)
        {
            string t = headerTexts[i];
            if (string.IsNullOrWhiteSpace(t)) continue;
            var f = RepDb.MatchFactionByText(db, t, subHeaderText);
            if (f != null)
            {
                variantIndex = i;
                return f;
            }
        }
        return null;
    }

    /// <summary>Short summary of every variant's raw OCR text for the scan log.</summary>
    public static string DescribeTexts(IList<string> names, IList<string> texts)
    {
        var parts = new List<string>();
        for (int i = 0; i < texts.Count; i++)
        {
            string n = names != null && i < names.Count ? names[i] : ("v" + i);
            parts.Add(n + "='" + (texts[i] ?? "") + "'");
        }
        return string.Join("; ", parts);
    }
}
