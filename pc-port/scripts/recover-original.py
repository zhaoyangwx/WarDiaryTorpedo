"""Regenerate literal tables and shoreline selection from CFR 0.152 output.
Run from repository root after decompilation with --renamedupmembers true.
Runtime/import/build do not require Python or CFR.
"""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[2]
a = (root / 'work/decompiled/a.java').read_text(encoding='utf-8')
m = (root / 'work/decompiled/m.java').read_text(encoding='utf-8')
out = root / 'pc-port/src/Torpedo.Core'
tables = [
    (a, 'var_short_arr_D', 'TerrainSprites', False),
    (a, 'var_short_arr_C', 'LandSprites', False),
    (a, 'var_short_arr_arr_a', 'HullSprites', True),
    (a, 'var_short_arr_arr_b', 'DeckSprites', True),
    (a, 'var_short_arr_arr_c', 'HullSegments', True),
    (a, 'var_short_arr_v', 'HullOffsets', False),
    (a, 'var_byte_arr_h', 'SegmentCounts', False),
    (m, 'var_byte_arr_k', 'Health', False),
    (m, 'var_byte_arr_l', 'TurnRate', False),
    (m, 'var_byte_arr_m', 'Speed', False),
    (m, 'var_byte_arr_n', 'TypeMap', False),
    (m, 'var_short_arr_g', 'VesselNameIds', False),
    (m, 'r', 'MissionResources', False),
    (m, 'var_short_arr_m', 'BriefingIds', False),
    (m, 'var_byte_arr_g', 'HarbourX', False),
    (m, 'var_byte_arr_f', 'HarbourY', False),
    (m, 'var_short_arr_b', 'HarbourSprites', False),
    (m, 'var_short_arr_f', 'Tonnage', False),
    (m, 'var_short_arr_e', 'TonnageVariation', False),
    (m, 'p', 'ArcadeTubes', False),
    (m, 'q', 'FrontTubes', False),
    (m, 'o', 'RearTubes', False),
    (a, 'var_short_arr_N', 'ScopeHulls', False),
    (a, 'var_byte_arr_arr_e', 'ScopeCoverage', True),
    (a, 'var_short_arr_O', 'ScopeParts', False),
    (a, 'var_short_arr_arr_d', 'ScopeFourWay', True),
    (a, 'var_short_arr_arr_e', 'ScopeTwelveWay', True),
    (a, 'var_byte_arr_arr_c', 'ScopePartKinds', True),
    (a, 'var_short_arr_arr_f', 'ScopePartIndices', True),
    (a, 'var_byte_arr_arr_d', 'ScopePartPositions', True),
]
lines = ['// Recovered verbatim integer tables from original a.class/m.class.', 'namespace Torpedo.Core;', '', 'public static class OriginalTables', '{']
for source, field, name, jagged in tables:
    match = re.search(r'^\s*' + re.escape(field) + r' = new (?:short|byte)\[\](?:\[\])?(\{[^;]+\});', source, re.M)
    if not match:
        raise RuntimeError(field)
    value = match.group(1)
    if jagged:
        value = re.sub(r'\{([^{}]*)\}', r'new int[] {\1}', value)
    lines.append('    public static readonly int' + ('[][] ' if jagged else '[] ') + name + ' = ' + value + ';')
lines += ['}', '']
(out / 'OriginalTables.cs').write_text('\n'.join(lines), encoding='utf-8')

def method(signature):
    start = a.index(signature)
    brace = a.index('{', start)
    level = 1
    end = brace + 1
    while level:
        if a[end] == '{': level += 1
        elif a[end] == '}': level -= 1
        end += 1
    return a[brace + 1:end - 1]

body = method('public static final void a(int n2, int n3, int[] nArray)')
body = body.replace('var_boolean_G = false;', '').replace('var_short_arr_C', 'OriginalTables.LandSprites').replace('var_short_arr_D', 'OriginalTables.TerrainSprites')
body = body.replace('var_byte_arr_arr_b', 'cells').replace('.length', '.Length').replace('a.int_c(n2, n3)', 'BaseTile(n2, n3)')
for field in 'LMNOPQRST':
    body = body.replace('var_byte_' + field, 'v' + field)
    body = body.replace('v' + field + ' = (byte)', 'int v' + field + ' = (byte)', 1)
template = '''// Shoreline tile decisions translated from original a.a(int,int,int[]).
namespace Torpedo.Core;

public sealed partial class LegacyMap
{
    private readonly byte[][] cells;
    public int Columns { get; }
    public int Rows { get; }
    public int Width => (Columns - 1) * 24;
    public int Height => (Rows - 1) * 24;
    public LegacyMap(byte[] bytes)
    {
        var r = new BigEndianReader(bytes);
        Columns = r.Byte(); Rows = r.UInt16();
        if (Columns < 2 || Rows < 2 || bytes.Length != 3 + Columns * Rows)
            throw new InvalidDataException("Invalid original map.");
        cells = Enumerable.Range(0, Columns).Select(_ => r.Bytes(Rows)).ToArray();
    }
    public int DepthAt(double x, double y)
    {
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
    {BODY
    }
}
'''
(out / 'LegacyMap.cs').write_text(template.replace('BODY', body), encoding='utf-8')
print('Recovered original tables and shoreline algorithm.')
