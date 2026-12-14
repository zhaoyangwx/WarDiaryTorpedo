using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed partial class OriginalArt
{
    // Each pair represents two opposite water corners with a land centre.
    // Keep both original outer edges and split the overlapping grass inland.
    internal readonly Dictionary<(int, int), (Bitmap Image, int[] Pixels)> DiagonalCoasts = [];

    private void BuildDiagonalCoasts()
    {
        var ids = OriginalTables.TerrainSprites;
        foreach (int first in new[] { 34, 38 })
            for (int a = 0; a < 4; a++)
                for (int b = 0; b < 4; b++)
                {
                    int left = ids[first + a], right = ids[first + 8 + b];
                    var image = new Bitmap(24, 18, PixelFormat.Format32bppPArgb);
                    for (int y = 0; y < 18; y++)
                        for (int x = 0; x < 24; x++)
                        {
                            int row = first == 34 ? y : 17 - y;
                            int id = x * 17 <= row * 23 ? left : right;
                            image.SetPixel(x, y, sprites[id].GetPixel(x, y));
                        }
                    var pixels = new int[24 * 18];
                    var data = image.LockBits(new Rectangle(0, 0, 24, 18), ImageLockMode.ReadOnly, image.PixelFormat);
                    try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
                    finally { image.UnlockBits(data); }
                    DiagonalCoasts.Add((left, right), (image, pixels));
                }
    }
}
