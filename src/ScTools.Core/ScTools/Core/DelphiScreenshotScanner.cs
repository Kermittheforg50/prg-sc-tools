using System;
using System.Collections.Generic;

namespace ScTools.Core;

public static class DelphiScreenshotScanner
{
    // Calibrated on 35 Star Citizen Alpha 5.0 mobiGlas Delphi screenshots:
    // 14 at 1920x1080 (16:9) and 21 at 3440x1440 (21:9 ultrawide).
    // Coordinates are normalized to the centered 16:9 viewport; ultrawide shifts vertically up by ~1.9%.
    private static readonly (double X0, double X1)[] ColBands =
    {
        (0.348, 0.476),
        (0.478, 0.604),
        (0.605, 0.730),
        (0.729, 0.856)
    };

    // Calibrated 100% progress bar track width as a fraction of tile width (0.215 .. 0.789 => 0.574)
    private const double TrackStartRel = 0.215;
    private const double TrackWidthRel = 0.574;
    private const double UltrawideVerticalShift = -0.019;

    public static bool IsMintGreen(byte r, byte g, byte b)
    {
        return g >= 165 && (g - r) >= 45 && b >= 110 && r <= 155;
    }

    public static bool IsCompletedGlow(byte r, byte g, byte b)
    {
        return (g >= 165 && (g - r) >= 40 && b >= 110 && r <= 165) ||
               (g >= 200 && b >= 185 && r >= 150 && (g - r) >= 15);
    }

    public static bool IsUltrawide(int width, int height)
    {
        double aspect = (double)width / Math.Max(1, height);
        return aspect > (16.0 / 9.0) + 0.08;
    }

    public static (int Vx, int Vy, int Vw, int Vh) ComputeViewport16x9(int width, int height)
    {
        const double target = 16.0 / 9.0;
        if (IsUltrawide(width, height))
        {
            int vw = (int)Math.Round(height * target);
            int vx = (width - vw) / 2;
            return (vx, 0, vw, height);
        }
        return (0, 0, width, height);
    }

    public static (int X, int Y, int W, int H) GetFactionHeaderCropRect(int width, int height)
    {
        var (vx, vy, vw, vh) = ComputeViewport16x9(width, height);
        double yShift = IsUltrawide(width, height) ? UltrawideVerticalShift : 0.0;
        int x = vx + (int)Math.Round(vw * 0.355);
        int y = vy + (int)Math.Round(vh * (0.160 + yShift));
        int w = (int)Math.Round(vw * 0.465);
        int h = (int)Math.Round(vh * 0.048);
        x = Clamp(x, 0, width - 1);
        y = Clamp(y, 0, height - 1);
        w = Clamp(w, 1, width - x);
        h = Clamp(h, 1, height - y);
        return (x, y, w, h);
    }

    public static (int X, int Y, int W, int H) GetSubHeaderCropRect(int width, int height)
    {
        var (vx, vy, vw, vh) = ComputeViewport16x9(width, height);
        double yShift = IsUltrawide(width, height) ? UltrawideVerticalShift : 0.0;
        int x = vx + (int)Math.Round(vw * 0.350);
        int y = vy + (int)Math.Round(vh * (0.268 + yShift));
        int w = (int)Math.Round(vw * 0.280);
        int h = (int)Math.Round(vh * 0.045);
        x = Clamp(x, 0, width - 1);
        y = Clamp(y, 0, height - 1);
        w = Clamp(w, 1, width - x);
        h = Clamp(h, 1, height - y);
        return (x, y, w, h);
    }

    public static DelphiScanResult AnalyzeRgb24(byte[] rgb24, int width, int height)
    {
        var res = new DelphiScanResult();
        if (rgb24 == null || width < 320 || height < 240 || rgb24.Length < width * height * 3)
        {
            res.Error = "Image is too small or invalid.";
            return res;
        }

        var (vx, vy, vw, vh) = ComputeViewport16x9(width, height);
        int bandPx = Math.Max(6, (int)Math.Round(vh * 0.017));
        int sideThreshold = Math.Max(10, (int)Math.Round(vw * 0.015));

        // Step 1: Border-component tile detection over the full tile grid region (covers both 16:9 and 21:9 vertical shifts)
        int rx0 = Clamp(vx + (int)(vw * 0.34), 0, width - 1);
        int rx1 = Clamp(vx + (int)(vw * 0.87), rx0 + 1, width);
        int ry0 = Clamp(vy + (int)(vh * 0.29), 0, height - 1);
        int ry1 = Clamp(vy + (int)(vh * 0.79), ry0 + 1, height);

        int cw = rx1 - rx0;
        int ch = ry1 - ry0;
        int sw = Math.Max(1, cw / 2);
        int sh = Math.Max(1, ch / 2);

        // 2x OR-downsampled mint map so 1px thin borders never break
        byte[] grid = new byte[sw * sh];
        for (int sy = 0; sy < sh; sy++)
        {
            int yBase = ry0 + sy * 2;
            int yMax = Math.Min(ry1, yBase + 2);
            int dstRow = sy * sw;
            for (int sx = 0; sx < sw; sx++)
            {
                int xBase = rx0 + sx * 2;
                int xMax = Math.Min(rx1, xBase + 2);
                bool hit = false;
                for (int py = yBase; py < yMax && !hit; py++)
                {
                    int rowOff = py * width * 3;
                    for (int px = xBase; px < xMax; px++)
                    {
                        int off = rowOff + px * 3;
                        if (IsMintGreen(rgb24[off], rgb24[off + 1], rgb24[off + 2]))
                        {
                            hit = true;
                            break;
                        }
                    }
                }
                if (hit) grid[dstRow + sx] = 1;
            }
        }

        // 2x-coarser dilated map (4px per cell, 3x3 dilation) bridges small corner gaps in tile borders
        int dw = (sw + 1) / 2;
        int dh = (sh + 1) / 2;
        byte[] dgrid = new byte[dw * dh];
        for (int sy = 0; sy < sh; sy++)
        {
            int dy = sy / 2;
            int srcRow = sy * sw;
            for (int sx = 0; sx < sw; sx++)
            {
                if (grid[srcRow + sx] == 0) continue;
                int dx = sx / 2;
                for (int oy = -1; oy <= 1; oy++)
                {
                    int ny = dy + oy;
                    if (ny < 0 || ny >= dh) continue;
                    int dstRow = ny * dw;
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        int nx = dx + ox;
                        if (nx >= 0 && nx < dw)
                            dgrid[dstRow + nx] = 1;
                    }
                }
            }
        }

        // BFS connected components
        byte[] dvis = new byte[dw * dh];
        var comps = new List<(int Count, double Nx0, double Ny0, double Nx1, double Ny1, double Bw, double Bh)>();
        var queue = new Queue<int>();

        for (int y = 0; y < dh; y++)
        {
            for (int x = 0; x < dw; x++)
            {
                int start = y * dw + x;
                if (dgrid[start] == 0 || dvis[start] != 0) continue;
                dvis[start] = 1;
                queue.Clear();
                queue.Enqueue(start);
                int minX = x, maxX = x, minY = y, maxY = y, cnt = 0;
                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    int cx = cur % dw;
                    int cy = cur / dw;
                    cnt++;
                    if (cx < minX) minX = cx;
                    if (cx > maxX) maxX = cx;
                    if (cy < minY) minY = cy;
                    if (cy > maxY) maxY = cy;

                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int ny = cy + oy;
                        if (ny < 0 || ny >= dh) continue;
                        int nRow = ny * dw;
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = cx + ox;
                            if (nx < 0 || nx >= dw) continue;
                            int ni = nRow + nx;
                            if (dgrid[ni] != 0 && dvis[ni] == 0)
                            {
                                dvis[ni] = 1;
                                queue.Enqueue(ni);
                            }
                        }
                    }
                }

                double nx0 = (rx0 + minX * 4 - vx) / (double)vw;
                double nx1 = (rx0 + (maxX + 1) * 4 - vx) / (double)vw;
                double ny0 = (ry0 + minY * 4 - vy) / (double)vh;
                double ny1 = (ry0 + (maxY + 1) * 4 - vy) / (double)vh;
                comps.Add((cnt, nx0, ny0, nx1, ny1, nx1 - nx0, ny1 - ny0));
            }
        }

        comps.Sort((a, b) => b.Count.CompareTo(a.Count));

        // Verify candidate tile-sized border components at full resolution
        bool foundActive = false;
        int bestRow = -1, bestCol = -1, bestTile = -1, bestSides = 0, bestTotal = 0;
        int tx0 = 0, ty0 = 0, tx1 = 0, ty1 = 0;

        foreach (var comp in comps)
        {
            if (comp.Bw < 0.090 || comp.Bw > 0.160 || comp.Bh < 0.170 || comp.Bh > 0.265)
                continue;

            int fx0 = Clamp(vx + (int)(comp.Nx0 * vw) - 4, 0, width - 1);
            int fx1 = Clamp(vx + (int)(comp.Nx1 * vw) + 4, fx0 + 1, width);
            int fy0 = Clamp(vy + (int)(comp.Ny0 * vh) - 4, 0, height - 1);
            int fy1 = Clamp(vy + (int)(comp.Ny1 * vh) + 4, fy0 + 1, height);

            int cTx0 = fx1, cTx1 = fx0, cTy0 = fy1, cTy1 = fy0;
            int topCnt = 0, botCnt = 0, lftCnt = 0, rgtCnt = 0;

            for (int y = fy0; y < fy1; y++)
            {
                bool nearTop = (y - fy0) < bandPx;
                bool nearBot = (fy1 - y) <= bandPx;
                bool nearY = nearTop || nearBot;
                int rowOff = y * width * 3;
                for (int x = fx0; x < fx1; x++)
                {
                    bool nearLft = (x - fx0) < bandPx;
                    bool nearRgt = (fx1 - x) <= bandPx;
                    if (!nearY && !nearLft && !nearRgt)
                        continue;
                    int off = rowOff + x * 3;
                    if (IsMintGreen(rgb24[off], rgb24[off + 1], rgb24[off + 2]))
                    {
                        if (x < cTx0) cTx0 = x;
                        if (x > cTx1) cTx1 = x;
                        if (y < cTy0) cTy0 = y;
                        if (y > cTy1) cTy1 = y;
                        if (nearTop) topCnt++;
                        if (nearBot) botCnt++;
                        if (nearLft) lftCnt++;
                        if (nearRgt) rgtCnt++;
                    }
                }
            }

            int sides = 0;
            if (topCnt >= sideThreshold) sides++;
            if (botCnt >= sideThreshold) sides++;
            if (lftCnt >= sideThreshold) sides++;
            if (rgtCnt >= sideThreshold) sides++;

            if (sides >= 3 && (cTx1 - cTx0) > 20 && (cTy1 - cTy0) > 20)
            {
                double cx = (comp.Nx0 + comp.Nx1) * 0.5;
                double cy = (comp.Ny0 + comp.Ny1) * 0.5;
                int col = 0;
                double bestDist = double.MaxValue;
                for (int c = 0; c < 4; c++)
                {
                    double center = (ColBands[c].X0 + ColBands[c].X1) * 0.5;
                    double d = Math.Abs(cx - center);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        col = c;
                    }
                }
                int row = cy < 0.525 ? 0 : 1;

                foundActive = true;
                bestRow = row;
                bestCol = col;
                bestTile = row * 4 + col;
                bestSides = sides;
                bestTotal = topCnt + botCnt + lftCnt + rgtCnt;
                tx0 = cTx0;
                ty0 = cTy0;
                tx1 = cTx1;
                ty1 = cTy1;
                break;
            }
        }

        // Determine effective vertical shift (inferred from active tile, or aspect-based for borderless screens)
        double yShift;
        if (foundActive)
        {
            double expectedY0 = bestRow == 0 ? 0.324 : 0.550;
            double actualY0 = (ty0 - vy) / (double)vh;
            yShift = actualY0 - expectedY0;
        }
        else
        {
            yShift = IsUltrawide(width, height) ? UltrawideVerticalShift : 0.0;
        }

        // Count completed tiles (bright mint/glow icons in upper-middle of each of the 8 tile slots)
        var rowBands = new (double Y0, double Y1)[]
        {
            (0.324 + yShift, 0.532 + yShift),
            (0.550 + yShift, 0.764 + yShift)
        };
        int completedThresh = Math.Max(20, (int)Math.Round((vw / 1920.0) * (vh / 1080.0) * 35.0));
        int completedTiles = 0;
        int highestCompletedTile = -1;

        for (int ri = 0; ri < 2; ri++)
        {
            for (int ci = 0; ci < 4; ci++)
            {
                int idx = ri * 4 + ci;
                if (foundActive && idx == bestTile)
                    continue;
                int x0 = Clamp(vx + (int)Math.Round(ColBands[ci].X0 * vw), 0, width - 1);
                int x1 = Clamp(vx + (int)Math.Round(ColBands[ci].X1 * vw), x0 + 1, width);
                int y0 = Clamp(vy + (int)Math.Round(rowBands[ri].Y0 * vh), 0, height - 1);
                int y1 = Clamp(vy + (int)Math.Round(rowBands[ri].Y1 * vh), y0 + 1, height);

                int ix0 = x0 + (int)((x1 - x0) * 0.25);
                int ix1 = x0 + (int)((x1 - x0) * 0.75);
                int iy0 = y0 + (int)((y1 - y0) * 0.14);
                int iy1 = y0 + (int)((y1 - y0) * 0.50);

                int glowCnt = 0;
                for (int y = iy0; y < iy1; y += 2)
                {
                    int rowOff = y * width * 3;
                    for (int x = ix0; x < ix1; x += 2)
                    {
                        int off = rowOff + x * 3;
                        if (IsCompletedGlow(rgb24[off], rgb24[off + 1], rgb24[off + 2]))
                            glowCnt++;
                    }
                }
                if (glowCnt >= completedThresh)
                {
                    completedTiles++;
                    if (idx > highestCompletedTile)
                        highestCompletedTile = idx;
                }
            }
        }

        // Case A: Active tile border detected (works for 8-tile, 7-tile, 6-tile, and 3-tile Wikelo layouts)
        if (foundActive)
        {
            int tw = Math.Max(1, tx1 - tx0);
            int th = Math.Max(1, ty1 - ty0);

            int barY0 = Clamp(ty0 + (int)Math.Round(th * 0.54), 0, height - 1);
            int barY1 = Clamp(ty0 + (int)Math.Round(th * 0.70), barY0 + 1, height);
            int barX0 = Clamp(tx0 + (int)Math.Round(tw * 0.14), 0, width - 1);
            int barX1 = Clamp(tx0 + (int)Math.Round(tw * 0.86), barX0 + 1, width);

            int bestBarRow = -1;
            int bestBarCnt = 0;
            int bestMinX = barX1;
            int bestMaxX = barX0;

            for (int y = barY0; y < barY1; y++)
            {
                int cnt = 0;
                int minX = barX1;
                int maxX = barX0;
                int rowOff = y * width * 3;
                for (int x = barX0; x < barX1; x++)
                {
                    int off = rowOff + x * 3;
                    if (IsMintGreen(rgb24[off], rgb24[off + 1], rgb24[off + 2]))
                    {
                        cnt++;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                    }
                }
                if (cnt > bestBarCnt)
                {
                    bestBarCnt = cnt;
                    bestBarRow = y;
                    bestMinX = minX;
                    bestMaxX = maxX;
                }
            }

            double pct = 0.0;
            if (bestBarRow >= 0 && bestBarCnt >= 2)
            {
                double relX0 = (bestMinX - tx0) / (double)tw;
                double relX1 = (bestMaxX - tx0) / (double)tw;
                if (relX0 < 0.34 && relX1 > TrackStartRel)
                {
                    pct = ((relX1 - TrackStartRel) / TrackWidthRel) * 100.0;
                    pct = Math.Max(0.0, Math.Min(100.0, pct));
                }
            }

            res.Success = true;
            res.ScanState = "Active";
            res.ActiveTileIndex = bestTile;
            res.ActiveTileRow = bestRow;
            res.ActiveTileCol = bestCol;
            res.BorderSidesDetected = bestSides;
            res.BorderPixelCount = bestTotal;
            res.ProgressPct = Math.Round(pct, 1);
            res.CompletedTilesDetected = completedTiles;
            res.TileX0 = tx0;
            res.TileY0 = ty0;
            res.TileX1 = tx1;
            res.TileY1 = ty1;
            return res;
        }

        // Case B: Maxed-out faction (no active border, >= 3 completed glowing tiles, e.g. Covalex Hauling)
        if (completedTiles >= 3 && highestCompletedTile >= 0)
        {
            res.Success = true;
            res.ScanState = "Maxed";
            res.ActiveTileIndex = highestCompletedTile;
            res.ActiveTileRow = highestCompletedTile / 4;
            res.ActiveTileCol = highestCompletedTile % 4;
            res.ProgressPct = 100.0;
            res.CompletedTilesDetected = completedTiles;
            return res;
        }

        // Case C: Unstarted Delphi screen (no border, 0 completed tiles, verified by Delphi CAREER tab mint pill)
        if (HasDelphiCareerTab(rgb24, width, height, vx, vy, vw, vh))
        {
            res.Success = true;
            res.ScanState = "Unstarted";
            res.ActiveTileIndex = 0;
            res.ActiveTileRow = 0;
            res.ActiveTileCol = 0;
            res.ProgressPct = 0.0;
            res.CompletedTilesDetected = 0;
            return res;
        }

        res.ScanState = "None";
        res.Error = "No active Delphi rank tile border detected. Make sure the screenshot shows the mobiGlas REP Career screen.";
        return res;
    }

    private static bool HasDelphiCareerTab(byte[] rgb24, int width, int height, int vx, int vy, int vw, int vh)
    {
        int x0 = Clamp(vx + (int)(vw * 0.34), 0, width - 1);
        int x1 = Clamp(vx + (int)(vw * 0.43), x0 + 1, width);
        int y0 = Clamp(vy + (int)(vh * 0.06), 0, height - 1);
        int y1 = Clamp(vy + (int)(vh * 0.14), y0 + 1, height);

        int cnt = 0;
        for (int y = y0; y < y1; y += 2)
        {
            int rowOff = y * width * 3;
            for (int x = x0; x < x1; x += 2)
            {
                int off = rowOff + x * 3;
                if (IsMintGreen(rgb24[off], rgb24[off + 1], rgb24[off + 2]))
                    cnt++;
            }
        }
        int thresh = Math.Max(25, (int)Math.Round((vw / 1920.0) * (vh / 1080.0) * 35.0));
        return cnt >= thresh;
    }

    private static int Clamp(int v, int lo, int hi)
    {
        if (v < lo) return lo;
        if (v > hi) return hi;
        return v;
    }
}
