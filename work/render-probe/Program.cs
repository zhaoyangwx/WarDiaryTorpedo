using System.Collections;
using System.Diagnostics;
using System.Reflection;
using Torpedo.Core;
var content = new LegacyContent(Path.GetFullPath("pc-port/content/original"));
var game = new Simulation(content);
game.Load(Path.GetFullPath("pc-port/user-data/关卡/自由猎杀·南海与爪哇海.mission.json"));
var type = Assembly.Load("Torpedo.Desktop").GetType("Torpedo.Desktop.OriginalArt")!;
using var art = (IDisposable)Activator.CreateInstance(type, content)!;
type.GetMethod("EnsureMap")!.Invoke(art, [game.Map, game.State.RegionalPlaces]);
var mapChunks = (IDictionary)type.GetField("mapChunks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(art)!;
var draw = type.GetMethod("DrawMap")!;
void Paint(Graphics g, double x, double y, double zoom, Size size) => draw.Invoke(art, [g, new WorldPoint(x,y), zoom, size]);
void Configure(Graphics g) => type.GetMethod("Configure")!.Invoke(null, [g]);
using (var screen = new Bitmap(1280, 720))
using (var graphics = Graphics.FromImage(screen))
{
    Configure(graphics);
    for (int i = 0; i <= 10; i++)
    {
        double x = -i * (game.Map.Width - screen.Width) / 10d;
        double y = -i * (game.Map.Height * .75 - screen.Height) / 10d;
        var watch = Stopwatch.StartNew();
        Paint(graphics, x, y, 1, screen.Size);
        var cold = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        for (int frame = 0; frame < 20; frame++) Paint(graphics, x, y, 1, screen.Size);
        Console.WriteLine($"Pan {i}: first {cold:F1} ms, cached {watch.Elapsed.TotalMilliseconds / 20:F2} ms");
    }
    screen.Save("work/render-probe/southeast.png");
}
using (var screen = new Bitmap(3840, 2160))
using (var graphics = Graphics.FromImage(screen))
{
    Configure(graphics);
    Paint(graphics, -200, -500, .5, screen.Size);
    screen.Save("work/render-probe/southeast-half.png");
    var initial = mapChunks.Keys.Cast<object>().ToDictionary(key => key, key => ((System.Runtime.CompilerServices.ITuple)mapChunks[key]!)[0]);
    var watch = Stopwatch.StartNew();
    for (int frame = 0; frame < 4; frame++) Paint(graphics, -200, -500, .5, screen.Size);
    if (mapChunks.Count <= 64 || mapChunks.Keys.Cast<object>().Any(key => !ReferenceEquals(initial[key], ((System.Runtime.CompilerServices.ITuple)mapChunks[key]!)[0])))
        throw new Exception("4K cache did not retain tiles");
    Console.WriteLine($"4K at 0.5x: {mapChunks.Count} cached chunks, {watch.Elapsed.TotalMilliseconds / 4:F2} ms/frame, no replacements");
}


