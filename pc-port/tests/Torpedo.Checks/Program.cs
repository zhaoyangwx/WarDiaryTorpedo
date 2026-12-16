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
{
    var battle = new Simulation(content);
    battle.StartRegion(LegacyMap.CreateBlank(64,64), "录像独立测试", true);
    battle.State.Events.Clear(); battle.State.Notices.Clear();
    battle.State.NoticeMode = NoticeMode.OriginalPause;
    var home = battle.Player.Position;
    var view = new RecordedView(home, 1, 28);
    string path;
    using (var writer = new BattleRecorder(battle,Path.Combine(root,"work","checks"),Path.Combine(root,"pc-port","content","audio"),
        new("test","录像测试",battle.PlayerName,content.Language,DateTime.Now),view))
    {
        path = writer.PathName;
        battle.State.Paused = true; battle.Step(.2);
        Assert(battle.LastStepSeconds == 0, "游戏暂停不应录入");
        battle.State.Paused = false;
        battle.PresentNotice("返航测试",NoticeAction.ReturnToBase); writer.Capture(.5,view);
        battle.Step(.2); Assert(battle.LastStepSeconds == 0,"弹窗时间不应录入");
        battle.Execute(new(CommandKind.ConfirmNotice,0)); battle.State.Notices.Clear();
        battle.Player.Position = new(150.125,100.25);
        battle.State.Vessels.Add(new Vessel { Id=8, Type=8, Position=new(360,600), Health=10 });
        battle.State.TerrainEdits.Add(new(2,2,0xaa));
        writer.Capture(1,view);
        battle.State.Vessels.RemoveAt(1);
        writer.Capture(1,view);
        battle.State.GodMode = true;
        writer.Capture(.25,view);
    }
    try
    {
        using (var file = new BattleReplay(path))
        {
            var clock = new ReplayClock(file);
            clock.Advance(.8);
            Assert(file.Position == .5 && clock.Popup is { Choice:true, Accepted:false }, "回放确认选项及时间冻结");
            clock.Advance(.8);
            Assert(Math.Abs(file.Position-.6)<.0001 && clock.Popup == null,"关闭横幅后继续回放");
            file.Seek(file.Duration);
            Assert(file.Duration==2.75 && file.Game.State.GodMode && file.Game.State.Vessels.Count==1 && file.Game.Map.WrapX, "跨录像关键帧");
            file.Seek(1.5);
            Assert(file.Game.State.Vessels.Count==2 && file.Game.Map.DepthAt(48,48)==2 &&
                file.Game.Player.Position==new WorldPoint(150.125,100.25),"录像单位和地形恢复");
            file.Seek(0);
            Assert(file.Game.Map.DepthAt(48,48)==0 && file.Game.Player.Position==home && !file.Game.State.GodMode,"倒退恢复初始状态");
            Assert(File.Exists(Path.Combine(file.Audio,"WindowsGM.sf2")) && File.Exists(Path.Combine(file.Audio,"TimGM6mb.sf2")) &&
                file.Game.Content.DirectoryPath != content.DirectoryPath,"素材独立性");
        }
        using (var damaged = File.OpenWrite(path)) damaged.SetLength(damaged.Length-7);
        using var recovered = new BattleReplay(path);
        Assert(recovered.Recovered && recovered.Duration==2.75,"不完整尾部恢复");
    }
    finally { File.Delete(path); }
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
    foreach (var size in new[] { (1400, 500), (500, 1400) })
    {
        var bounded = new Camera { Width = size.Item1, Height = size.Item2 };
        bounded.SelectScale(content.Map, 0, default);
        foreach (int edge in new[] { -1, 1 })
        {
            bounded.Center = new(edge * 50000, edge * 50000);
            bounded.Constrain(content.Map);
            var a = bounded.ScreenToWorld(default);
            var b = bounded.ScreenToWorld(new(bounded.Width, bounded.Height));
            Assert(!bounded.Wrapping && a.X >= -.001 && a.Y >= -.001 &&
                b.X <= content.Map.Width + .001 && b.Y <= content.Map.Height + .001, "非循环地图边缘不得露出图外区域");
        }
    }
    var traffic = new Simulation(content);
    traffic.StartRegion(LegacyMap.CreateBlank(81, 61), "通航测试");
    traffic.State.Events.Clear();
    traffic.State.Depth = Depth.Surface;
    traffic.State.NavigationMode = NavigationMode.Target;
    traffic.Player.Position = new(300, 600);
    traffic.Player.Heading = 0;
    traffic.Execute(new(CommandKind.Reload));
    var station = new Vessel { Id = 1, Type = 14, Active = true, Anchored = true, Health = 50,
        Position = new(900, 600), Heading = 90 };
    traffic.State.Vessels.Add(station);
    var finish = new WorldPoint(1500, 600);
    Assert(traffic.NavigateTo(finish) && traffic.State.NavigationPath.Count > 1, "满载时绕开会中断快进的补给区");
    traffic.State.Ammunition--;
    Assert(traffic.NavigateTo(finish) && traffic.State.NavigationPath.Count == 1, "缺弹时允许靠近补给区");
    station.Type = 10;
    for (int i = 0; i < 2400 && traffic.State.NavigationTarget != null; i++) traffic.Step(.05);
    Assert(traffic.Player.Health > 0 && traffic.Player.Position == finish, "水面导航绕行停泊船只");
    traffic.Player.Position = new(300, 600);
    traffic.Player.Heading = 0;
    traffic.Player.Speed = 15;
    station.Position = new(338, 562);
    station.Speed = 15;
    Assert(traffic.NavigateTo(finish), "交叉航线设置");
    traffic.Step(.01);
    Assert(traffic.State.Throttle == 0, "交叉航线未减速让行");
    station.Position = new(390, 600);
    station.Heading = 180;
    traffic.Step(.01);
    Assert(traffic.State.NavigationPath.Count > 1, "迎面来船应提前侧向绕行");
    // Two offset headlands force a pair of opposite bends with a short link.
    var bends = new Simulation(content);
    bends.StartRegion(LegacyMap.CreateBlank(81, 61), "连续弯道");
    bends.State.Events.Clear();
    bends.State.Depth = Depth.Surface;
    bends.State.NavigationMode = NavigationMode.Target;
    bends.Player.Position = new(300, 600);
    for (int y = 0; y < 120; y++)
    {
        if (y <= 51) bends.Map.PaintDepth(42, y, 3);
        if (y >= 49) bends.Map.PaintDepth(48, y, 3);
    }
    var destination = new WorldPoint(816, 600);
    Assert(bends.NavigateTo(destination) && bends.State.NavigationPath.Count > 2, "连续弯道规划");
    bends.Player.Heading = Simulation.PreciseBearing(bends.Player.Position, bends.State.NavigationPath[0]);
    bends.Player.Speed = bends.State.Submarine.MaximumSpeed;
    for (int i = 0; i < 4000 && bends.State.NavigationTarget != null; i++)
    {
        bends.Step(1d / 60);
        if (bends.Player.Position.X < 720)
            Assert(bends.State.Throttle == 4, "可全速通过的连续弯道不应反复换挡");
    }
    Assert(bends.Player.Position == destination, "连续过弯后到达目的地");
    // A one-sample lip is traversable on-axis. Keep moving while aligning.
    var channel = new Simulation(content);
    channel.StartRegion(LegacyMap.CreateBlank(41, 41), "窄口进弯");
    channel.State.Events.Clear();
    channel.State.Depth = Depth.Surface;
    channel.State.NavigationMode = NavigationMode.Target;
    for (int x = 28; x <= 40; x++)
    for (int y = 28; y <= 40; y++)
        if (x <= 29 || x >= 39 || y >= 39 || y == 28 || y == 29 && x != 34)
            channel.Map.PaintDepth(x, y, 3);
    channel.Player.Position = new(456, 396);
    channel.Player.Heading = 215;
    var channelEnd = new WorldPoint(408, 180);
    Assert(channel.NavigateTo(channelEnd), "窄口航线规划");
    bool enteredChannel = false;
    for (int i = 0; i < 3000 && channel.State.NavigationTarget != null; i++)
    {
        channel.Step(1d / 60);
        if (channel.Player.Position.Distance(new(408, 348)) >= 24) continue;
        enteredChannel = true;
        Assert(channel.Player.Speed > 0, "窄口对正时不应强制停车");
    }
    Assert(enteredChannel && channel.Player.Position == channelEnd, $"窄口动态通过 {channel.Player.Position} {channel.State.NavigationPath.Count}");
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

    voyage.State.Events.Clear();
    voyage.State.Depth = Depth.Surface;
    voyage.Player.Position = new(120, 300);
    voyage.Player.Speed = 0;
    for (int y = 20; y <= 30; y++) voyage.Map.PaintDepth(0, y, 3);
    var beyond = new WorldPoint(voyage.Map.Width - 120, 300);
    Assert(voyage.NavigateTo(beyond, background: true) && voyage.PlanningCourse, "跨界绕岛异步规划");
    Assert(voyage.NavigateTo(new(240, 300), background: true) && !voyage.PlanningCourse, "新目标取消旧规划");
    Assert(voyage.NavigateTo(beyond, background: true), "重新规划绕岛航路");
    for (int i = 0; i < 2000 && voyage.PlanningCourse; i++) { Thread.Sleep(1); voyage.Step(.01); }
    Assert(voyage.State.NavigationPath.Count > 1 && voyage.RemainingCourseDistance is > 240 and < 400, "向西跨界绕岛航程");
    for (int i = 0; i < 1500 && voyage.State.NavigationTarget != null; i++) voyage.Step(.05);
    Assert(voyage.Player.Position == beyond && voyage.Player.Speed == 0, "绕岛后跨界到达");
    voyage.Player.Position = new(300, 300);
    voyage.Player.Heading = 90;
    Assert(voyage.NavigateTo(new(700, 300)), "直角转向起航");
    voyage.Step(1d / 60);
    Assert(voyage.Player.Heading < 90 && voyage.Player.Speed > 0, "大角度转向时应并行起步");
    voyage.Player.Speed = voyage.State.Submarine.MaximumSpeed;
    double beforeTurn = voyage.Player.Heading;
    voyage.Step(1d / 60);
    Assert(voyage.Player.Heading < beforeTurn && voyage.Player.Speed < voyage.State.Submarine.MaximumSpeed,
        "转弯时应同时减速");
    // A small course correction must not disengage cruise or automatic fast-forward.
    voyage.Player.Position = new(300, 300);
    voyage.Player.Speed = voyage.State.Submarine.MaximumSpeed;
    voyage.Player.Heading = 0;
    voyage.State.NavigationTarget = new(620, 320);
    voyage.State.NavigationPath = [new(350, 300), new(620, 320)];
    for (int i = 0; i < 360 && voyage.Player.Position.X < 385; i++)
    {
        voyage.Step(1d / 60);
        Assert(voyage.State.Throttle == 4, "缓弯航点不应自动降挡");
    }
    Assert(voyage.Player.Position.X >= 385 && voyage.State.NavigationPath.Count == 1, "保持巡航通过缓弯");
    voyage.StartRegion(LegacyMap.CreateBlank(401, 401), "长航线检查", true);
    voyage.State.Depth = Depth.Surface;
    voyage.Player.Position = new(120, 4200);
    for (int y = 0; y < 640; y++) voyage.Map.PaintDepth(0, y, 3);
    Assert(voyage.NavigateTo(new(voyage.Map.Width - 120, 4200)) &&
        voyage.RemainingCourseDistance is > 6900 and < 8000, "大范围绕行跨界不能被旧搜索上限截断");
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
{
    var career = new Simulation(content);
    career.Start(2, false);
    for (int level = 1; level <= 14; level++)
    {
        career.Execute(new(CommandKind.Complete));
        int issue = level switch { 1 => 1, 8 => 2, 13 => 3, 14 => 4, _ => 0 };
        Assert(career.State.PendingNews == issue && career.State.Career.CurrentIssue() ==
            (level < 8 ? 1 : level < 13 ? 2 : level == 13 ? 3 : 4), "快报期次错误");
        int rank = level switch { 1 => 1, 4 => 2, 10 => 3, _ => 0 };
        Assert(career.State.PendingPromotion == rank, $"晋升时机错误 {level}");
        if (rank != 0)
        {
            string path = Path.Combine(scratch, "promotion.json");
            career.Save(path);
            career = new Simulation(content);
            career.Load(path);
            Assert(career.State.PendingPromotion == rank && career.State.Career.Rank == rank, "读档丢失晋升");
            career.State.PendingPromotion = 0;
        }
        Assert(career.State.PendingNews == issue, "结算读档丢失快报");
        career.State.PendingNews = 0;
        if (level == 14) break;
        Assert(career.Execute(new(CommandKind.NextMission)) && career.State.PendingPromotion == 0 &&
            career.Player.Type == (level >= 10 ? 2 : level >= 4 ? 1 : 0), "推进后船型错误");
    }
    career.Start(5, false);
    career.Execute(new(CommandKind.Complete));
    Assert(career.State.PendingPromotion == 0 && career.State.PendingNews == 0 && career.State.Career.CurrentIssue() == 4, "重打重复晋升或快报");
    career.State.Career = new();
    career.Start(5, false);
    career.State.BoatId = "custom-test";
    career.Execute(new(CommandKind.Complete));
    Assert(career.State.PendingPromotion == 2 && career.Execute(new(CommandKind.NextMission)) &&
        career.State.BoatId == "custom-test", "晋升替换自定义艇");
    Console.WriteLine("PASS: 战役晋升、存档恢复、授艇与重打。");
}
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
