using System.IO.Compression;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Torpedo.Core;

try
{
string root = args.Length >= 2 && args[0] == "--root" ? args[1] : Path.GetFullPath("../../..");
string jar = Path.Combine(root, "prototype", "鱼雷战纪.jar");
string contentRoot = Path.Combine(root, "pc-port", "content", "original");
LegacyContent.Import(jar, contentRoot);
var content = new LegacyContent(contentRoot);
using (var archive = ZipFile.OpenRead(jar))
{
    foreach (var entry in archive.Entries.Where(e => !e.FullName.EndsWith('/')))
    {
        using var stream = entry.Open(); using var buffer = new MemoryStream(); stream.CopyTo(buffer);
        Assert(buffer.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(content.AssetPath(entry.FullName))), "原资源字节不同：" + entry.FullName);
    }
}
Assert(content.Sprites.Count == 907, "精灵数量");
Assert(content.Chinese.Length == 194 && content.Chinese[8] == "鱼雷战纪", "简体中文解析");
Assert(content.Map.Columns == 50 && content.Map.Rows == 100, "原版地图尺寸");
var worldMap = new LegacyMap(LegacyMap.CreateBlank(LegacyMap.MaxCustomColumns, LegacyMap.MaxCustomRows), true);
worldMap.PaintDepth(4799, 2399, 3);
var worldCopy = new LegacyMap(worldMap.Crop(0, 0, worldMap.Columns, worldMap.Rows), true);
var edgeCrop = new LegacyMap(worldMap.Crop(worldMap.Columns - 3, worldMap.Rows - 3, 3, 3), true);
Assert(worldCopy.Columns == 2401 && worldCopy.Rows == 1201 && worldCopy.DepthAt(4799 * 12, 2399 * 12) == 3 &&
    edgeCrop.DepthAt(36, 36) == 3, "全球尺寸海图往返或旧格式裁剪错误");
{
    var globe = new LegacyMap(LegacyMap.CreateBlank(2401, 1201), true, true);
    var lens = new Camera { Width = 1400, Height = 700 };
    for (int i = 0; i < 12; i++) lens.SelectScale(globe, lens.NextScale(globe, false), default);
    Assert(lens.IsFit && lens.Wrapping && Math.Abs(globe.Width * lens.Zoom - 1400) < .001, "全球全图水平适配");
    lens.Height = 300;
    lens.Constrain(globe);
    Assert(Math.Abs(globe.Height * lens.Zoom * .75 - 300) < .001 && lens.ExtraStrip == 0, "全图随窗口高度调整");
    lens.Center = new(-12, 9000);
    lens.Constrain(globe);
    Assert(lens.IsFit && lens.Center == new WorldPoint(globe.Width - 12, 9000) && lens.ExtraStrip == 1 &&
        lens.MapPoint(new(700, 150)) == lens.Center, "全图平移和跨界");
    lens.SelectScale(globe, 1, default);
    lens.Center = new(4, 500);
    lens.Constrain(globe);
    var west = new WorldPoint(globe.Width - 10, 500);
    Assert(lens.ExtraStrip == -1 && lens.WorldToScreen(west).X == 686 && lens.MapPoint(new(686, 150)) == west, "跨界鼠标与投影");
    lens.Center = west;
    lens.Constrain(globe);
    Assert(lens.ExtraStrip == 1 && lens.WorldToScreen(new(4, 500)).X == 714, "东侧拼接");
    globe.PaintDepth(4800, 20, 3);
    Assert(globe.DepthAt(-1, 240) == 3 && globe.DepthAt(0, 240) == 3 && !worldMap.WrapX, "边界地形同步与普通地图隔离");
    var voyage = new Simulation(content);
    voyage.StartRegion(LegacyMap.CreateBlank(81, 61), "环航", true);
    lens.SelectScale(voyage.Map, 0, default);
    voyage.Player.Position = new(voyage.Map.Width - 1, 300);
    lens.UpdateFollow(voyage, 0, true);
    Assert(lens.Center == voyage.Player.Position && lens.IsFit, "全图跟随");
    voyage.State.NavigationMode = NavigationMode.Target;
    voyage.Player.Heading = 0;
    voyage.Player.Speed = 5;
    Assert(voyage.NavigateTo(new(100, 300)) && voyage.State.TargetHeading == 0, "跨界导航方向");
    for (int i = 0; i < 10; i++) voyage.Step(.05);
    Assert(voyage.Player.Position.X < 100, "向东越界后回到西侧");
    string wrapSave = Path.GetTempFileName();
    try
    {
        voyage.Save(wrapSave);
        voyage.Load(wrapSave);
        Assert(voyage.Map.WrapX, "存档保留东西循环");
    }
    finally { File.Delete(wrapSave); }
}
Assert(content.Missions.Count == 16, "关卡数量");
foreach (var mission in content.Missions) Console.WriteLine($"{mission.File}: {mission.Ships.Length} vessels, {mission.Events.Length} events, {mission.Routes.Length} routes");
Console.WriteLine($"PASS: 原始文件一致；{content.Sprites.Count} 精灵；六语言；{content.Missions.Count} 关卡；地图恢复。");

// Independent Java reference: original a.class map methods compiled without
// the game shell. Compare every shoreline tile and a dense 3-unit depth grid.
using (var buffer = new MemoryStream())
{
    for (int y = 0; y < content.Map.Rows - 1; y++)
        for (int x = 0; x < content.Map.Columns - 1; x++)
            foreach (int id in content.Map.Tile(x, y))
            {
                Span<byte> value = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(value, id); buffer.Write(value);
            }
    Assert(Convert.ToHexString(SHA256.HashData(buffer.ToArray())) == "7120B13030A5BE2B207049E41B44D5C4F04766E39A6D7B8B80C9A9723E212CE4", "海岸拼接与原 Java 算法不同");
    buffer.SetLength(0);
    for (int y = 0; y < content.Map.Height; y += 3)
        for (int x = 0; x < content.Map.Width; x += 3) buffer.WriteByte((byte)content.Map.DepthAt(x, y));
    Assert(Convert.ToHexString(SHA256.HashData(buffer.ToArray())) == "FF3DC76EB7FB37015BB3B13C529995BC5EC64B368AB6070CAFB49BC275E5BB3C", "地形深度与原 Java 算法不同");
}
Console.WriteLine("PASS: 4851 个海岸图块与 310464 个深度样本匹配原 Java 参考结果。");

var camera = new Camera { Width = 1000, Height = 700, Center = new(340, 900) };
var anchor = new WorldPoint(145, 230); var original = camera.ScreenToWorld(anchor);
camera.SetZoom(4, anchor); Assert(camera.ScreenToWorld(anchor).Distance(original) < 1e-9, "鼠标锚点缩放漂移");
camera.SetZoom(8, anchor); Assert(camera.ScreenToWorld(anchor).Distance(original) < 1e-9, "8× 鼠标锚点缩放漂移");
var point = new WorldPoint(460, 1050); Assert(camera.ScreenToWorld(camera.WorldToScreen(point)).Distance(point) < 1e-9, "投影坐标不可逆");
double smallSpan = camera.ScreenToWorld(new(camera.Width, 0)).X - camera.ScreenToWorld(new(0, 0)).X;
camera.Width *= 2;
double largeSpan = camera.ScreenToWorld(new(camera.Width, 0)).X - camera.ScreenToWorld(new(0, 0)).X;
Assert(Math.Abs(largeSpan - smallSpan * 2) < 1e-9, "大窗口没有扩展世界视野");

int fixture = Array.IndexOf(args, "--regional-fixture");
CampaignChecks.Run(content, root, fixture >= 0 ? args[fixture + 1] : null);
var simulation = new Simulation(content);
foreach (var index in Enumerable.Range(0, content.Missions.Count))
{
    simulation.Start(index, false); simulation.Step(.1);
    Assert(simulation.Player.Position.X >= 0, "关卡初始化");
}
simulation.Start(0, false);
simulation.Player.Position = Enumerable.Range(10, 60).Select(x => new WorldPoint(x * 12, 900))
    .First(p => content.Map.DepthAt(p.X, p.Y) == 0);
void DepthCommand(CommandKind command)
{
    Assert(simulation.Execute(new(command)), "升潜指令未接受");
    for (int i = 0; i < 12; i++) simulation.Step(.05);
}
DepthCommand(CommandKind.Dive); DepthCommand(CommandKind.Dive);
Assert(simulation.State.Depth == Depth.Deep, "未到达深潜");
int ammo = simulation.State.Ammunition;
Assert(!simulation.Execute(new(CommandKind.Fire)) && simulation.State.Ammunition == ammo, "深潜可开火或扣弹");
DepthCommand(CommandKind.Rise); Assert(simulation.Execute(new(CommandKind.Fire)), "潜望深度不能开火");
Assert(!simulation.Execute(new(CommandKind.Fire)), "发射间隔未校验");
simulation.Execute(new(CommandKind.Pause)); double seconds = simulation.State.Seconds; var before = simulation.Player.Position;
simulation.Step(.2); Assert(simulation.State.Seconds == seconds && simulation.Player.Position == before, "暂停仍推进模拟");
Assert(!simulation.Execute(new(CommandKind.Throttle, 1)), "暂停时航行指令未拒绝");
simulation.Execute(new(CommandKind.Pause));
Assert(!simulation.Execute(new(CommandKind.Heading, double.NaN)), "允许非有限航向");

// Place an actual vessel type on an unobstructed original sea segment.
WorldPoint water = new(500, 900);
bool found = false;
for (int y = 200; y < 2000 && !found; y += 24)
    for (int x = 200; x < 900 && !found; x += 24)
        if (Enumerable.Range(0, 100).All(n => content.Map.DepthAt(x + n, y) != 3)) { water = new(x, y); found = true; }
Assert(found, "找不到海上测试区域");
simulation.Start(0, false); simulation.State.Vessels.RemoveRange(1, simulation.State.Vessels.Count - 1);
simulation.Player.Position = water; simulation.Player.Heading = 0;
simulation.State.Vessels.Add(new Vessel { Id = 1, Type = 6, Health = 2, Position = new(water.X + 60, water.Y) });
Assert(simulation.Execute(new(CommandKind.Fire)), "海试无法发射");
for (int i = 0; i < 60; i++) simulation.Step(1d / 60);
Assert(simulation.State.ShipsSunk == 1 && simulation.State.Vessels[1].Health == 0, "鱼雷碰撞及击沉失败");

var cheatKeys = new CheatKeys(); GameCommand? cheat = null;
foreach (char digit in "226666668") cheat = cheatKeys.Push(digit - '0');
Assert(cheat?.Kind == CommandKind.GodMode, "原版无敌序列");
cheatKeys = new CheatKeys(); foreach (char digit in "34448883302") cheat = cheatKeys.Push(digit - '0');
Assert(cheat?.Kind == CommandKind.Complete && cheat.Value.Value == 2, "原版跳关序列");
Console.WriteLine("PASS: 相机投影、锚点缩放、大屏视野、16 关初始化、深度、暂停、发射间隔、鱼雷击沉与作弊序列。");

string scratch = Path.Combine(root, "work", "checks"); Directory.CreateDirectory(scratch);
string save = Path.Combine(scratch, "roundtrip.json"); simulation.Save(save);
var clone = new Simulation(content); clone.Load(save);
Assert(clone.State.Seconds == simulation.State.Seconds && clone.Player.Position == simulation.Player.Position && clone.State.ShipsSunk == 1, "存档状态丢失");
var invalid = JsonSerializer.Deserialize<GameState>(File.ReadAllText(save))!; invalid.Vessels[0].Type = 99;
File.WriteAllText(Path.Combine(scratch, "invalid.json"), JsonSerializer.Serialize(invalid));
bool rejected = false;
try { clone.Load(Path.Combine(scratch, "invalid.json")); } catch (InvalidDataException) { rejected = true; }
Assert(rejected && clone.Player.Type == 0, "无效存档覆盖了当前航行");
string badZip = Path.Combine(scratch, "unsafe.jar");
using (var zip = ZipFile.Open(badZip, ZipArchiveMode.Create))
{
    using var writer = new StreamWriter(zip.CreateEntry("../outside.txt").Open()); writer.Write("unsafe");
}
rejected = false;
try { LegacyContent.Import(badZip, Path.Combine(scratch, "extract")); } catch (InvalidDataException) { rejected = true; }
Assert(rejected && !File.Exists(Path.Combine(scratch, "outside.txt")), "导入路径穿越");
File.Delete(badZip);
Console.WriteLine("PASS: 存档往返、无效状态拒绝和 ZIP 路径边界。");
MigrationChecks.Run(content, root);
}
catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }

void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
