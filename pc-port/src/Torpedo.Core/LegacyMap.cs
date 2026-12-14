// Shoreline tile decisions translated from original a.a(int,int,int[]).
namespace Torpedo.Core;

public sealed partial class LegacyMap
{
    public const int MaxCustomColumns = 2401;
    public const int MaxCustomRows = 1201;
    public const int MaxCustomFileBytes = 5 + MaxCustomColumns * MaxCustomRows;
    private readonly byte[][] cells;
    public int Columns { get; }
    public int Rows { get; }
    public bool IsCustom { get; }
    public int Width => (Columns - 1) * 24;
    public int Height => (Rows - 1) * 24;
    public bool WrapX { get; }
    public double NormalizeX(double x) => WrapX ? x - Width * Math.Floor(x / Width) : x;
    public double BoundX(double x) => WrapX ? NormalizeX(x) : Math.Clamp(x, 0, Width - 1);
    public double DeltaX(double delta) => WrapX ? Math.IEEERemainder(delta, Width) : delta;
    public WorldPoint Nearest(WorldPoint from, WorldPoint to) =>
        WrapX ? new(from.X + DeltaX(to.X - from.X), to.Y) : to;
    public double Distance(WorldPoint from, WorldPoint to) => from.Distance(Nearest(from, to));

    public LegacyMap(byte[] bytes, bool isCustom = false, bool wrapX = false)
    {
        var r = new BigEndianReader(bytes);
        Columns = r.Byte();
        bool wide = Columns == 0 && isCustom;
        if (wide) Columns = r.UInt16();
        Rows = r.UInt16();
        IsCustom = isCustom;
        WrapX = isCustom && wrapX;
        if (isCustom && (Columns > MaxCustomColumns || Rows > MaxCustomRows))
            throw new InvalidDataException("自定义战区最多 2400 × 1200 格。");
        if (Columns < 2 || Rows < 2 || bytes.Length != (wide ? 5 : 3) + Columns * Rows)
            throw new InvalidDataException("Invalid original map.");
        cells = Enumerable.Range(0, Columns).Select(_ => r.Bytes(Rows)).ToArray();
        if (WrapX) cells[^1] = cells[0]; // duplicate sampling column, not an extra playable tile
    }
    public byte[] Crop(int left, int top, int columns, int rows)
    {
        if (left < 0 || top < 0 || columns < 2 || rows < 2 || columns > Columns - left || rows > Rows - top)
            throw new ArgumentException("战区超出底图范围。");
        var bytes = CreateBlank(columns, rows);
        int header = columns > byte.MaxValue ? 5 : 3;
        for (int x = 0; x < columns; x++)
            cells[left + x].AsSpan(top, rows).CopyTo(bytes.AsSpan(header + x * rows, rows));
        return bytes;
    }
    public static byte[] CreateBlank(int columns, int rows)
    {
        if (columns is < 2 or > MaxCustomColumns || rows is < 2 or > MaxCustomRows)
            throw new ArgumentOutOfRangeException(nameof(columns), "自定义战区最多 2400 × 1200 格。");
        bool wide = columns > byte.MaxValue;
        var bytes = new byte[(wide ? 5 : 3) + columns * rows];
        if (wide) System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(1), (ushort)columns);
        else bytes[0] = (byte)columns;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(wide ? 3 : 1), (ushort)rows);
        return bytes;
    }
    public int DepthAt(double x, double y)
    {
        x = NormalizeX(x);
        if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
        // Original lookup: each packed cell contains four 12-unit samples,
        // with 6/18-unit nearest-sample thresholds.
        int sampleX = ((int)x + 6) / 12, sampleY = ((int)y + 6) / 12;
        int packed = cells[sampleX / 2][sampleY / 2];
        int shift = 6 - (sampleY % 2) * 4 - (sampleX % 2) * 2;
        return packed >> shift & 3;
    }
    public bool LandTile(int x, int y) => (cells[x][y] >> 6 & 3) == 3 && (cells[x+1][y] >> 6 & 3) == 3 && (cells[x][y+1] >> 6 & 3) == 3 && (cells[x+1][y+1] >> 6 & 3) == 3;
    public int BaseTile(int x, int y)
    {
        if (WrapX && x == Columns - 1) x = 0;
        if (x < 0 || y < 0 || x >= Columns - 1 || y >= Rows - 1) return -1;
        int value = cells[x][y] >> 6 & 3;
        if (value < 3) return OriginalTables.TerrainSprites[value == 0 ? 51 : value == 1 ? 50 : 1];
        int[] counts = new int[4];
        foreach (int yy in new[] { 0, 1, 2 })
            foreach (int xx in new[] { 0, 1, 2 })
                counts[cells[x + xx / 2][y + yy / 2] >> (6 - (yy % 2) * 4 - (xx % 2) * 2) & 3]++;
        int best = counts[2] > counts[1] ? counts[2] > counts[0] ? 2 : 0 : counts[1] > counts[0] ? 1 : 0;
        return OriginalTables.TerrainSprites[best == 0 ? 51 : best == 1 ? 50 : 1];
    }
    public int[] Tile(int x, int y)
    {
        int[] result = [-1, -1, -1];
        if (x < 0 || y < 0 || x >= Columns - 1 || y >= Rows - 1) return result;
        SelectTile(x, y, result); return result;
    }
    private void SelectTile(int n2, int n3, int[] nArray)
    {
        nArray[0] = -1;
        nArray[1] = -1;
        nArray[2] = -1;
        int vL = (byte)(cells[n2][n3] >> 6 & 3);
        int vM = (byte)(cells[n2][n3] >> 4 & 3);
        int vN = (byte)(cells[n2 + 1][n3] >> 6 & 3);
        int vO = (byte)(cells[n2][n3] >> 2 & 3);
        int vP = (byte)(cells[n2][n3] & 3);
        int vQ = (byte)(cells[n2 + 1][n3] >> 2 & 3);
        int vR = (byte)(cells[n2][n3 + 1] >> 6 & 3);
        int vS = (byte)(cells[n2][n3 + 1] >> 4 & 3);
        int vT = (byte)(cells[n2 + 1][n3 + 1] >> 6 & 3);
        if (vL == 3 && vR == 3 && vN == 3 && vT == 3) {
            
            int sprite = OriginalTables.LandSprites[n2 * n3 % OriginalTables.LandSprites.Length];
            nArray[0] = IsCustom && sprite == 337 ? 333 : sprite;
            return;
        }
        nArray[0] = BaseTile(n2, n3);
        if (vL != 3 && vR != 3 && vN != 3 && vT != 3) {
            return;
        }
        if (vL == 3 && vR != 3 && vN != 3 && vT != 3) {
            if (vM != 3 && vO != 3) {
                nArray[1] = OriginalTables.TerrainSprites[2];
                return;
            }
            if (vM == 3 && vO != 3) {
                nArray[1] = OriginalTables.TerrainSprites[3];
                return;
            }
            if (vM != 3 && vO == 3) {
                nArray[1] = OriginalTables.TerrainSprites[4];
                return;
            }
            if (vM != 3 || vO != 3) return;
            nArray[1] = OriginalTables.TerrainSprites[5];
            return;
        }
        if (vL != 3 && vN == 3 && vR != 3 && vT != 3) {
            if (vM != 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[6];
                return;
            }
            if (vM == 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[7];
                return;
            }
            if (vM != 3 && vQ == 3) {
                nArray[1] = OriginalTables.TerrainSprites[8];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[9];
            return;
        }
        if (vL != 3 && vN != 3 && vR != 3 && vT == 3) {
            if (vQ != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[10];
                return;
            }
            if (vQ == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[11];
                return;
            }
            if (vQ != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[12];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[13];
            return;
        }
        if (vL != 3 && vN != 3 && vR == 3 && vT != 3) {
            if (vO != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[14];
                return;
            }
            if (vO == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[15];
                return;
            }
            if (vO != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[16];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[17];
            return;
        }
        if (vL == 3 && vN == 3 && vR != 3 && vT != 3) {
            if (vO != 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[18];
                return;
            }
            if (vO == 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[19];
                return;
            }
            if (vO != 3 && vQ == 3) {
                nArray[1] = OriginalTables.TerrainSprites[20];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[21];
            return;
        }
        if (vL != 3 && vN == 3 && vR != 3 && vT == 3) {
            if (vM != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[22];
                return;
            }
            if (vM == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[23];
                return;
            }
            if (vM != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[24];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[25];
            return;
        }
        if (vL != 3 && vN != 3 && vR == 3 && vT == 3) {
            if (vO != 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[26];
                return;
            }
            if (vO == 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[27];
                return;
            }
            if (vO != 3 && vQ == 3) {
                nArray[1] = OriginalTables.TerrainSprites[28];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[29];
            return;
        }
        if (vL == 3 && vN != 3 && vR == 3 && vT != 3) {
            if (vM != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[30];
                return;
            }
            if (vM == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[31];
                return;
            }
            if (vM != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[32];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[33];
            return;
        }
        if (vL == 3 && vN == 3 && vR != 3 && vT == 3) {
            if (vO != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[34];
                return;
            }
            if (vO == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[35];
                return;
            }
            if (vO != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[36];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[37];
            return;
        }
        if (vL != 3 && vN == 3 && vR == 3 && vT == 3) {
            if (vM != 3 && vO != 3) {
                nArray[1] = OriginalTables.TerrainSprites[38];
                return;
            }
            if (vM == 3 && vO != 3) {
                nArray[1] = OriginalTables.TerrainSprites[39];
                return;
            }
            if (vM != 3 && vO == 3) {
                nArray[1] = OriginalTables.TerrainSprites[40];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[41];
            return;
        }
        if (vL == 3 && vN != 3 && vR == 3 && vT == 3) {
            if (vM != 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[42];
                return;
            }
            if (vM == 3 && vQ != 3) {
                nArray[1] = OriginalTables.TerrainSprites[43];
                return;
            }
            if (vM != 3 && vQ == 3) {
                nArray[1] = OriginalTables.TerrainSprites[44];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[45];
            return;
        }
        if (vL == 3 && vN == 3 && vR == 3 && vT != 3) {
            if (vQ != 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[46];
                return;
            }
            if (vQ == 3 && vS != 3) {
                nArray[1] = OriginalTables.TerrainSprites[47];
                return;
            }
            if (vQ != 3 && vS == 3) {
                nArray[1] = OriginalTables.TerrainSprites[48];
                return;
            }
            nArray[1] = OriginalTables.TerrainSprites[49];
            return;
        }
        if (vP != 3) {
            if (vR != 3) {
                nArray[1] = vQ != 3 && vS != 3 ? OriginalTables.TerrainSprites[10] : (vQ == 3 && vS != 3 ? OriginalTables.TerrainSprites[11] : (vQ != 3 && vS == 3 ? OriginalTables.TerrainSprites[12] : OriginalTables.TerrainSprites[13]));
                if (vM != 3 && vO != 3) {
                    nArray[2] = OriginalTables.TerrainSprites[2];
                    return;
                }
                if (vM == 3 && vO != 3) {
                    nArray[2] = OriginalTables.TerrainSprites[3];
                    return;
                }
                if (vM != 3 && vO == 3) {
                    nArray[2] = OriginalTables.TerrainSprites[4];
                    return;
                }
                if (vM != 3 || vO != 3) return;
                nArray[2] = OriginalTables.TerrainSprites[5];
                return;
            }
            nArray[1] = vM != 3 && vQ != 3 ? OriginalTables.TerrainSprites[6] : (vM == 3 && vQ != 3 ? OriginalTables.TerrainSprites[7] : (vM != 3 && vQ == 3 ? OriginalTables.TerrainSprites[8] : OriginalTables.TerrainSprites[9]));
            if (vO != 3 && vS != 3) {
                nArray[2] = OriginalTables.TerrainSprites[14];
                return;
            }
            if (vO == 3 && vS != 3) {
                nArray[2] = OriginalTables.TerrainSprites[15];
                return;
            }
            if (vO != 3 && vS == 3) {
                nArray[2] = OriginalTables.TerrainSprites[16];
                return;
            }
            nArray[2] = OriginalTables.TerrainSprites[17];
            return;
        }
        if (vN != 3) {
            nArray[1] = vO != 3 && vS != 3 ? OriginalTables.TerrainSprites[34] : (vO == 3 && vS != 3 ? OriginalTables.TerrainSprites[35] : (vO != 3 && vS == 3 ? OriginalTables.TerrainSprites[36] : OriginalTables.TerrainSprites[37]));
            if (vM != 3 && vQ != 3) {
                nArray[2] = OriginalTables.TerrainSprites[42];
                return;
            }
            if (vM == 3 && vQ != 3) {
                nArray[2] = OriginalTables.TerrainSprites[43];
                return;
            }
            if (vM != 3 && vQ == 3) {
                nArray[2] = OriginalTables.TerrainSprites[44];
                return;
            }
            nArray[2] = OriginalTables.TerrainSprites[45];
            return;
        }
        nArray[1] = vM != 3 && vO != 3 ? OriginalTables.TerrainSprites[38] : (vM == 3 && vO != 3 ? OriginalTables.TerrainSprites[39] : (vM != 3 && vO == 3 ? OriginalTables.TerrainSprites[40] : OriginalTables.TerrainSprites[41]));
        if (vQ != 3 && vS != 3) {
            nArray[2] = OriginalTables.TerrainSprites[46];
            return;
        }
        if (vQ == 3 && vS != 3) {
            nArray[2] = OriginalTables.TerrainSprites[47];
            return;
        }
        if (vQ != 3 && vS == 3) {
            nArray[2] = OriginalTables.TerrainSprites[48];
            return;
        }
        nArray[2] = OriginalTables.TerrainSprites[49];
    
    }
}
