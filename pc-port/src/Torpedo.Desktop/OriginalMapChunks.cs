using System.Drawing.Imaging;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class OriginalArt
{
    private const int MapChunkSize = 32;
    private readonly Dictionary<(int X, int Y), (Bitmap Image, Bitmap? HalfSize, long LastFrame)> mapChunks = [];
    private readonly Dictionary<(int Base, int Shore, int Overlay, int East, int South, int SouthEast), Bitmap> mapTileImages = [];
    private long mapFrame;
    private Dictionary<(int, int), RegionalPlace> chunkDecorations = [];

    internal static bool UsesMapChunks(LegacyMap map) => (long)map.Width * map.Height > 30_000_000;

    private void ClearMapChunks()
    {
        foreach (var chunk in mapChunks.Values)
        {
            chunk.Image.Dispose();
            chunk.HalfSize?.Dispose();
        }
        mapChunks.Clear();
    }

    private void DrawMapChunks(Graphics graphics, LegacyMap map, int originX, int originY, double zoom, Size viewport)
    {
        double stepX = MapChunkSize * 24 * zoom, stepY = MapChunkSize * 18 * zoom;
        int firstX = Math.Max(0, (int)Math.Floor(-originX / stepX));
        int firstY = Math.Max(0, (int)Math.Floor(-originY / stepY));
        int lastX = Math.Min((map.Columns - 2) / MapChunkSize, (int)Math.Ceiling((viewport.Width - originX) / stepX) - 1);
        int lastY = Math.Min((map.Rows - 2) / MapChunkSize, (int)Math.Ceiling((viewport.Height - originY) / stepY) - 1);
        if (firstX > lastX || firstY > lastY) return;
        long frame = ++mapFrame;
        for (int y = firstY; y <= lastY; y++)
            for (int x = firstX; x <= lastX; x++)
            {
                if (!mapChunks.TryGetValue((x, y), out var cached))
                {
                    int startX = x * MapChunkSize, startY = y * MapChunkSize;
                    int columns = Math.Min(MapChunkSize, map.Columns - 1 - startX);
                    int rows = Math.Min(MapChunkSize, map.Rows - 1 - startY);
                    var chunk = new Bitmap(columns * 24, rows * 18, PixelFormat.Format32bppPArgb);
                    using var target = Graphics.FromImage(chunk);
                    Configure(target);
                    target.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    target.Clear(Color.FromArgb(38, 83, 107));
                    for (int row = 0; row < rows; row++)
                        for (int column = 0; column < columns; column++)
                            RenderMapTile(target, map, chunkDecorations, startX + column, startY + row, column * 24, row * 18, null, cacheTile: true);
                    cached = (chunk, null, frame);
                }
                if (zoom == .5 && cached.HalfSize == null)
                {
                    cached.HalfSize = new Bitmap(cached.Image.Width / 2, cached.Image.Height / 2, PixelFormat.Format32bppPArgb);
                    using var target = Graphics.FromImage(cached.HalfSize);
                    Configure(target);
                    target.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    DrawMapBitmap(target, cached.Image, 0, 0, .5, cached.HalfSize.Size);
                }
                cached.LastFrame = frame;
                mapChunks[(x, y)] = cached;
                if (zoom * 2 != Math.Truncate(zoom * 2))
                {
                    // Adjacent chunks share rounded edges at fractional fit scales.
                    int X(int pixel) => originX + (int)Math.Round((x * MapChunkSize * 24 + pixel) * zoom);
                    int Y(int pixel) => originY + (int)Math.Round((y * MapChunkSize * 18 + pixel) * zoom);
                    var dest = Rectangle.FromLTRB(X(0), Y(0), X(cached.Image.Width), Y(cached.Image.Height));
                    graphics.DrawImage(cached.Image, dest, new Rectangle(Point.Empty, cached.Image.Size), GraphicsUnit.Pixel);
                    continue;
                }
                DrawMapBitmap(graphics, zoom == .5 ? cached.HalfSize! : cached.Image,
                    originX + (int)(x * stepX), originY + (int)(y * stepY), zoom == .5 ? 1 : zoom, viewport);
            }
        // A wide viewport at minimum zoom can need more than 64 chunks.
        // Retain its entire working set and a margin for panning back.
        int limit = Math.Max(128, (lastX - firstX + 1) * (lastY - firstY + 1) + 32);
        if (mapChunks.Count > limit)
            foreach (var entry in mapChunks.OrderBy(item => item.Value.LastFrame).Take(mapChunks.Count - limit).ToArray())
            {
                entry.Value.Image.Dispose();
                entry.Value.HalfSize?.Dispose();
                mapChunks.Remove(entry.Key);
            }
    }

    internal static readonly int[] OverviewColors = [Color.FromArgb(0, 28, 29).ToArgb(), Color.FromArgb(0, 40, 43).ToArgb(),
        Color.FromArgb(30, 70, 73).ToArgb(), Color.FromArgb(120, 146, 148).ToArgb()];

    private int[]? chartColors;
    internal int[] ChartColors => chartColors ??= Enumerable.Range(0, 4).Select(depth =>
    {
        // Sample a uniform original terrain tile with the normal sprite anchors and layers.
        byte packed = (byte)(depth * 0x55);
        var sample = new LegacyMap([2, 0, 2, packed, packed, packed, packed], true);
        using var tile = new Bitmap(24, 18);
        using (var g = Graphics.FromImage(tile))
        {
            Configure(g);
            RenderMapTile(g, sample, [], 0, 0, 0, 0, null);
        }
        int r = 0, gSum = 0, b = 0, count = 0;
        for (int y = 0; y < tile.Height; y++)
            for (int x = 0; x < tile.Width; x++)
            {
                var c = tile.GetPixel(x, y);
                if (c.A == 0) continue;
                r += c.R; gSum += c.G; b += c.B; count++;
            }
        return Color.FromArgb(r / count, gSum / count, b / count).ToArgb();
    }).ToArray();

    internal static Bitmap TerrainOverview(LegacyMap map, Size size, int[]? palette = null, RectangleF? area = null)
    {
        palette ??= OverviewColors;
        var region = area ?? new RectangleF(0, 0, map.Width, map.Height);
        var image = new Bitmap(size.Width, size.Height);
        var data = image.LockBits(new Rectangle(Point.Empty, size), System.Drawing.Imaging.ImageLockMode.WriteOnly, image.PixelFormat);
        try
        {
            int[] row = new int[size.Width];
            for (int y = 0; y < size.Height; y++)
            {
                for (int x = 0; x < size.Width; x++)
                    row[x] = palette[map.DepthAt(region.X + (x + .5) * region.Width / size.Width,
                        region.Y + (y + .5) * region.Height / size.Height)];
                System.Runtime.InteropServices.Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, size.Width);
            }
        }
        finally { image.UnlockBits(data); }
        return image;
    }
}
