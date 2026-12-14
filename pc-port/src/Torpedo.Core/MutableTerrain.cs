namespace Torpedo.Core;

public sealed record TerrainEdit(int Column, int Row, byte Value);

public sealed partial class LegacyMap
{
    public int Revision { get; private set; }
    public event Action<TerrainEdit>? Changed;
    // a.a(tileX,tileY,limit), using the original nine terrain samples.
    public bool HasLandSamples(int x, int y, int limit)
    {
        if (WrapX) x = (x % (Columns - 1) + Columns - 1) % (Columns - 1);
        if (x < 0 || y < 0 || x >= Columns - 1 || y >= Rows - 1) return false;
        int count = 0;
        for (int yy = 0; yy < 3; yy++) for (int xx = 0; xx < 3; xx++)
            if ((cells[x + xx / 2][y + yy / 2] >> (6 - yy % 2 * 4 - xx % 2 * 2) & 3) == 3) count++;
        return count > limit;
    }
    // Original a.a(x,y,2,true): replace the whole nearest packed terrain cell
    // by four shallow-water samples. The source asset is never changed.
    public TerrainEdit? DestroyAt(WorldPoint impact)
    {
        int x = ((int)impact.X + 6) / 24, y = ((int)impact.Y + 6) / 24;
        if (x < 0 || y < 0 || x >= Columns || y >= Rows) return null;
        var edit = new TerrainEdit(x, y, 0xAA);
        Apply(edit); return edit;
    }
    public void Apply(TerrainEdit edit)
    {
        if (edit.Column < 0 || edit.Row < 0 || edit.Column >= Columns || edit.Row >= Rows || edit.Value != 0xAA)
            throw new InvalidDataException("无效地形修改。");
        ReplacePackedCell(edit);
    }

    public TerrainEdit? PaintDepth(int sampleX, int sampleY, int depth)
    {
        if (depth is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(depth));
        if (WrapX) sampleX = (int)NormalizeX(sampleX * 12d) / 12;
        if (sampleX < 0 || sampleY < 0 || sampleX > (Columns - 1) * 2 || sampleY > (Rows - 1) * 2) return null;
        int x = sampleX / 2, y = sampleY / 2;
        int shift = 6 - (sampleY % 2) * 4 - (sampleX % 2) * 2;
        byte before = cells[x][y];
        byte after = (byte)((before & ~(3 << shift)) | depth << shift);
        if (after == before) return null;
        ReplacePackedCell(new(x, y, after));
        return new(x, y, before);
    }

    private void ReplacePackedCell(TerrainEdit edit)
    {
        if (edit.Column < 0 || edit.Row < 0 || edit.Column >= Columns || edit.Row >= Rows)
            throw new ArgumentOutOfRangeException(nameof(edit));
        if (cells[edit.Column][edit.Row] == edit.Value) return;
        cells[edit.Column][edit.Row] = edit.Value; Revision++;
        Changed?.Invoke(edit);
        if (WrapX && (edit.Column == 0 || edit.Column == Columns - 1))
            Changed?.Invoke(edit with { Column = Columns - 1 - edit.Column });
    }
}
