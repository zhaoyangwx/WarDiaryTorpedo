using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class OriginalArt : IDisposable
{
    private readonly LegacyContent content;
    private readonly Dictionary<string, Bitmap> images = [];
    private readonly Dictionary<int, Bitmap> sprites = [];
    private readonly Dictionary<(int Id, int Width, int Height), Bitmap> scaledSprites = [];
    private int scaledPixels;
    private readonly Dictionary<(int Type, int Heading, Depth Depth), (Bitmap Image, Rectangle Bounds)> vesselImages = [];
    private readonly Queue<(int Type, int Heading, Depth Depth)> vesselImageOrder = [];
    private readonly ConcurrentDictionary<(int Type, int Heading, Depth Depth),
        ((int Sprite, int X, int Y)[] Parts, Rectangle Bounds)> vesselGeometry = [];
    public int VesselCullRadius { get; }

    private static (int Type, int Heading, Depth Depth) VesselKey(Vessel vessel, Depth depth) =>
        (vessel.Type, (int)Simulation.Normalize(vessel.Heading), vessel.Type < 3 ? depth : Depth.Surface);

    private ((int Sprite, int X, int Y)[] Parts, Rectangle Bounds) VesselGeometry((int Type, int Heading, Depth Depth) key) =>
        vesselGeometry.GetOrAdd(key, static (value, art) =>
        {
            var parts = art.VesselParts(value.Type, value.Heading, value.Depth).ToArray();
            RectangleF bounds = RectangleF.Empty;
            foreach (var part in parts)
            {
                var box = art.PartBounds(part.Sprite, part.X, part.Y, 1);
                bounds = bounds.IsEmpty ? box : RectangleF.Union(bounds, box);
            }
            return (parts, Rectangle.Ceiling(bounds));
        }, this);

    private (Bitmap Image, Rectangle Bounds) VesselImage(Vessel vessel, Depth depth)
    {
        var key = VesselKey(vessel, depth);
        if (vesselImages.TryGetValue(key, out var cached)) return cached;
        if (vesselImages.Count >= 1024)
        {
            var oldest = vesselImageOrder.Dequeue();
            vesselImages[oldest].Image.Dispose();
            vesselImages.Remove(oldest);
        }
        var (parts, rectangle) = VesselGeometry(key);
        var bitmap = new Bitmap(Math.Max(1, rectangle.Width), Math.Max(1, rectangle.Height), PixelFormat.Format32bppPArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            Configure(graphics);
            foreach (var part in parts) Draw(graphics, part.Sprite, part.X - rectangle.Left, part.Y - rectangle.Top, 1);
        }
        cached = (bitmap, rectangle); vesselImages.Add(key, cached); vesselImageOrder.Enqueue(key); return cached;
    }
    private readonly int[] sine = new int[360];
    public Bitmap Map { get; private set; }
    private LegacyMap? renderedMap;
    private int renderedRevision = -1;
    private readonly HashSet<(int X, int Y)> dirtyTiles = [];
    public OriginalArt(LegacyContent content)
    {
        this.content = content;
        int spriteReach = OriginalTables.HullSprites.Concat(OriginalTables.DeckSprites)
            .SelectMany(ids => ids).Where(id => id >= 0).Distinct().Select(id => content.Sprites[id])
            .Max(s => Math.Max(Math.Max(Math.Abs(s.AnchorX), Math.Abs(s.Width - s.AnchorX)),
                Math.Max(Math.Abs(s.AnchorY), Math.Abs(s.Height - s.AnchorY))));
        VesselCullRadius = OriginalTables.SegmentCounts.Max() * Math.Max(4, content.Sprites[4].Width) / 2 + spriteReach + 8;
        foreach (string name in content.Sprites.Values.Select(s => s.File).Distinct())
        {
            using var source = new Bitmap(content.AssetPath(name));
            images.Add(name, new Bitmap(source));
        }
        foreach (var sprite in content.Sprites.Values)
        {
            if (sprite.X >= images[sprite.File].Width || sprite.Y >= images[sprite.File].Height)
                throw new InvalidDataException("精灵起点超出原图：" + sprite.Id);
            var image = images[sprite.File];
            // Convert once at scene creation, including all torpedo/effect
            // frames. Repeated tiny alpha blits never resample a whole atlas.
            sprites.Add(sprite.Id, image.Clone(new Rectangle(sprite.X, sprite.Y, Math.Min(sprite.Width, image.Width - sprite.X),
                Math.Min(sprite.Height, image.Height - sprite.Y)), PixelFormat.Format32bppPArgb));
        }
        int velocity = 20520, position = 0;
        for (int i = 0; i < 360; i++) { int n = position / 57; position += (velocity -= n) / 57; sine[i] = n; }
        Map = new Bitmap(content.Map.Width, content.Map.Height * 3 / 4, PixelFormat.Format32bppPArgb);
        BuildDiagonalCoasts();
        EnsureMap(content.Map);
    }
    private RegionalPlace[]? renderedPlaces;
    private readonly Dictionary<(int Sprite, int QuarterTurns, bool MirrorX, bool OverlayOnly), Bitmap> placeOverlays = [];
    internal void DrawPlaceOverlay(Graphics graphics, RegionalPlace place, int x, int y)
    {
        int sprite = place.TileSprite;
        var key = (sprite, place.QuarterTurns, place.MirrorX, place.OverlayOnly);
        if (!placeOverlays.TryGetValue(key, out var overlay))
        {
            overlay = new Bitmap(sprites[sprite]);
            for (int py = 0; place.OverlayOnly && py < overlay.Height; py++)
                for (int px = 0; px < overlay.Width; px++)
                {
                    var pixel = overlay.GetPixel(px, py);
                    bool grass = pixel.G > pixel.R * 1.3 && pixel.G > pixel.B * 1.3;
                    bool water = pixel.B > pixel.R * 1.4 && pixel.G > pixel.R * 1.4;
                    if (grass || water && !IsHarbourBasin(sprite, px, py, pixel))
                        overlay.SetPixel(px, py, Color.Transparent);
                }
            overlay.RotateFlip(place.QuarterTurns switch
            {
                1 => RotateFlipType.Rotate90FlipNone,
                2 => RotateFlipType.Rotate180FlipNone,
                3 => RotateFlipType.Rotate270FlipNone,
                _ => place.MirrorX ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipNone,
            });
            placeOverlays.Add(key, overlay);
        }
        var region = content.Sprites[sprite];
        var bounds = new Rectangle(x - region.AnchorX, y - region.AnchorY, region.Width, region.Height);
        if (place.QuarterTurns % 2 == 0) graphics.DrawImageUnscaled(overlay, bounds.Location);
        else graphics.DrawImage(overlay, bounds, 0, 0, overlay.Width, overlay.Height, GraphicsUnit.Pixel);
    }
    // Basin pixels are part of the harbour art. Water outside the basin
    // exposes the surrounding map so the dock can fit differently shaped shores.
    private static bool IsHarbourBasin(int sprite, int x, int y, Color pixel) =>
        pixel is { R: 0, G: 116, B: 186, A: 255 } && sprite switch
        {
            386 or 390 or 392 => true,
            387 => x >= 7,
            388 => x is >= 9 and <= 19,
            389 => y >= 6 && x is >= 5 and <= 16,
            393 => y >= 5 && x is >= 5 and <= 19,
            _ => false,
        };
    public void EnsureMap(LegacyMap map, RegionalPlace[]? places = null)
    {
        bool samePlaces = ReferenceEquals(places, renderedPlaces);
        if (ReferenceEquals(renderedMap, map) && samePlaces && renderedRevision == map.Revision) return;
        bool full = !ReferenceEquals(renderedMap, map) || !samePlaces || dirtyTiles.Count == 0 || dirtyTiles.Count > 200;
        renderedPlaces = places;
        Dictionary<(int, int), RegionalPlace> decorations = [];
        if (map.IsCustom && places != null)
            foreach (var place in places)
                if (place.TileSprite != 0)
                    decorations[((int)place.Position.X / 24, (int)place.Position.Y / 24)] = place;
        if (!ReferenceEquals(renderedMap, map))
        {
            if (renderedMap != null) renderedMap.Changed -= TerrainChanged;
            map.Changed += TerrainChanged; dirtyTiles.Clear();
        }
        renderedMap = map; renderedRevision = map.Revision;
        if (UsesMapChunks(map))
        {
            if (full) ClearMapChunks();
            else foreach (var cell in dirtyTiles)
                if (mapChunks.Remove((cell.X / MapChunkSize, cell.Y / MapChunkSize), out var oldChunk))
                {
                    oldChunk.Image.Dispose();
                    oldChunk.HalfSize?.Dispose();
                }
            chunkDecorations = decorations;
            dirtyTiles.Clear();
            return;
        }
        ClearMapChunks();
        if (Map.Width != map.Width || Map.Height != map.Height * 3 / 4)
        {
            var replacement = new Bitmap(map.Width, map.Height * 3 / 4, PixelFormat.Format32bppPArgb);
            Map.Dispose();
            Map = replacement;
        }
        using var g = Graphics.FromImage(Map); Configure(g);
        using var background = new SolidBrush(Color.FromArgb(38, 83, 107));
        if (full) g.Clear(background.Color);
        if (full)
        {
            for (int y = 0; y < map.Rows - 1; y++)
                for (int x = 0; x < map.Columns - 1; x++)
                    RenderMapTile(g, map, decorations, x, y, x * 24, y * 18, null);
        }
        else
            foreach (var (x, y) in dirtyTiles)
                if (x >= 0 && x < map.Columns - 1 && y >= 0 && y < map.Rows - 1)
                    RenderMapTile(g, map, decorations, x, y, x * 24, y * 18, background);
        dirtyTiles.Clear();
    }

    private void RenderMapTile(Graphics g, LegacyMap map, Dictionary<(int, int), RegionalPlace> decorations,
        int x, int y, int px, int py, Brush? clear, bool cacheTile = false)
    {
        int[] tile = map.Tile(x, y);
        int harbour = -1;
        for (int i = 0; !map.IsCustom && i < OriginalTables.HarbourX.Length; i++)
            if (OriginalTables.HarbourX[i] == x && OriginalTables.HarbourY[i] == y) { harbour = i; tile[2] = OriginalTables.HarbourSprites[i]; break; }
        if (decorations.TryGetValue((x, y), out var decoration) && !decoration.OverlayOnly)
        {
            if (decoration.TileSprite == 337 && map.LandTile(x, y)) tile[0] = decoration.TileSprite;
            if (decoration.TileSprite != 337)
            {
                harbour = decoration.TileSprite;
                tile[2] = decoration.MirrorX ? -1 : decoration.TileSprite;
            }
        }
        bool fillWater = !map.LandTile(x, y) && harbour < 0;
        var layers = (Base: tile[0], Shore: tile[1], Overlay: tile[2],
            East: fillWater ? map.BaseTile(x + 1, y) : -1,
            South: fillWater ? map.BaseTile(x, y + 1) : -1,
            SouthEast: fillWater ? map.BaseTile(x + 1, y + 1) : -1);
        if (cacheTile && decoration == null)
        {
            if (!mapTileImages.TryGetValue(layers, out var image) && mapTileImages.Count < 2048)
            {
                image = new Bitmap(24, 18, PixelFormat.Format32bppPArgb);
                using var target = Graphics.FromImage(image);
                Configure(target);
                target.Clear(Color.FromArgb(38, 83, 107));
                DrawLayers(target, 0, 0);
                mapTileImages.Add(layers, image);
            }
            if (image != null)
            {
                g.DrawImageUnscaled(image, px, py);
                return;
            }
        }
        var previousMode = g.CompositingMode;
        g.CompositingMode = CompositingMode.SourceOver;
        // Adjacent water and shore overlays can extend past the tile edge.
        g.SetClip(new Rectangle(px, py, 24, 18));
        if (clear != null) g.FillRectangle(clear, px, py, 24, 18);
        DrawLayers(g, px, py);
        if (decoration != null && (decoration.MirrorX || decoration.OverlayOnly &&
            (decoration.TileSprite != 337 || map.LandTile(x, y))))
            DrawPlaceOverlay(g, decoration, px, py);
        g.ResetClip();
        g.CompositingMode = previousMode;

        void DrawLayers(Graphics target, int left, int top)
        {
            if (layers.Base >= 0) Draw(target, layers.Base, left, top, 1);
            if (layers.East >= 0) Draw(target, layers.East, left + 24, top, 1);
            if (layers.South >= 0) Draw(target, layers.South, left, top + 18, 1);
            if (layers.SouthEast >= 0) Draw(target, layers.SouthEast, left + 24, top + 18, 1);
            if (layers.Overlay >= 0 && DiagonalCoasts.TryGetValue((layers.Shore, layers.Overlay), out var coast))
            {
                target.DrawImageUnscaled(coast.Image, left, top);
                return;
            }
            if (layers.Shore >= 0) Draw(target, layers.Shore, left, top, 1);
            if (layers.Overlay >= 0) Draw(target, layers.Overlay, left, top, 1);
        }
    }
    private void TerrainChanged(TerrainEdit edit)
    {
        // Shoreline selection and adjacent water fills sample neighbouring
        // cells. Invalidate that neighbourhood, not the entire world bitmap.
        for (int y = edit.Row - 2; y <= edit.Row + 1; y++)
            for (int x = edit.Column - 2; x <= edit.Column + 1; x++) dirtyTiles.Add((x, y));
    }
    private Bitmap? chartOverview;
    private LegacyMap? chartMap;
    private int chartRevision;

    public void DrawChart(Graphics graphics, Camera camera, LegacyMap map, Size viewport)
    {
        var clip = camera.HorizontalInset;
        var saved = clip > 0 ? graphics.Save() : null;
        if (saved != null) graphics.IntersectClip(new RectangleF((float)clip, 0, (float)(viewport.Width - 2 * clip), viewport.Height));
        var origin = camera.Project(default);
        DrawMap(graphics, origin, camera.Zoom, viewport);
        if (camera.ExtraStrip != 0)
            DrawMap(graphics, new(origin.X + camera.ExtraStrip * map.Width * camera.Zoom, origin.Y), camera.Zoom, viewport);
        if (saved != null) graphics.Restore(saved);
    }

    public void DrawMap(Graphics graphics, WorldPoint origin, double zoom, Size viewport)
    {
        int x = (int)Math.Round(origin.X), y = (int)Math.Round(origin.Y);
        var previousMode = graphics.CompositingMode;
        graphics.CompositingMode = CompositingMode.SourceCopy;
        try
        {
            if (renderedMap is LegacyMap large && UsesMapChunks(large) && zoom < .5)
            {
                if (chartOverview == null || chartMap != large || chartRevision != large.Revision)
                {
                    chartOverview?.Dispose();
                    chartOverview = TerrainOverview(large, new(large.Columns - 1, large.Rows - 1), ChartColors);
                    chartMap = large;
                    chartRevision = large.Revision;
                }
                graphics.DrawImage(chartOverview, new RectangleF((float)origin.X, (float)origin.Y,
                    (float)(large.Width * zoom), (float)(large.Height * .75 * zoom)));
            }
            else if (renderedMap is LegacyMap map && UsesMapChunks(map)) DrawMapChunks(graphics, map, x, y, zoom, viewport);
            else if (zoom * 2 != Math.Truncate(zoom * 2))
                graphics.DrawImage(Map, new RectangleF((float)origin.X, (float)origin.Y,
                    (float)(Map.Width * zoom), (float)(Map.Height * zoom)), new Rectangle(Point.Empty, Map.Size), GraphicsUnit.Pixel);
            else DrawMapBitmap(graphics, Map, x, y, zoom, viewport);
        }
        finally { graphics.CompositingMode = previousMode; }
    }

    private static void DrawMapBitmap(Graphics graphics, Bitmap bitmap, int x, int y, double zoom, Size viewport)
    {
        // Crop before scaling. Keep source edges aligned to whole destination
        // pixels, including pairs of source pixels at 0.5×.
        int grid = zoom < 1 ? 2 : 1;
        double step = grid * zoom;
        var source = Rectangle.FromLTRB(grid * (int)Math.Floor(-x / step), grid * (int)Math.Floor(-y / step),
            grid * (int)Math.Ceiling((viewport.Width - x) / step), grid * (int)Math.Ceiling((viewport.Height - y) / step));
        source.Intersect(new Rectangle(Point.Empty, bitmap.Size));
        if (source.Width <= 0 || source.Height <= 0) return;
        graphics.DrawImage(bitmap, new Rectangle(x + (int)(source.X * zoom), y + (int)(source.Y * zoom),
            (int)(source.Width * zoom), (int)(source.Height * zoom)), source, GraphicsUnit.Pixel);
    }
    public static void Configure(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
        g.CompositingQuality = CompositingQuality.HighSpeed;
    }
    public void Draw(Graphics g, int id, double x, double y, double scale)
    {
        var s = content.Sprites[id];
        // Five original rectangles extend one row below the PNG. MIDP clips the
        // image at its edge; preserve the indexed anchor and leave that row blank.
        var image = sprites[id];
        int width = image.Width, height = image.Height;
        var dest = new Rectangle((int)Math.Round(x - s.AnchorX * scale), (int)Math.Round(y - s.AnchorY * scale),
            Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
        if (dest.Width == width && dest.Height == height) { g.DrawImageUnscaled(image, dest.Location); return; }
        var key = (id, dest.Width, dest.Height);
        if (!scaledSprites.TryGetValue(key, out var scaled) && scaledSprites.Count < 512 &&
            (long)dest.Width * dest.Height + scaledPixels <= 4 * 1024 * 1024)
        {
            scaled = new Bitmap(dest.Width, dest.Height, PixelFormat.Format32bppPArgb);
            using (var target = Graphics.FromImage(scaled))
            {
                Configure(target); target.CompositingMode = CompositingMode.SourceCopy;
                target.DrawImage(image, new Rectangle(0, 0, dest.Width, dest.Height), 0, 0, width, height, GraphicsUnit.Pixel);
            }
            scaledSprites.Add(key, scaled); scaledPixels += dest.Width * dest.Height;
        }
        if (scaled != null) g.DrawImageUnscaled(scaled, dest.Location);
        else g.DrawImage(image, dest, 0, 0, width, height, GraphicsUnit.Pixel);
    }
    public void DrawImage(Graphics g, string file, Rectangle rect) => g.DrawImage(images[file], rect);

    // Original a.b(Graphics,byte): compose directional hull/deck slices, using
    // original segment tables, original integer sine approximation and anchors.
    private IEnumerable<(int Sprite, int X, int Y)> VesselParts(int vesselType, int heading, Depth depth)
    {
        int type = OriginalTables.TypeMap[vesselType];
        int angle = (heading + 11) % 360 / 22 % 16;
        int count = OriginalTables.SegmentCounts[type];
        int sin = sine[heading], cos = sine[(heading + 90) % 360];
        int length = count * (type < 3 ? 4 : content.Sprites[4].Width);
        int halfX = (length >> 1) * cos / 360, halfY = (length >> 1) * sin / 360;
        int sx = unchecked((short)(length * cos)), sy = unchecked((short)(length * sin));
        int remainderX = sx % count, remainderY = sy % count;
        sx /= count; sy /= count;
        int startX = -halfX + (sx / 360 >> 1), startY = -halfY + (sy / 360 >> 1);
        for (int pass = 0; pass < 2; pass++)
        {
            for (int part = 0; part < count; part++)
            {
                int bank = OriginalTables.HullOffsets[type] + (type < 3 ? (int)depth * 16 : 0);
                int id = pass == 0 ? OriginalTables.HullSprites[bank + angle][OriginalTables.HullSegments[type][part]]
                    : OriginalTables.DeckSprites[type][part];
                if (pass == 1 && type < 3 && part == count / 2)
                    id = depth switch { Depth.Surface => 67, Depth.Periscope => 72, _ => -1 };
                if (id < 0) continue;
                int x = startX + part * (sx + (remainderX > 0 ? 1 : 0)) / 360;
                int y = startY + part * (sy + (remainderY > 0 ? 1 : 0)) / 360;
                if (remainderX > 0) remainderX--; if (remainderY > 0) remainderY--;
                yield return (id, x, y);
            }
        }
    }
    private RectangleF PartBounds(int id, double x, double y, double scale)
    {
        var sprite = content.Sprites[id];
        return new((float)(x - sprite.AnchorX * scale), (float)(y - sprite.AnchorY * scale), (float)(sprite.Width * scale), (float)(sprite.Height * scale));
    }
    public RectangleF VesselBounds(Vessel vessel, WorldPoint point, double scale, Depth depth = Depth.Surface)
    {
        var bounds = VesselGeometry(VesselKey(vessel, depth)).Bounds;
        return new((float)(point.X + bounds.Left * scale), (float)(point.Y + bounds.Top * scale),
            (float)(bounds.Width * scale), (float)(bounds.Height * scale));
    }
    public void DrawVessel(Graphics g, Vessel vessel, WorldPoint point, double scale, Depth depth = Depth.Surface)
    {
        if (vessel.Health > 0)
        {
            var cached = VesselImage(vessel, depth);
            var destination = new Rectangle((int)Math.Round(point.X + cached.Bounds.Left * scale), (int)Math.Round(point.Y + cached.Bounds.Top * scale),
                Math.Max(1, (int)Math.Round(cached.Image.Width * scale)), Math.Max(1, (int)Math.Round(cached.Image.Height * scale)));
            g.DrawImage(cached.Image, destination, 0, 0, cached.Image.Width, cached.Image.Height, GraphicsUnit.Pixel);
            return;
        }
        foreach (var part in VesselGeometry(VesselKey(vessel, depth)).Parts)
        {
            var sprite = content.Sprites[part.Sprite]; var image = sprites[part.Sprite];
            float remaining = (float)Math.Clamp(vessel.SinkingRemaining / 5, 0, 1);
            if (remaining <= 0) continue;
            // Crop the source directly instead of pushing a GDI+ clip region
            // for every hull/deck slice of every sinking ship, every frame.
            float width = image.Width * remaining, height = image.Height * remaining;
            var destination = new RectangleF((float)(point.X + (part.X - sprite.AnchorX) * scale),
                (float)(point.Y + (part.Y - sprite.AnchorY) * scale), (float)(width * scale), (float)(height * scale));
            g.DrawImage(image, destination, new RectangleF(0, 0, width, height), GraphicsUnit.Pixel);
        }
    }
    public void Dispose()
    {
        chartOverview?.Dispose();
        if (renderedMap != null) renderedMap.Changed -= TerrainChanged;
        foreach (var entry in vesselImages.Values) entry.Image.Dispose();
        ClearMapChunks();
        foreach (var tile in mapTileImages.Values) tile.Dispose();
        foreach (var coast in DiagonalCoasts.Values) coast.Image.Dispose();
        Map.Dispose(); foreach (var image in scaledSprites.Values) image.Dispose();
        strategicBackdrop?.Dispose();
        foreach (var image in placeOverlays.Values) image.Dispose();
        foreach (var image in sprites.Values) image.Dispose(); foreach (var image in images.Values) image.Dispose();
    }
}

