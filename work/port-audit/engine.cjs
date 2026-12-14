const fs=require('fs'),base='pc-port/src/Torpedo.Desktop/';
function edit(file,fn){let x=fs.readFileSync(base+file,'utf8');fs.writeFileSync(base+file,fn(x.replaceAll('\r\n','\n')).replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'))}
edit('OriginalArt.cs',s=>s.replace('int QuarterTurns, bool MirrorX)','int QuarterTurns, bool MirrorX, bool OverlayOnly)').replace('sprite, place.QuarterTurns, place.MirrorX);','sprite, place.QuarterTurns, place.MirrorX, place.OverlayOnly);').replace('private void DrawPlaceOverlay','internal void DrawPlaceOverlay'))
edit('Direct2DSeaCanvas.cs',s=>s.replace('    private int[] BuildChunkPixels',`    // Generate the same clipped overlay as GDI+ on the UI thread. Workers only read pixels.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int, bool, bool), int[]> overlayPixels = new();
    private static (int, int, bool, bool) OverlayKey(RegionalPlace p) =>
        (p.TileSprite, p.QuarterTurns, p.MirrorX, p.OverlayOnly);

    private int[] CreateOverlayPixels(RegionalPlace place)
    {
        using var image = new Bitmap(24, 18, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(image))
        {
            OriginalArt.Configure(g);
            art.DrawPlaceOverlay(g, place, 0, 0);
        }
        var pixels = new int[24 * 18];
        var data = image.LockBits(new Rectangle(0, 0, 24, 18), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            for (int y = 0; y < 18; y++)
                Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * 24, 24);
        }
        finally { image.UnlockBits(data); }
        return pixels;
    }

    private int[] BuildChunkPixels`).replace('                chunkDecorations = dec;',`                foreach (var place in dec.Values)
                    if ((place.OverlayOnly || place.MirrorX) && !overlayPixels.ContainsKey(OverlayKey(place)))
                        overlayPixels.TryAdd(OverlayKey(place), CreateOverlayPixels(place));
                chunkDecorations = dec;`).replace(`                    continue;
                }
                if (tile[1] >= 0) BlitSprite(tile[1], px, py, px, py);
                if (tile[2] >= 0) BlitSprite(tile[2], px, py, px, py);`,`                }
                else
                {
                    if (tile[1] >= 0) BlitSprite(tile[1], px, py, px, py);
                    if (tile[2] >= 0) BlitSprite(tile[2], px, py, px, py);
                }
                if (dec != null && (dec.MirrorX || dec.OverlayOnly && (dec.TileSprite != 337 || map.LandTile(tx, ty))))
                    BlitPixels((24, 18, overlayPixels[OverlayKey(dec)]), px, py, px, py);`))
