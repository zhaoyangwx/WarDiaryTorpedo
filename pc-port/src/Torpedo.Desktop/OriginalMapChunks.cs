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

    internal static Bitmap TerrainOverview(LegacyMap map, Size size)
    {
        Color[] palette = [Color.FromArgb(0, 28, 29), Color.FromArgb(0, 40, 43),
            Color.FromArgb(30, 70, 73), Color.FromArgb(120, 146, 148)];
        var image = new Bitmap(size.Width, size.Height);
        for (int y = 0; y < size.Height; y++)
            for (int x = 0; x < size.Width; x++)
                image.SetPixel(x, y, palette[map.DepthAt((x + .5) * map.Width / size.Width,
                    (y + .5) * map.Height / size.Height)]);
        return image;
    }
}
