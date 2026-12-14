using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Torpedo.Core;
using static Torpedo.Desktop.Direct2DNative;

namespace Torpedo.Desktop;

internal sealed class Direct2DSeaCanvas : SeaCanvasBase
{
    internal TubePanel? TubeOverlay;
    internal double InterfacePixelScale = 1;
    internal bool ShowCockpitOverlay;
    private Bitmap? cockpitOverlayBitmap;
    private IntPtr d2dCockpitBitmap;
    public event Action? Changed;
    public Action<int>? ZoomInterface;

    private readonly Simulation game;
    private readonly OriginalArt art;
    private readonly int[] sine = new int[360];
    private readonly Dictionary<int, Bitmap> gdiSprites = [];
    private readonly List<Effect> navigationRipples = [];
    private readonly List<(Vessel Vessel, WorldPoint Screen, Depth Depth)> hullCandidates = [];
    private readonly List<(Vessel Vessel, WorldPoint Screen, Depth Depth)> visibleVessels = [];
    private bool[] visibleHulls = [];
    private bool dragging, middleMoved;
    private Point middleOrigin, last;

    private RegionalPlace[]? labelSource;
    private RegionalPlace[] labelPlaces = [];
    private readonly List<Rectangle> labelBounds = [];
    private readonly List<(string Text, Rectangle Bounds, Color Color)> overlayLabels = [];
    private readonly Dictionary<string, Size> measuredLabels = [];
    private Font? measuredFont;
    private int measuredDpi;

    // Direct2D / DirectWrite resources
    private IntPtr d2dFactory, dwriteFactory, renderTarget, sharedBrush, textFormat, smallTextFormat;
    private readonly IntPtr[] strokeStyles = new IntPtr[5]; // 0=Solid, 1=Dash, 2=Dot, 3=DashDot, 4=DashDotDot
    private readonly Dictionary<int, IntPtr> d2dSprites = [];
    private readonly Dictionary<int, (int Width, int Height, int[] Pixels)> spritePixels = [];
    private readonly Dictionary<(int Rx, int Ry, Color Color, DashStyle Style), (IntPtr Bitmap, int Pad, long LastFrame)> d2dRingStamps = [];
    private readonly Dictionary<(int X, int Y), IntPtr> d2dMapChunks = [];
    private readonly ConcurrentDictionary<(int X, int Y), byte> pendingChunks = [];
    private readonly ConcurrentQueue<((int X, int Y) Key, int Revision, int Width, int Height, int[] Pixels)> completedChunks = [];
    private IntPtr d2dFullMap;
    private IntPtr d2dOverviewMap;
    private int overviewMapWidth, overviewMapHeight;
    private long frameCounter;
    private LegacyMap? cachedMapRef;
    private RegionalPlace[]? cachedPlacesRef;
    private int cachedMapRevision = -1;
    private readonly HashSet<(int X, int Y)> dirtyChunkTiles = [];
    private Dictionary<(int, int), RegionalPlace> chunkDecorations = [];
    private float cachedTextFontSize;
    private bool d2dFailed;
    internal event Action? DeviceUnavailable;
    private Bitmap? editorLayer;
    internal bool EditorFrameRendered { get; private set; }
    private readonly System.Diagnostics.Stopwatch fpsWatch = System.Diagnostics.Stopwatch.StartNew();
    private int fpsFrames;
    private double currentFps;

    public Direct2DSeaCanvas(Simulation game, OriginalArt art)
    {
        this.game = game;
        this.art = art;
        BackColor = Color.FromArgb(10, 26, 34);
        TabStop = true;
        SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable, true);
        Camera.Center = game.Player.Position;
        game.VisualInterest = position =>
        {
            var p = Camera.WorldToScreen(position);
            return p.X >= -128 && p.Y >= -128 && p.X <= Width + 128 && p.Y <= Height + 128;
        };

        int velocity = 20520, position = 0;
        for (int i = 0; i < 360; i++) { int n = position / 57; position += (velocity -= n) / 57; sine[i] = n; }

        Dictionary<string, Bitmap> images = [];
        foreach (string name in game.Content.Sprites.Values.Select(s => s.File).Distinct())
        {
            using var source = new Bitmap(game.Content.AssetPath(name));
            images.Add(name, new Bitmap(source));
        }
        foreach (var sprite in game.Content.Sprites.Values)
        {
            var image = images[sprite.File];
            var bmp = image.Clone(
                new Rectangle(sprite.X, sprite.Y, Math.Min(sprite.Width, image.Width - sprite.X),
                    Math.Min(sprite.Height, image.Height - sprite.Y)),
                PixelFormat.Format32bppPArgb);
            gdiSprites.Add(sprite.Id, bmp);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                var px = new int[bmp.Width * bmp.Height];
                for (int row = 0; row < bmp.Height; row++)
                    Marshal.Copy(data.Scan0 + row * data.Stride, px, row * bmp.Width, bmp.Width);
                spritePixels.Add(sprite.Id, (bmp.Width, bmp.Height, px));
            }
            finally { bmp.UnlockBits(data); }
        }
        foreach (var img in images.Values) img.Dispose();
    }

    public void Recenter() { Follow = true; Camera.Width = Width; Camera.Height = Height; Camera.UpdateFollow(game, 0, true); Invalidate(); Changed?.Invoke(); }
    public void AdvanceCamera(double seconds)
    {
        Simulation.AdvanceEffects(navigationRipples, seconds, 64);
        Camera.Width = Width; Camera.Height = Height;
        if (Follow && !game.State.Paused && !game.NoticePaused) Camera.UpdateFollow(game, seconds * game.EffectiveTimeScale);
    }
    public override void CenterOn(WorldPoint point) { Camera.Center = point; Invalidate(); Changed?.Invoke(); }
    public void SetWorldZoom(double zoom, Point? anchor = null)
    {
        Camera.Width = Width; Camera.Height = Height;
        double oldZoom = Camera.Zoom;
        var p = anchor ?? new Point(Width / 2, Height / 2);
        Camera.SelectScale(game.Map, zoom, new(p.X, p.Y));
        if (Follow && (Camera.IsFit || zoom > oldZoom)) Camera.UpdateFollow(game, 0, true);
        Invalidate(); Changed?.Invoke();
    }

    [DllImport("user32.dll")]
    private static extern bool ValidateRect(IntPtr hWnd, IntPtr lpRect);

    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void WndProc(ref System.Windows.Forms.Message m)
    {
        if (m.Msg == 0x0014) // WM_ERASEBKGND
        {
            m.Result = 1;
            return;
        }
        if (m.Msg == 0x000F && !d2dFailed) // WM_PAINT: bypass GDI BeginPaint/EndPaint
        {
            RenderDirect2D();
            ValidateRect(Handle, IntPtr.Zero);
            m.Result = IntPtr.Zero;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (renderTarget != IntPtr.Zero && Width > 0 && Height > 0)
            Direct2DNative.Resize(renderTarget, (uint)Width, (uint)Height);
    }

    private bool EnsureDeviceResources()
    {
        if (d2dFailed || !IsHandleCreated || Width <= 0 || Height <= 0) return false;
        try
        {
            if (d2dFactory == IntPtr.Zero) d2dFactory = CreateD2DFactory();
            if (dwriteFactory == IntPtr.Zero) dwriteFactory = CreateDWriteFactory();
            for (int i = 0; i < strokeStyles.Length; i++)
                if (strokeStyles[i] == IntPtr.Zero) strokeStyles[i] = CreateStrokeStyle(d2dFactory, i);
            if (renderTarget == IntPtr.Zero)
            {
                renderTarget = CreateHwndRenderTarget(d2dFactory, Handle, (uint)Width, (uint)Height, vsync: true);
                SetAntialiasMode(renderTarget, D2D1_ANTIALIAS_MODE_ALIASED);
                sharedBrush = CreateSolidColorBrush(renderTarget, Color.White);
            }
            float fontSize = Math.Max(10f, Font.SizeInPoints * 96f / 72f * (DeviceDpi / 96f));
            if (textFormat == IntPtr.Zero || Math.Abs(cachedTextFontSize - fontSize) > 0.25f)
            {
                Release(ref textFormat);
                Release(ref smallTextFormat);
                textFormat = CreateTextFormat(dwriteFactory, Font.FontFamily.Name, fontSize);
                SetWordWrapping(textFormat, 1 /* NO_WRAP */);
                smallTextFormat = CreateTextFormat(dwriteFactory, Font.FontFamily.Name, fontSize);
                SetWordWrapping(smallTextFormat, 0 /* WRAP */);
                cachedTextFontSize = fontSize;
            }
            return true;
        }
        catch
        {
            d2dFailed = true;
            if (DeviceUnavailable is Action fallback) BeginInvoke(fallback);
            DiscardDeviceResources();
            return false;
        }
    }

    private void DiscardDeviceResources()
    {
        foreach (var ptr in d2dSprites.Values) { var p = ptr; Release(ref p); }
        d2dSprites.Clear();
        foreach (var entry in d2dRingStamps.Values) { var p = entry.Bitmap; Release(ref p); }
        d2dRingStamps.Clear();
        foreach (var ptr in d2dMapChunks.Values) { var p = ptr; Release(ref p); }
        d2dMapChunks.Clear();
        pendingChunks.Clear();
        while (completedChunks.TryDequeue(out _)) { }
        Release(ref d2dFullMap);
        Release(ref d2dOverviewMap);
        Release(ref d2dCockpitBitmap);
        Release(ref sharedBrush);
        Release(ref renderTarget);
        cachedMapRevision = -1;
    }

    private IntPtr GetSpriteBitmap(int id)
    {
        if (!d2dSprites.TryGetValue(id, out var bmp))
        {
            bmp = CreateBitmapFromGdi(renderTarget, gdiSprites[id]);
            d2dSprites.Add(id, bmp);
        }
        return bmp;
    }

    private IntPtr Brush(Color color)
    {
        SetBrushColor(sharedBrush, color);
        return sharedBrush;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!RenderDirect2D())
        {
            using var bg = new SolidBrush(BackColor);
            e.Graphics.FillRectangle(bg, ClientRectangle);
        }
    }

    private bool RenderDirect2D()
    {
        if (!EnsureDeviceResources()) return false;
        TubeOverlay?.LayoutOverlay(Width, InterfacePixelScale);
        Camera.Width = Width; Camera.Height = Height;
        Camera.Constrain(game.Map);
        frameCounter++;

        BeginDraw(renderTarget);
        Clear(renderTarget, Color.FromArgb(10, 26, 34));

        RenderMap();
        RenderPlaceLabels();
        RenderEventsAndRadio();
        RenderVessels();
        RenderAimGuide();
        RenderAirRaids();
        RenderEffectsList(game.State.Wakes);
        RenderEffectsList(game.State.Effects);
        RenderEffectsList(navigationRipples);
        RenderSmoke();
        RenderAttackSectors();
        RenderOverlays();
        RenderHud();
        RenderTubeOverlay();
        RenderOffscreenMarkers();
        RenderCockpitOverlay();
        if (EditorPaint != null)
        {
            // Composite the same transparent editing handles over the native D2D scene.
            if (editorLayer == null || editorLayer.Size != ClientSize)
            {
                editorLayer?.Dispose();
                editorLayer = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            }
            using (var g = Graphics.FromImage(editorLayer))
            {
                g.Clear(Color.Transparent);
                OriginalArt.Configure(g);
                EditorPaint(g);
            }
            var layer = CreateBitmapFromGdi(renderTarget, editorLayer);
            try { DrawBitmap(renderTarget, layer, new D2D1_RECT_F(0, 0, Width, Height)); }
            finally { Release(ref layer); }
        }

        int hr = EndDraw(renderTarget);
        EditorFrameRendered = EditorPaint != null && hr >= 0;
        if (hr == D2DERR_RECREATE_TARGET)
        {
            DiscardDeviceResources();
            Invalidate();
        }
        return true;
    }

    private void TerrainChanged(TerrainEdit edit)
    {
        for (int y = edit.Row - 2; y <= edit.Row + 1; y++)
            for (int x = edit.Column - 2; x <= edit.Column + 1; x++)
                dirtyChunkTiles.Add((x, y));
    }

    private void RenderMap()
    {
        var map = game.Map;
        var places = game.State.RegionalPlaces;
        bool sameMap = ReferenceEquals(cachedMapRef, map);
        bool samePlaces = ReferenceEquals(cachedPlacesRef, places);

        if (!sameMap || !samePlaces || cachedMapRevision != map.Revision)
        {
            if (!sameMap)
            {
                if (cachedMapRef != null) cachedMapRef.Changed -= TerrainChanged;
                map.Changed += TerrainChanged;
                dirtyChunkTiles.Clear();
            }
            bool full = !sameMap || !samePlaces || dirtyChunkTiles.Count == 0 || dirtyChunkTiles.Count > 200;
            cachedMapRef = map;
            cachedPlacesRef = places;
            cachedMapRevision = map.Revision;

            if (OriginalArt.UsesMapChunks(map))
            {
                Release(ref d2dFullMap);
                if (full)
                {
                    foreach (var ptr in d2dMapChunks.Values) { var p = ptr; Release(ref p); }
                    d2dMapChunks.Clear();
                    pendingChunks.Clear();
                    while (completedChunks.TryDequeue(out _)) { }
                    Release(ref d2dOverviewMap);
                    overviewMapWidth = Math.Max(1, map.Columns - 1);
                    overviewMapHeight = Math.Max(1, map.Rows - 1);
                    var overviewPixels = new int[overviewMapWidth * overviewMapHeight];
                    var overviewPalette = art.ChartColors;
                    for (int oy = 0; oy < overviewMapHeight; oy++)
                        for (int ox = 0; ox < overviewMapWidth; ox++)
                            overviewPixels[oy * overviewMapWidth + ox] = overviewPalette[map.DepthAt((ox + .5) * map.Width / overviewMapWidth, (oy + .5) * map.Height / overviewMapHeight)];
                    d2dOverviewMap = CreateBitmapFromPixels(renderTarget, overviewMapWidth, overviewMapHeight, overviewPixels);
                }
                Dictionary<(int, int), RegionalPlace> dec = [];
                if (map.IsCustom && places != null)
                    foreach (var place in places)
                        if (place.TileSprite != 0)
                            dec[((int)place.Position.X / 24, (int)place.Position.Y / 24)] = place;
                foreach (var place in dec.Values)
                    if ((place.OverlayOnly || place.MirrorX) && !overlayPixels.ContainsKey(OverlayKey(place)))
                        overlayPixels.TryAdd(OverlayKey(place), CreateOverlayPixels(place));
                chunkDecorations = dec;
                if (!full)
                {
                    // Rebuild dirty chunks in-place so destructible terrain never flashes to overview.
                    HashSet<(int X, int Y)> dirtyChunks = [];
                    foreach (var cell in dirtyChunkTiles)
                        if (cell.X >= 0 && cell.Y >= 0)
                            dirtyChunks.Add((cell.X / 32, cell.Y / 32));
                    foreach (var key in dirtyChunks)
                    {
                        if (d2dMapChunks.Remove(key, out var oldChunk))
                            Release(ref oldChunk);
                        pendingChunks.TryRemove(key, out _);
                        int startX = key.X * 32, startY = key.Y * 32;
                        int cols = Math.Min(32, map.Columns - 1 - startX);
                        int rows = Math.Min(32, map.Rows - 1 - startY);
                        if (cols > 0 && rows > 0)
                        {
                            var pixels = BuildChunkPixels(map, dec, key.X, key.Y, cols, rows);
                            d2dMapChunks[key] = CreateBitmapFromPixels(renderTarget, cols * 24, rows * 18, pixels);
                        }
                    }
                }
                dirtyChunkTiles.Clear();
            }
            else
            {
                foreach (var ptr in d2dMapChunks.Values) { var p = ptr; Release(ref p); }
                d2dMapChunks.Clear();
                pendingChunks.Clear();
                while (completedChunks.TryDequeue(out _)) { }
                Release(ref d2dOverviewMap);
                art.EnsureMap(map, places);
                Release(ref d2dFullMap);
                d2dFullMap = CreateBitmapFromGdi(renderTarget, art.Map);
                dirtyChunkTiles.Clear();
            }
        }

        float inset = (float)Camera.HorizontalInset;
        if (inset > 0) PushAxisAlignedClip(renderTarget, new D2D1_RECT_F(inset, 0, Width - inset, Height));
        var origin = Camera.Project(default);
        DrawMapStrip(map, origin);
        if (Camera.ExtraStrip != 0)
            DrawMapStrip(map, new(origin.X + Camera.ExtraStrip * map.Width * Camera.Zoom, origin.Y));
        if (inset > 0) PopAxisAlignedClip(renderTarget);
    }

    private void DrawMapStrip(LegacyMap map, WorldPoint origin)
    {
        double zoom = Camera.Zoom;
        if (!OriginalArt.UsesMapChunks(map))
        {
            if (d2dFullMap != IntPtr.Zero)
            {
                var dest = new D2D1_RECT_F((float)origin.X, (float)origin.Y,
                    (float)(origin.X + art.Map.Width * zoom), (float)(origin.Y + art.Map.Height * zoom));
                DrawBitmap(renderTarget, d2dFullMap, dest);
            }
            return;
        }

        if (zoom < .5 && d2dOverviewMap != IntPtr.Zero)
        {
            DrawBitmap(renderTarget, d2dOverviewMap, new D2D1_RECT_F((float)origin.X, (float)origin.Y,
                (float)(origin.X + map.Width * zoom), (float)(origin.Y + map.Height * .75 * zoom)));
            return;
        }

        // Upload up to 4 completed background chunks per frame to avoid UI spikes.
        int uploaded = 0;
        while (uploaded < 4 && completedChunks.TryDequeue(out var ready))
        {
            pendingChunks.TryRemove(ready.Key, out _);
            if (ready.Revision == cachedMapRevision && !d2dMapChunks.ContainsKey(ready.Key))
            {
                d2dMapChunks[ready.Key] = CreateBitmapFromPixels(renderTarget, ready.Width, ready.Height, ready.Pixels);
                uploaded++;
            }
        }
        if (!completedChunks.IsEmpty && IsHandleCreated && !IsDisposed)
            try { BeginInvoke(Invalidate); } catch { }

        const int ChunkTiles = 32;
        double stepX = ChunkTiles * 24 * zoom, stepY = ChunkTiles * 18 * zoom;
        int maxChunkX = (map.Columns - 2) / ChunkTiles;
        int maxChunkY = (map.Rows - 2) / ChunkTiles;
        int firstX = Math.Max(0, (int)Math.Floor(-origin.X / stepX));
        int firstY = Math.Max(0, (int)Math.Floor(-origin.Y / stepY));
        int lastX = Math.Min(maxChunkX, (int)Math.Ceiling((Width - origin.X) / stepX) - 1);
        int lastY = Math.Min(maxChunkY, (int)Math.Ceiling((Height - origin.Y) / stepY) - 1);

        void QueueChunk(int cx, int cy)
        {
            var key = (cx, cy);
            if (d2dMapChunks.ContainsKey(key) || !pendingChunks.TryAdd(key, 0)) return;
            int startX = cx * ChunkTiles, startY = cy * ChunkTiles;
            int cols = Math.Min(ChunkTiles, map.Columns - 1 - startX);
            int rows = Math.Min(ChunkTiles, map.Rows - 1 - startY);
            int rev = cachedMapRevision;
            var decs = chunkDecorations;
            Task.Run(() =>
            {
                try
                {
                    var pixels = BuildChunkPixels(map, decs, cx, cy, cols, rows);
                    completedChunks.Enqueue((key, rev, cols * 24, rows * 18, pixels));
                    if (IsHandleCreated && !IsDisposed)
                        try { BeginInvoke(Invalidate); } catch { }
                }
                catch
                {
                    pendingChunks.TryRemove(key, out _);
                }
            });
        }

        for (int cy = firstY; cy <= lastY; cy++)
        {
            for (int cx = firstX; cx <= lastX; cx++)
            {
                var key = (cx, cy);
                int startX = cx * ChunkTiles, startY = cy * ChunkTiles;
                int cols = Math.Min(ChunkTiles, map.Columns - 1 - startX);
                int rows = Math.Min(ChunkTiles, map.Rows - 1 - startY);
                float x = (float)(origin.X + cx * stepX);
                float y = (float)(origin.Y + cy * stepY);
                var dest = new D2D1_RECT_F(x, y, x + (float)(cols * 24 * zoom), y + (float)(rows * 18 * zoom));
                if (d2dMapChunks.TryGetValue(key, out var chunkBmp))
                {
                    DrawBitmap(renderTarget, chunkBmp, dest);
                }
                else
                {
                    if (d2dOverviewMap != IntPtr.Zero)
                        DrawBitmap(renderTarget, d2dOverviewMap, dest, new D2D1_RECT_F(startX, startY, startX + cols, startY + rows));
                    QueueChunk(cx, cy);
                }
            }
        }
        // Pre-fetch a 1-chunk margin around the viewport so sailing never hits an uncached chunk.
        int preMinX = Math.Max(0, firstX - 1), preMaxX = Math.Min(maxChunkX, lastX + 1);
        int preMinY = Math.Max(0, firstY - 1), preMaxY = Math.Min(maxChunkY, lastY + 1);
        for (int cy = preMinY; cy <= preMaxY; cy++)
            for (int cx = preMinX; cx <= preMaxX; cx++)
                if (cx < firstX || cx > lastX || cy < firstY || cy > lastY)
                    QueueChunk(cx, cy);
    }

    // Generate the same clipped overlay as GDI+ on the UI thread. Workers only read pixels.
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

    private int[] BuildChunkPixels(LegacyMap map, Dictionary<(int, int), RegionalPlace> decs, int cx, int cy, int cols, int rows)
    {
        const int ChunkTiles = 32;
        int startX = cx * ChunkTiles, startY = cy * ChunkTiles;
        int width = cols * 24, height = rows * 18;
        var dst = new int[width * height];
        const int bg = unchecked((int)0xFF26536B); // Color.FromArgb(38, 83, 107)
        Array.Fill(dst, bg);

        void BlitSprite(int id, int dx, int dy, int clipX, int clipY)
        {
            if (id < 0 || !spritePixels.TryGetValue(id, out var src)) return;
            var s = game.Content.Sprites[id];
            int sx0 = dx - s.AnchorX, sy0 = dy - s.AnchorY;
            BlitPixels(src, sx0, sy0, clipX, clipY);
        }

        void BlitPixels((int Width, int Height, int[] Pixels) src, int sx0, int sy0, int clipX, int clipY)
        {
            int minX = Math.Max(clipX, sx0), minY = Math.Max(clipY, sy0);
            int maxX = Math.Min(clipX + 24, sx0 + src.Width), maxY = Math.Min(clipY + 18, sy0 + src.Height);
            for (int y = minY; y < maxY; y++)
            {
                int srcRow = (y - sy0) * src.Width;
                int dstRow = y * width;
                for (int x = minX; x < maxX; x++)
                {
                    int sp = src.Pixels[srcRow + (x - sx0)];
                    uint a = (uint)sp >> 24;
                    if (a == 0) continue;
                    if (a == 255) { dst[dstRow + x] = sp; continue; }
                    uint inv = 255 - a;
                    int dp = dst[dstRow + x];
                    uint r = (((uint)sp >> 16) & 255) + (((((uint)dp >> 16) & 255) * inv + 127) / 255);
                    uint g = (((uint)sp >> 8) & 255) + (((((uint)dp >> 8) & 255) * inv + 127) / 255);
                    uint b = ((uint)sp & 255) + ((((uint)dp & 255) * inv + 127) / 255);
                    dst[dstRow + x] = unchecked((int)((0xFFu << 24) | (Math.Min(255u, r) << 16) | (Math.Min(255u, g) << 8) | Math.Min(255u, b)));
                }
            }
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int tx = startX + c, ty = startY + r, px = c * 24, py = r * 18;
                int[] tile = map.Tile(tx, ty);
                int harbour = -1;
                if (decs.TryGetValue((tx, ty), out var dec) && !dec.OverlayOnly)
                {
                    if (dec.TileSprite == 337 && map.LandTile(tx, ty)) tile[0] = dec.TileSprite;
                    if (dec.TileSprite != 337) { harbour = dec.TileSprite; tile[2] = dec.MirrorX ? -1 : dec.TileSprite; }
                }
                bool fillWater = !map.LandTile(tx, ty) && harbour < 0;
                if (tile[0] >= 0) BlitSprite(tile[0], px, py, px, py);
                if (fillWater)
                {
                    int east = map.BaseTile(tx + 1, ty), south = map.BaseTile(tx, ty + 1), se = map.BaseTile(tx + 1, ty + 1);
                    if (east >= 0) BlitSprite(east, px + 24, py, px, py);
                    if (south >= 0) BlitSprite(south, px, py + 18, px, py);
                    if (se >= 0) BlitSprite(se, px + 24, py + 18, px, py);
                }
                if (tile[2] >= 0 && art.DiagonalCoasts.TryGetValue((tile[1], tile[2]), out var coast))
                {
                    BlitPixels((24, 18, coast.Pixels), px, py, px, py);
                }
                else
                {
                    if (tile[1] >= 0) BlitSprite(tile[1], px, py, px, py);
                    if (tile[2] >= 0) BlitSprite(tile[2], px, py, px, py);
                }
                if (dec != null && (dec.MirrorX || dec.OverlayOnly && (dec.TileSprite != 337 || map.LandTile(tx, ty))))
                    BlitPixels((24, 18, overlayPixels[OverlayKey(dec)]), px, py, px, py);
            }
        }
        return dst;
    }

    private void DrawSprite(int id, double x, double y, double scale)
    {
        var s = game.Content.Sprites[id];
        var img = gdiSprites[id];
        float left = (float)(x - s.AnchorX * scale);
        float top = (float)(y - s.AnchorY * scale);
        DrawBitmap(renderTarget, GetSpriteBitmap(id), new D2D1_RECT_F(left, top, left + (float)(img.Width * scale), top + (float)(img.Height * scale)));
    }

    private Size MeasureLabel(string text)
    {
        if (!ReferenceEquals(measuredFont, Font) || measuredDpi != DeviceDpi)
        {
            measuredLabels.Clear();
            measuredFont = Font;
            measuredDpi = DeviceDpi;
        }
        if (!measuredLabels.TryGetValue(text, out var size))
        {
            if (measuredLabels.Count >= 2048) measuredLabels.Clear();
            size = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            measuredLabels.Add(text, size);
        }
        return size;
    }

    private void RenderPlaceLabels()
    {
        if (Camera.Zoom < (EditorMode ? .5 : 2) || game.State.RegionalPlaces.Length == 0) return;
        if (!ReferenceEquals(labelSource, game.State.RegionalPlaces))
        {
            labelSource = game.State.RegionalPlaces;
            labelPlaces = labelSource.Where(p => p.TileSprite == 0).OrderByDescending(p => p.Port).ToArray();
        }
        var topLeft = Camera.ScreenToWorld(new(-300, -100));
        var bottomRight = Camera.ScreenToWorld(new(Width + 100, Height + 100));
        double zoom = Camera.Zoom;
        labelBounds.Clear();
        foreach (var place in labelPlaces)
        {
            if (!Camera.Wrapping && (place.Position.X < topLeft.X || place.Position.X > bottomRight.X) ||
                place.Position.Y < topLeft.Y || place.Position.Y > bottomRight.Y) continue;
            var pt = Camera.WorldToScreen(place.Position);
            var sz = MeasureLabel(place.Name);
            int w = sz.Width + 4, h = Math.Max(sz.Height, Font.Height);
            var bounds = new Rectangle((int)Math.Round(pt.X) + 6, (int)Math.Round(pt.Y) - h, w, h);
            if (bounds.Right <= 0 || bounds.Left >= Width || bounds.Bottom <= 0 || bounds.Top >= Height) continue;
            // Test overlap in pan-invariant world-zoom space so 1px screen rounding never flickers labels.
            var worldRect = new Rectangle((int)Math.Round(place.Position.X * zoom) + 6, (int)Math.Round(place.Position.Y * zoom * .75) - h, w, h);
            bool overlap = false;
            for (int i = 0; i < labelBounds.Count; i++)
                if (labelBounds[i].IntersectsWith(worldRect)) { overlap = true; break; }
            if (overlap) continue;
            var rect = new D2D1_RECT_F(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
            FillRectangle(renderTarget, rect, Brush(Color.FromArgb(14, 30, 38)));
            DrawText(renderTarget, place.Name, textFormat, new D2D1_RECT_F(rect.Left + 2, rect.Top, rect.Right + 4, rect.Bottom), Brush(place.Port ? Color.Gold : Color.Bisque));
            labelBounds.Add(worldRect);
        }
    }

    private void RenderEventsAndRadio()
    {
        foreach (var runtime in game.State.Events)
        {
            if (!runtime.Exists || !runtime.Enabled) continue;
            var ev = runtime.Definition;
            var point = Camera.WorldToScreen(ev.Position);
            if (ev.Type == 11) DrawSprite(73, point.X, point.Y, Camera.Zoom);
            if (ev.Type == 2 && ev.Parameters.Length >= 3 && ev.Parameters[0] == 2)
                DrawSprite(ev.Parameters[1] * 256 + ev.Parameters[2], point.X, point.Y, Camera.Zoom);
            if (ev.Type == 11 ? runtime.RadioGenerated : (ev.Flags & 32) != 0)
                RenderBrackets(point, ev.Type == 11 ? Color.Red : Color.White);
        }
        if (game.State.RadioTask is RadioTask task)
        {
            var point = Camera.WorldToScreen(task.Position);
            if (task.ShipId < 0 && task.MineIds.Count == 0) DrawSprite(task.Sprite, point.X, point.Y, Camera.Zoom);
            if (task.MineIds.Count == 0) RenderBrackets(point, Color.White);
        }
    }

    private void RenderVessels()
    {
        double zoom = Camera.Zoom;
        Rectangle viewport = ClientRectangle;
        var loose = Rectangle.Inflate(viewport, (int)Math.Ceiling(art.VesselCullRadius * zoom), (int)Math.Ceiling(art.VesselCullRadius * zoom));
        hullCandidates.Clear();
        var state = game.State;
        for (int i = 0; i < state.Vessels.Count; i++)
        {
            var vessel = state.Vessels[i];
            if (!vessel.Active || vessel.Health <= 0 && vessel.SinkingRemaining <= 0) continue;
            var point = Camera.WorldToScreen(vessel.Position);
            if (point.X < loose.Left || point.X > loose.Right || point.Y < loose.Top || point.Y > loose.Bottom) continue;
            hullCandidates.Add((vessel, point, vessel.Id == 0 ? state.Depth : Depth.Surface));
        }
        if (visibleHulls.Length < hullCandidates.Count) Array.Resize(ref visibleHulls, hullCandidates.Count * 2);
        void Prepare(int index)
        {
            var item = hullCandidates[index];
            visibleHulls[index] = art.VesselBounds(item.Vessel, item.Screen, zoom, item.Depth).IntersectsWith(viewport);
        }
        if (hullCandidates.Count >= 96 && Environment.ProcessorCount > 1)
            Parallel.For(0, hullCandidates.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 4) }, Prepare);
        else
            for (int i = 0; i < hullCandidates.Count; i++) Prepare(i);

        visibleVessels.Clear();
        for (int i = 0; i < hullCandidates.Count; i++)
            if (visibleHulls[i]) visibleVessels.Add(hullCandidates[i]);
        visibleVessels.Sort((a, b) => a.Vessel.Position.Y.CompareTo(b.Vessel.Position.Y));

        for (int i = 0; i < visibleVessels.Count; i++)
        {
            var item = visibleVessels[i];
            DrawGpuVessel(item.Vessel, item.Screen, zoom, item.Depth);
            if (item.Vessel.Health > 0) RenderHealth(item.Vessel, item.Screen);
        }
    }

    private void DrawGpuVessel(Vessel vessel, WorldPoint point, double scale, Depth depth)
    {
        int heading = (int)Simulation.Normalize(vessel.Heading);
        int type = OriginalTables.TypeMap[vessel.Type];
        int angle = (heading + 11) % 360 / 22 % 16;
        int count = OriginalTables.SegmentCounts[type];
        int sin = sine[heading], cos = sine[(heading + 90) % 360];
        int length = count * (type < 3 ? 4 : game.Content.Sprites[4].Width);
        int halfX = (length >> 1) * cos / 360, halfY = (length >> 1) * sin / 360;
        int sx = unchecked((short)(length * cos)), sy = unchecked((short)(length * sin));
        int remX = sx % count, remY = sy % count;
        sx /= count; sy /= count;
        int startX = -halfX + (sx / 360 >> 1), startY = -halfY + (sy / 360 >> 1);
        float remaining = vessel.Health <= 0 ? (float)Math.Clamp(vessel.SinkingRemaining / 5, 0, 1) : 1f;
        if (remaining <= 0) return;

        for (int pass = 0; pass < 2; pass++)
        {
            int rx = remX, ry = remY;
            for (int part = 0; part < count; part++)
            {
                int bank = OriginalTables.HullOffsets[type] + (type < 3 ? (int)depth * 16 : 0);
                int id = pass == 0 ? OriginalTables.HullSprites[bank + angle][OriginalTables.HullSegments[type][part]]
                    : OriginalTables.DeckSprites[type][part];
                if (pass == 1 && type < 3 && part == count / 2)
                    id = depth switch { Depth.Surface => 67, Depth.Periscope => 72, _ => -1 };
                if (id < 0) continue;
                int x = startX + part * (sx + (rx > 0 ? 1 : 0)) / 360;
                int y = startY + part * (sy + (ry > 0 ? 1 : 0)) / 360;
                if (rx > 0) rx--; if (ry > 0) ry--;

                var s = game.Content.Sprites[id];
                var img = gdiSprites[id];
                float left = (float)(point.X + (x - s.AnchorX) * scale);
                float top = (float)(point.Y + (y - s.AnchorY) * scale);
                if (remaining < 1f)
                {
                    float sw = img.Width * remaining, sh = img.Height * remaining;
                    DrawBitmap(renderTarget, GetSpriteBitmap(id),
                        new D2D1_RECT_F(left, top, left + (float)(sw * scale), top + (float)(sh * scale)),
                        new D2D1_RECT_F(0, 0, sw, sh));
                }
                else
                {
                    DrawBitmap(renderTarget, GetSpriteBitmap(id),
                        new D2D1_RECT_F(left, top, left + (float)(img.Width * scale), top + (float)(img.Height * scale)));
                }
            }
        }
    }

    private void RenderHealth(Vessel vessel, WorldPoint p)
    {
        double zoom = Camera.Zoom;
        int type = OriginalTables.TypeMap[vessel.Type];
        double maximum = vessel.Id == 0 ? game.State.Submarine.MaximumHealth : OriginalTables.Health[type];
        double visibleLimit = Math.Max(7, (Width + Math.Abs(p.X) + 100) / zoom);
        double fillPixels = Math.Min(visibleLimit, Math.Max(1, Math.Floor(vessel.Health * 7 / maximum)));
        double barPixels = Math.Max(7, fillPixels);
        float x = (float)(p.X + 5 * zoom), y = (float)(p.Y - 13 * zoom - Math.Abs(Simulation.Direction(vessel.Heading).Y) * OriginalTables.SegmentCounts[type] * 1.5 * zoom);
        var hpColor = vessel.Health < Math.Floor(maximum / 4) ? Color.Red : vessel.Health < Math.Floor(maximum / 2) ? Color.Yellow : Color.Lime;
        FillRectangle(renderTarget, new D2D1_RECT_F(x - (float)zoom, y - (float)zoom, x + (float)((barPixels + 1) * zoom), y + (float)(4 * zoom)), Brush(Color.FromArgb(0, 0, 1)));
        FillRectangle(renderTarget, new D2D1_RECT_F(x, y, x + (float)(fillPixels * zoom), y + (float)(3 * zoom)), Brush(hpColor));
        int marker = vessel.Id == 0 ? 163 : Simulation.ContactSprite(vessel.Type);
        DrawSprite(marker, x - 4 * zoom, y + zoom, zoom);
        if (!vessel.Friendly && vessel.TargetId >= 0 && (int)(game.State.Seconds * 1000 / 256) % 2 == 1)
        {
            DrawRectangle(renderTarget, new D2D1_RECT_F(x - (float)(8 * zoom), y - (float)(2 * zoom),
                x + (float)((barPixels + 2) * zoom), y + (float)(4 * zoom)), Brush(Color.Red), Math.Max(1f, (float)zoom));
        }
    }

    private void RenderAimGuide()
    {
        if (!game.Player.Active || game.Player.Health <= 0 || !game.AimGuideVisible) return;
        var p = Camera.WorldToScreen(game.Player.Position);
        float w = (float)Math.Max(Camera.Zoom, DeviceDpi / 96d);
        var dir = Simulation.PreciseDirection(game.AttackHeading);
        var muzzle = Camera.WorldToScreen(game.LaunchPosition);
        if (game.SelectedBank != TubeBank.Unavailable)
            DrawLine(renderTarget, (float)muzzle.X, (float)muzzle.Y,
                (float)(muzzle.X + dir.X * game.AimRange * Camera.Zoom),
                (float)(muzzle.Y + dir.Y * game.AimRange * .75 * Camera.Zoom), Brush(Color.Red), w);
        else
        {
            float dx = (float)(p.X + dir.X * game.AimRange * Camera.Zoom);
            float dy = (float)(p.Y + dir.Y * game.AimRange * .75 * Camera.Zoom);
            FillRectangle(renderTarget, new D2D1_RECT_F(dx, dy, dx + w * 2, dy + w * 2), Brush(Color.Red));
        }
    }

    private void RenderAirRaids()
    {
        foreach (var plane in game.State.AirRaids)
        {
            var p = Camera.WorldToScreen(plane.Position);
            int dir = ((int)plane.Heading + 22) % 360 / 45;
            DrawSprite(200 + dir, p.X, p.Y, Camera.Zoom);
            DrawSprite(192 + dir, p.X, p.Y - 15 * Camera.Zoom, Camera.Zoom);
        }
    }

    private void RenderEffectsList(List<Effect> effects)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            var p = Camera.WorldToScreen(effect.Position);
            int[] frames = game.Content.Animations[effect.Animation];
            int frame = Math.Clamp((int)(effect.Age * frames.Length / effect.Duration), 0, frames.Length - 1);
            int id = frames[frame];
            var s = game.Content.Sprites[id];
            float left = (float)(p.X - s.AnchorX * Camera.Zoom), top = (float)(p.Y - s.AnchorY * Camera.Zoom);
            float right = left + (float)(s.Width * Camera.Zoom), bottom = top + (float)(s.Height * Camera.Zoom);
            if (right < 0 || left > Width || bottom < 0 || top > Height) continue;
            DrawSprite(id, p.X, p.Y, Camera.Zoom);
        }
    }

    private void RenderSmoke()
    {
        int[] smokeFrames = [222, 222, 221, 220, 219, 96];
        for (int i = 0; i < game.State.Smoke.Count; i++)
        {
            var particle = game.State.Smoke[i];
            var pt = Camera.WorldToScreen(new(particle.X >> 14, particle.Y >> 14));
            int sprite = smokeFrames[Math.Clamp(particle.Life / 500, 0, 5)];
            var region = game.Content.Sprites[sprite];
            if (pt.X + (region.Width - region.AnchorX) * Camera.Zoom < 0 || pt.X - region.AnchorX * Camera.Zoom > Width ||
                pt.Y + (region.Height - region.AnchorY) * Camera.Zoom < 0 || pt.Y - region.AnchorY * Camera.Zoom > Height) continue;
            DrawSprite(sprite, pt.X, pt.Y, Camera.Zoom);
        }
    }

    private void RenderAttackSectors()
    {
        if (!game.AimGuideVisible) return;
        double range = game.AimRange * Camera.Zoom;
        foreach (var bank in new[] { TubeBank.Front, TubeBank.Rear })
        {
            double half = game.State.Realistic ? bank == TubeBank.Front ? game.State.Submarine.FrontArc : game.State.Submarine.RearArc : game.State.Submarine.AutomaticAimAngle;
            int ammo = bank == TubeBank.Front ? game.State.Ammunition : game.State.RearAmmunition;
            if (ammo == 0) continue;
            double angle = game.Player.Heading + (bank == TubeBank.Rear ? 180 : 0);
            var hull = Simulation.Direction(game.Player.Heading);
            double offset = OriginalTables.SegmentCounts[game.Player.Type] * 2 * (bank == TubeBank.Rear ? -1 : 1);
            var position = Camera.WorldToScreen(new(game.Player.Position.X + hull.X * offset, game.Player.Position.Y + hull.Y * offset));
            var brush = Brush(game.SelectedBank == bank ? Color.FromArgb(254, 254, 254) : Color.FromArgb(153, 153, 153));
            float width = (float)Math.Max(Camera.Zoom, DeviceDpi / 96d);
            var style = strokeStyles[(int)DashStyle.Dot];
            foreach (int sign in new[] { -1, 1 })
            {
                var d = Simulation.PreciseDirection(angle + sign * half);
                DrawLine(renderTarget, (float)(position.X + d.X * range / 16), (float)(position.Y + d.Y * range * .75 / 16),
                    (float)(position.X + d.X * range), (float)(position.Y + d.Y * range * .75), brush, width, style);
            }
            const int arcSteps = 24;
            double a0 = (angle - half) * Math.PI / 180, a1 = (angle + half) * Math.PI / 180;
            for (int s = 0; s < arcSteps; s++)
            {
                double t0 = a0 + (a1 - a0) * s / arcSteps, t1 = a0 + (a1 - a0) * (s + 1) / arcSteps;
                DrawLine(renderTarget,
                    (float)(position.X + Math.Cos(t0) * range), (float)(position.Y + Math.Sin(t0) * range * .75),
                    (float)(position.X + Math.Cos(t1) * range), (float)(position.Y + Math.Sin(t1) * range * .75), brush, width, style);
            }
        }
    }

    private void RenderBrackets(WorldPoint point, Color color)
    {
        float scale = (float)Math.Max(1, Camera.Zoom), radius = 8 * scale, arm = 3 * scale;
        var brush = Brush(color);
        foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 })
        {
            float px = (float)point.X + x * radius, py = (float)point.Y + y * radius;
            DrawLine(renderTarget, px, py, px - x * arm, py, brush, scale);
            DrawLine(renderTarget, px, py, px, py - y * arm, brush, scale);
        }
    }

    private void RenderOverlays()
    {
        if (!game.State.ShowDetectionRanges && !game.State.ShowEventBoundaries) return;
        overlayLabels.Clear();
        float strokeW = Math.Max(1f, DeviceDpi / 96f);

        bool DrawBoundary(WorldPoint screen, float rx, float ry, bool circle, Color color, DashStyle dash)
        {
            if (rx <= 0 || ry <= 0 || screen.X + rx < 0 || screen.X - rx > Width ||
                screen.Y + ry < 0 || screen.Y - ry > Height) return false;
            double farX = Math.Max(Math.Abs(screen.X), Math.Abs(screen.X - Width)) / rx;
            double farY = Math.Max(Math.Abs(screen.Y), Math.Abs(screen.Y - Height)) / ry;
            if (circle)
            {
                double nearX = (screen.X - Math.Clamp(screen.X, 0, Width)) / rx;
                double nearY = (screen.Y - Math.Clamp(screen.Y, 0, Height)) / ry;
                if (farX * farX + farY * farY < 1 || nearX * nearX + nearY * nearY > 1) return false;
                int irx = Math.Max(1, (int)Math.Round(rx)), iry = Math.Max(1, (int)Math.Round(ry));
                if (irx <= 512 && iry <= 512)
                {
                    var key = (irx, iry, color, dash);
                    if (!d2dRingStamps.TryGetValue(key, out var stamp))
                    {
                        if (d2dRingStamps.Count >= 256)
                        {
                            foreach (var old in d2dRingStamps.OrderBy(e => e.Value.LastFrame).Take(64).ToArray())
                            {
                                var p = old.Value.Bitmap;
                                Release(ref p);
                                d2dRingStamps.Remove(old.Key);
                            }
                        }
                        int pad = (int)Math.Ceiling(strokeW) + 1;
                        using var bmp = new Bitmap(irx * 2 + pad * 2, iry * 2 + pad * 2, PixelFormat.Format32bppPArgb);
                        using (var g = Graphics.FromImage(bmp))
                        {
                            OriginalArt.Configure(g);
                            g.Clear(Color.Transparent);
                            using var pen = new Pen(color, strokeW) { DashStyle = dash };
                            using var path = new GraphicsPath();
                            path.AddEllipse(pad, pad, irx * 2, iry * 2);
                            g.DrawPath(pen, path);
                        }
                        stamp = (CreateBitmapFromGdi(renderTarget, bmp), pad, frameCounter);
                        d2dRingStamps.Add(key, stamp);
                    }
                    else
                    {
                        stamp.LastFrame = frameCounter;
                        d2dRingStamps[key] = stamp;
                    }
                    float left = (float)Math.Round(screen.X) - irx - stamp.Pad;
                    float top = (float)Math.Round(screen.Y) - iry - stamp.Pad;
                    DrawBitmap(renderTarget, stamp.Bitmap, new D2D1_RECT_F(left, top, left + (irx + stamp.Pad) * 2, top + (iry + stamp.Pad) * 2));
                    return true;
                }
                DrawEllipse(renderTarget, (float)screen.X, (float)screen.Y, rx, ry, Brush(color), strokeW, strokeStyles[(int)dash]);
            }
            else
            {
                if (farX < 1 && farY < 1) return false;
                DrawRectangle(renderTarget, new D2D1_RECT_F((float)screen.X - rx, (float)screen.Y - ry, (float)screen.X + rx, (float)screen.Y + ry),
                    Brush(color), strokeW, strokeStyles[(int)dash]);
            }
            return true;
        }

        void AddLabel(string text, double x, double y, Color color)
        {
            if (overlayLabels.Count >= 256) return;
            var sz = MeasureLabel(text);
            int width = Math.Max(1, sz.Width + 4);
            int height = Math.Max(sz.Height, Font.Height);
            int lx = (int)Math.Round(x), ly = (int)Math.Round(y);
            if (lx + width <= 0 || lx >= Width || ly + height <= 0 || ly >= Height) return;
            overlayLabels.Add((text, new Rectangle(lx, ly, width, height), color));
        }

        if (EditorMode && game.State.ShowEventBoundaries)
        {
            VisitEventBoundaries(game, (position, shape, width, height, color, label) =>
            {
                var at = Camera.WorldToScreen(position);
                float rx = (float)((shape == 0 ? width : width / 2) * Camera.Zoom);
                float ry = (float)((shape == 0 ? width : height / 2) * Camera.Zoom * .75);
                if (DrawBoundary(at, rx, ry, shape == 0, color, DashStyle.Dash))
                    AddLabel(label, at.X - rx, at.Y - ry, color);
            });
        }
        else if (game.State.ShowEventBoundaries)
        {
            foreach (var item in game.State.Events)
            {
                if (!item.Exists || !item.Enabled) continue;
                var e = item.Definition;
                if (((e.Flags & 7) == 0 && e.Type != 4) || ((e.Flags & 16) != 0 && e.Type != 4)) continue;
                if (e.Shape is < 0 or > 2) continue;
                var at = Camera.WorldToScreen(e.Position);
                double reach = (e.Type == 4 && !item.Generated ? 208 + Math.Max(e.Width, e.Height) / 2d : Math.Max(e.Width, e.Height)) * Camera.Zoom;
                if (at.X + reach < 0 || at.X - reach > Width || at.Y + reach * .75 < 0 || at.Y - reach * .75 > Height) continue;
                Color c = e.Type switch { 0 or 1 => Color.Cyan, 3 or 11 => Color.OrangeRed, 4 => Color.Yellow, 16 => Color.HotPink, _ => Color.LightGreen };
                float rx = (float)((e.Shape == 0 ? e.Width : e.Width / 2) * Camera.Zoom);
                float ry = (float)((e.Shape == 0 ? e.Width : e.Height / 2) * Camera.Zoom * .75);
                if (DrawBoundary(at, rx, ry, e.Shape == 0, c, DashStyle.Dash))
                    AddLabel($"#{item.Id} 事件", at.X - rx, at.Y - ry, c);
            }
        }

        if (game.State.ShowDetectionRanges)
        {
            void Ring(WorldPoint p, double radius, Color color, DashStyle dash, string label, int row)
            {
                if (radius <= 0) return;
                float rx = (float)(radius * Camera.Zoom), ry = rx * .75f;
                if (DrawBoundary(p, rx, ry, true, color, dash))
                    AddLabel(label + " " + radius.ToString("0.#"), p.X + rx / 2, p.Y - ry + row * Font.Height, color);
            }
            for (int i = 1; i < game.State.Vessels.Count; i++)
            {
                var ship = game.State.Vessels[i];
                if (!ship.Active || ship.Health <= 0 || ship.Type is < 3 or > 8) continue;
                var p = Camera.WorldToScreen(ship.Position);
                double max = 189 * Camera.Zoom;
                if (p.X + max < 0 || p.X - max > Width || p.Y + max * .75 < 0 || p.Y - max * .75 > Height) continue;
                string id = "#" + ship.Id + " ";
                Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Surface, game.State.Throttle), Color.LimeGreen, DashStyle.Solid, id + "水面发现", 0);
                Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Periscope, game.State.Throttle), Color.DeepSkyBlue, DashStyle.Dash, id + "潜望发现", 1);
                Ring(p, Simulation.PlayerDetectionRange(ship, Depth.Deep, game.State.Throttle), Color.MediumPurple, DashStyle.Dot, id + "深潜发现", 2);
                Ring(p, Simulation.OtherShipDetectionRange(ship), Color.WhiteSmoke, DashStyle.DashDot, id + "友舰发现", 3);
                Ring(p, Simulation.GunRange(ship), Color.Orange, DashStyle.DashDotDot, id + "炮击", 4);
                if (ship.Type <= 5) Ring(p, 48, Color.HotPink, DashStyle.Dot, id + "深弹接近", 5);
            }
            double cx = game.OriginalReferenceCenter.X, cy = game.OriginalReferenceCenter.Y;
            DrawBoundary(Camera.WorldToScreen(new(cx, cy)), (float)(103 * Camera.Zoom), (float)(89.25 * Camera.Zoom), false, Color.Gold, DashStyle.Dash);
        }

        for (int i = 0; i < overlayLabels.Count; i++)
        {
            var (text, b, color) = overlayLabels[i];
            var rect = new D2D1_RECT_F(b.Left, b.Top, b.Right, b.Bottom);
            FillRectangle(renderTarget, rect, Brush(Color.FromArgb(14, 30, 38)));
            DrawText(renderTarget, text, textFormat, new D2D1_RECT_F(rect.Left + 2, rect.Top, rect.Right + 4, rect.Bottom), Brush(color));
        }

        if (game.State.ShowDetectionRanges)
        {
            var rect = new D2D1_RECT_F(8, Math.Max(0, Height - Font.Height * 3 - 8), Math.Max(9, Width - 8), Height - 4);
            DrawText(renderTarget, "F2 距离圈 · 绿 水面 / 蓝 潜望 / 紫 深潜 / 橙 炮击 / 金框 遇敌\n按当前警戒状态和本艇车钟计算；无圆圈表示该深度发现距离为 0",
                smallTextFormat, rect, Brush(Color.WhiteSmoke));
        }
    }

    private void RenderHud()
    {
        fpsFrames++;
        double fpsElapsed = fpsWatch.Elapsed.TotalSeconds;
        if (fpsElapsed >= 0.25)
        {
            currentFps = fpsFrames / fpsElapsed;
            fpsFrames = 0;
            fpsWatch.Restart();
        }
        var state = game.State;
        int px = Math.Max(8, (int)Math.Round(12 * DeviceDpi / 96f));
        if (state.ShowHudOverlay)
        {
            bool wideTubes = TubeOverlay != null && Width - TubeOverlay.Right < 220 * DeviceDpi / 96f;
            int textLeft = wideTubes ? px : TubeOverlay?.Right + px ?? px;
            int textTop = wideTubes ? TubeOverlay!.Bottom + px : px;
            var bg = Color.FromArgb(205, 10, 24, 32);

            var msgRect = new D2D1_RECT_F(textLeft, textTop, Math.Max(textLeft + 1, Width - px), textTop + Font.Height + px);
            FillRectangle(renderTarget, msgRect, Brush(bg));
            string status = state.Completed ? "任务完成" : state.Failed ? "任务失败" : state.Paused ? "已暂停" : "航行中";
            string statusText = $"{status}   {Camera.ZoomLabel}   {(Follow ? "自动取景" : "自由观察")}   {game.EffectiveTimeScale:0}× 时间{(game.AutomaticFastForward ? "（自动快进）" : "")}   Direct2D   {currentFps:0} FPS";
            DrawText(renderTarget, statusText, textFormat, new D2D1_RECT_F(msgRect.Left + 4, msgRect.Top + 4, msgRect.Right, msgRect.Bottom), Brush(Color.FromArgb(238, 221, 181)));

            var tipRect = new D2D1_RECT_F(textLeft, textTop + px + Font.Height, Math.Max(textLeft + 1, Width - px), textTop + px * 2 + Font.Height * 2);
            FillRectangle(renderTarget, tipRect, Brush(bg));
            string controls = state.Paused || game.NoticePaused ? "暂停查看 · 中键移动视野 · 滚轮缩放 · 小地图定位" : state.Realistic && state.AttackMode ? "鼠标跟随瞄准 · 左键发射 · 右键关闭瞄准器" : state.Realistic ? "左键航向 · 右键打开手动瞄准器" : "自动瞄准 · 左键航向 · 5 / 空格发射";
            DrawText(renderTarget, controls + " · 中键拖动 · Home 回艇", textFormat, new D2D1_RECT_F(tipRect.Left + 4, tipRect.Top + 4, tipRect.Right, tipRect.Bottom), Brush(Color.WhiteSmoke));
        }

        if (state.EncounterFlashSeconds > 0 && (int)(state.Seconds * 1000 / 256) % 2 == 1)
        {
            DrawRectangle(renderTarget, new D2D1_RECT_F(1, 1, Math.Max(2, Width - 2), Math.Max(2, Height - 2)), Brush(Color.Red), Math.Max(1f, DeviceDpi / 96f));
            DrawText(renderTarget, "遇敌", textFormat, new D2D1_RECT_F(Math.Max(px, Width - px - Font.Height * 3), px, Width - px, px + Font.Height + 4), Brush(Color.OrangeRed));
        }
    }

    private void RenderTubeOverlay()
    {
        if (TubeOverlay == null) return;
        var b = TubeOverlay.Bounds;
        PushAxisAlignedClip(renderTarget, new D2D1_RECT_F(b.Left, b.Top, b.Right, b.Bottom));
        double scale = Math.Max(1, Math.Round(InterfacePixelScale));
        int rowHeight = b.Height / 2;
        for (int row = 0; row < 2; row++)
        {
            var bank = row == 0 ? TubeBank.Front : TubeBank.Rear;
            int capacity = row == 0 ? game.FrontCapacity : game.RearCapacity;
            int loaded = row == 0 ? game.State.Ammunition : game.State.RearAmmunition;
            var sprite = game.Content.Sprites[row == 0 ? 231 : 330];
            bool compact = capacity * (sprite.Width + 3) * scale > b.Width;
            int shown = compact ? Math.Min(1, capacity) : capacity;
            bool ready = game.BankReady(bank);
            for (int i = 0; i < shown; i++)
            {
                int id = row == 0 ? i >= loaded ? 231 : ready ? 230 : 229 : i >= loaded ? 330 : ready ? 331 : 332;
                DrawSprite(id, b.Left + (sprite.AnchorX + i * (sprite.Width + 3)) * scale, b.Top + row * rowHeight + sprite.AnchorY * scale, scale);
            }
            if (compact)
                DrawText(renderTarget, $"{loaded}/{capacity}", textFormat,
                    new D2D1_RECT_F(b.Left + (float)((sprite.Width + 6) * scale), b.Top + row * rowHeight, b.Right, b.Top + (row + 1) * rowHeight),
                    Brush(Color.FromArgb(238, 221, 171)));
        }
        PopAxisAlignedClip(renderTarget);
    }

    private void RenderOffscreenMarkers()
    {
        double range = game.State.Submarine.OffscreenMarkerRange;
        if (range <= 0) return;
        double scale = 2 * Math.Max(1, Math.Round(InterfacePixelScale)), padding = 2 * scale;
        double margin = art.VesselCullRadius * Camera.Zoom;
        for (int i = 1; i < game.State.Vessels.Count; i++)
        {
            var vessel = game.State.Vessels[i];
            if (!vessel.Active || vessel.Health <= 0) continue;
            double dx = game.Map.DeltaX(vessel.Position.X - game.Player.Position.X), dy = vessel.Position.Y - game.Player.Position.Y;
            if (dx * dx + dy * dy > range * range) continue;
            var point = Camera.WorldToScreen(vessel.Position);
            if (point.X >= -margin && point.X <= Width + margin && point.Y >= -margin && point.Y <= Height + margin &&
                art.VesselBounds(vessel, point, Camera.Zoom).IntersectsWith(ClientRectangle)) continue;
            int id = Simulation.ContactSprite(vessel.Type);
            var sprite = game.Content.Sprites[id];
            double left = padding + sprite.AnchorX * scale, right = Width - padding - (sprite.Width - sprite.AnchorX) * scale;
            double top = padding + sprite.AnchorY * scale, bottom = Height - padding - (sprite.Height - sprite.AnchorY) * scale;
            if (right < left || bottom < top) continue;
            DrawSprite(id, Math.Clamp(point.X, left, right), Math.Clamp(point.Y, top, bottom), scale);
        }
    }

    private void RenderCockpitOverlay()
    {
        if (!ShowCockpitOverlay) return;
        cockpitOverlayBitmap ??= new Bitmap(176, 52, PixelFormat.Format32bppPArgb);
        using (var cg = Graphics.FromImage(cockpitOverlayBitmap))
        {
            cg.Clear(Color.Transparent);
            art.PaintCockpit(cg, game);
        }
        Release(ref d2dCockpitBitmap);
        d2dCockpitBitmap = CreateBitmapFromGdi(renderTarget, cockpitOverlayBitmap);
        int dashHeight = Math.Max(1, (int)Math.Round(86 * InterfacePixelScale));
        int scale = Math.Max(1, (dashHeight - 8) / 52);
        int cw = 176 * scale, ch = 52 * scale;
        int margin = Math.Max(12, (int)Math.Round(16 * DeviceDpi / 96f));
        float cx = (Width - cw) / 2f, cy = Math.Max(0f, Height - ch - margin);
        DrawBitmap(renderTarget, d2dCockpitBitmap, new D2D1_RECT_F(cx, cy, cx + cw, cy + ch));
    }

    private double MouseBearing(WorldPoint point) => Simulation.Normalize(Math.Atan2(point.Y - game.Player.Position.Y, game.Map.DeltaX(point.X - game.Player.Position.X)) * 180 / Math.PI);
    public void NavigateOrTurn(WorldPoint target)
    {
        if (game.State.Paused || game.NoticePaused) { CenterOn(target); return; }
        if (game.State.NavigationMode == NavigationMode.Target)
        {
            navigationRipples.Add(new(target, 0, 16, .75));
            game.NavigateTo(target);
        }
        else game.Execute(new(CommandKind.Heading, MouseBearing(target)));
        Changed?.Invoke(); Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); Focus();
        if (EditorMode && e.Button != MouseButtons.Middle) { EditorDown?.Invoke(e); return; }
        if (e.Button == MouseButtons.Middle) { dragging = true; middleMoved = false; middleOrigin = last = e.Location; Capture = true; return; }
        var target = Camera.MapPoint(new(e.X, e.Y));
        if (target.X < 0 || target.X >= game.Map.Width || target.Y < 0 || target.Y >= game.Map.Height) return;
        if (e.Button == MouseButtons.Left)
        {
            if (game.State.Realistic && game.State.AttackMode)
            {
                game.Execute(new(CommandKind.Aim, MouseBearing(target)));
                game.Execute(new(CommandKind.Fire));
            }
            else NavigateOrTurn(target);
        }
        if (e.Button == MouseButtons.Right && game.State.Realistic) game.Execute(new(CommandKind.AttackMode));
        Invalidate(); Changed?.Invoke();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (EditorMode && !dragging) { EditorMove?.Invoke(e); return; }
        if (!dragging)
        {
            if (game.State.Realistic && game.State.AttackMode)
            {
                var point = Camera.MapPoint(new(e.X, e.Y));
                game.Execute(new(CommandKind.Aim, MouseBearing(point)));
            }
            return;
        }
        if (!middleMoved)
        {
            if (Math.Abs(e.X - middleOrigin.X) < SystemInformation.DragSize.Width / 2 && Math.Abs(e.Y - middleOrigin.Y) < SystemInformation.DragSize.Height / 2) return;
            middleMoved = true; Follow = false;
        }
        Camera.Center = new(Camera.Center.X - (e.X - last.X) / Camera.Zoom, Camera.Center.Y - (e.Y - last.Y) / (Camera.Zoom * .75));
        last = e.Location; Invalidate(); Changed?.Invoke();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (EditorMode && e.Button != MouseButtons.Middle) { EditorUp?.Invoke(e); return; }
        if (e.Button == MouseButtons.Middle && dragging)
        {
            bool recenter = !middleMoved; dragging = false; Capture = false;
            if (recenter) Recenter();
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) dragging = false; }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Control) != 0) { ZoomInterface?.Invoke(e.Delta); return; }
        SetWorldZoom(Camera.NextScale(game.Map, e.Delta > 0), e.Location);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            game.VisualInterest = null;
            if (cachedMapRef != null) cachedMapRef.Changed -= TerrainChanged;
            DiscardDeviceResources();
            Release(ref textFormat);
            Release(ref smallTextFormat);
            for (int i = 0; i < strokeStyles.Length; i++) Release(ref strokeStyles[i]);
            Release(ref dwriteFactory);
            Release(ref d2dFactory);
            foreach (var img in gdiSprites.Values) img.Dispose();
            cockpitOverlayBitmap?.Dispose();
            editorLayer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
