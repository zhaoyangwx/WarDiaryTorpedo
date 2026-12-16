using Torpedo.Core;

namespace Torpedo.Desktop;

internal static class Program
{
    internal static string Version => typeof(Program).Assembly.GetName().Version!.ToString(3);

    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        string root = FindRoot(args);
        try
        {
            if (args.Length == 1 && args[0].EndsWith(".wdtrec", StringComparison.OrdinalIgnoreCase))
            {
                using var replay = new BattleReplay(args[0]);
                using var player = new ReplayWindow(replay, 1);
                Application.Run(player);
                return 0;
            }
            string target = Path.Combine(root, "pc-port", "content", "original");
            LegacyContent.Import(Path.Combine(root, "prototype", "鱼雷战纪.jar"), target);
            var content = new LegacyContent(target);
            // Smoke rendering does not need to open an audio device.
            if (!args.Contains("--smoke"))
            {
                try { MidiPlayer.Initialize(content, Path.Combine(AppContext.BaseDirectory, "audio", "TimGM6mb.sf2")); }
                catch (Exception audioError)
                {
                    string audioLog = Path.Combine(root, "pc-port", "outputs", "audio-error.txt");
                    Directory.CreateDirectory(Path.GetDirectoryName(audioLog)!);
                    File.WriteAllText(audioLog, audioError.ToString());
                    MessageBox.Show("音乐初始化失败，将继续无声运行。\n" + audioError.Message, "音频", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            if (args.Contains("--smoke"))
            {
                ReplayWindow.Smoke(content, root, args.Contains("--video-smoke"));
                if (args.Contains("--video-smoke")) return 0;
                using var form = new MainForm(content, root);
                static void PrepareWindowCapture(Form window)
                {
                    if (window.WindowState != FormWindowState.Maximized)
                        throw new InvalidOperationException(window.GetType().Name + " 未默认最大化");
                    // The existing layout snapshots exercise explicit client sizes.
                    window.WindowState = FormWindowState.Normal;
                }
                PrepareWindowCapture(form);
                // WinForms omits invisible child windows in DrawToBitmap. Create
                // a real offscreen window so smoke captures exercise their paint.
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-20000, -20000); form.Show();
                Application.DoEvents();
                form.RenderSmoke(Path.Combine(root, "pc-port", "outputs", "smoke"));
                form.Close();
                using var menu = new MainMenu(content, root) { StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000) };
                menu.Show(); Application.DoEvents(); menu.RenderSmoke(Path.Combine(root, "pc-port", "outputs", "smoke")); menu.Close();
                var region = new Simulation(content);
                region.StartRegion(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "regions", "bay-andaman-malacca.dat")), "区域海图检查");
                region.State.RegionalPlaces = System.Text.Json.JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText(
                    Path.Combine(AppContext.BaseDirectory, "regions", "bay-andaman-malacca.places.json"))) ?? [];
                using var regionArt = new OriginalArt(content);
                using (var testSea = new SeaCanvas(region, regionArt))
                using (var testMini = new MiniMap(region, regionArt, testSea))
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-region.png"));
                var originalGame = new Simulation(content);
                using (var testSea = new SeaCanvas(originalGame, regionArt))
                using (var testMini = new MiniMap(originalGame, regionArt, testSea))
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-original.png"));
                using var regionPreview = regionArt.StrategicMap(region, true);
                regionPreview.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "regional-map.png"));
                foreach (var (name, placeName) in new[] { ("original-harbour", "墨吉港"), ("expanded-harbour", "Chennai"),
                    ("singapore", "Singapore"), ("bangkok", "Bangkok"), ("jaffna", "Jaffna"), ("sittwe", "Sittwe") })
                {
                    var place = region.State.RegionalPlaces.FirstOrDefault(p => p.Name == placeName && p.TileSprite == 0);
                    if (place == null) continue;
                    var position = place.Position;
                    var bounds = new Rectangle(Math.Clamp((int)position.X - 132, 0, regionArt.Map.Width - 264),
                        Math.Clamp((int)(position.Y * .75) - 108, 0, regionArt.Map.Height - 216), 264, 216);
                    using var detail = new Bitmap(bounds.Width * 3, bounds.Height * 3);
                    using (var graphics = Graphics.FromImage(detail))
                    {
                        OriginalArt.Configure(graphics);
                        graphics.DrawImage(regionArt.Map, new Rectangle(Point.Empty, detail.Size), bounds, GraphicsUnit.Pixel);
                    }
                    detail.Save(Path.Combine(root, "pc-port", "outputs", "smoke", $"regional-{name}.png"));
                }
                var ports = region.State.RegionalPlaces.Where(p => p.Port && p.TileSprite == 0).ToArray();
                using var portSheet = new Bitmap(960, ((ports.Length + 3) / 4) * 176);
                using (var graphics = Graphics.FromImage(portSheet))
                {
                    OriginalArt.Configure(graphics);
                    graphics.Clear(Color.FromArgb(17, 33, 39));
                    for (int i = 0; i < ports.Length; i++)
                    {
                        var port = ports[i];
                        var tile = region.State.RegionalPlaces.FirstOrDefault(p => p.Name == port.Name && p.TileSprite != 0);
                        var position = tile == null ? port.Position : new WorldPoint(tile.Position.X + 12, tile.Position.Y + 12);
                        int left = i % 4 * 240, top = i / 4 * 176;
                        var bounds = new Rectangle(Math.Clamp((int)position.X - 60, 0, regionArt.Map.Width - 120),
                            Math.Clamp((int)(position.Y * .75) - 39, 0, regionArt.Map.Height - 78), 120, 78);
                        graphics.DrawImage(regionArt.Map, new Rectangle(left, top + 20, 240, 156), bounds, GraphicsUnit.Pixel);
                        TextRenderer.DrawText(graphics, port.Name, SystemFonts.DefaultFont, new Point(left + 4, top + 2), Color.White);
                    }
                }
                portSheet.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "regional-ports.png"));
                var world = new LegacyMap(LegacyMap.CreateBlank(LegacyMap.MaxCustomColumns, LegacyMap.MaxCustomRows), true);
                int sampleX = world.Width / 24, sampleY = world.Height / 24;
                for (int dy = -12; dy <= 12; dy++)
                    for (int dx = -18; dx <= 18; dx++)
                        if (dx * dx / 324d + dy * dy / 144d <= 1)
                            world.PaintDepth(sampleX + dx, sampleY + dy, 3);
                using (var worldArt = new OriginalArt(content))
                using (var worldPreview = new Bitmap(640, 360))
                {
                    worldArt.EnsureMap(world);
                    using var graphics = Graphics.FromImage(worldPreview);
                    OriginalArt.Configure(graphics);
                    worldArt.DrawMap(graphics, new(320 - world.Width / 2d, 180 - world.Height * .375), 1, worldPreview.Size);
                    worldPreview.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "world-map-chunks.png"));
                }
                string southeast = Path.Combine(root, "pc-port", "user-data", "关卡", "自由猎杀·南海与爪哇海.mission.json");
                if (File.Exists(southeast))
                {
                    var expanded = new Simulation(content);
                    expanded.Load(southeast);
                    using var chart = regionArt.StrategicMap(expanded, true);
                    chart.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "southeast-chart.png"));
                }
                string globalHunt = Path.Combine(root, "pc-port", "user-data", "关卡", "自由猎杀·全球海域.mission.json");
                if (File.Exists(globalHunt))
                {
                    var expanded = new Simulation(content);
                    expanded.Load(globalHunt);
                    using var testSea = new Direct2DSeaCanvas(expanded, regionArt);
                    using var testMini = new MiniMap(expanded, regionArt, testSea);
                    testMini.SmokeNavigation(Path.Combine(root, "pc-port", "outputs", "smoke", "mini-world.png"));
                    using var chart = regionArt.StrategicMap(expanded, true);
                    chart.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "world-chart.png"));
                }
                using var shoreWindow = new Form { StartPosition = FormStartPosition.Manual,
                    Location = new Point(-20000, -20000), ClientSize = new Size(1120, 730) };
                using var shoreCanvas = new SeaCanvas(region, regionArt) { Dock = DockStyle.Fill };
                shoreWindow.Controls.Add(shoreCanvas);
                shoreWindow.Show();
                Application.DoEvents();
                shoreCanvas.CenterOn(new(3852, 3432));
                shoreCanvas.SetWorldZoom(8);
                if (!shoreCanvas.Follow) throw new InvalidOperationException("放大改变了自动取景状态。");
                using var shore = new Bitmap(shoreCanvas.Width, shoreCanvas.Height);
                shoreCanvas.DrawToBitmap(shore, shoreCanvas.ClientRectangle);
                shore.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "regional-sumatra-8x.png"));
                shoreCanvas.Follow = false;
                shoreCanvas.SetWorldZoom(4);
                if (shoreCanvas.Follow) throw new InvalidOperationException("缩小改变了自由观察状态。");
                const int visibleShips = 112, offscreenShips = 700;
                for (int i = 0; i < visibleShips + offscreenShips; i++)
                    region.State.Vessels.Add(new Vessel
                    {
                        Id = 1000 + i, Type = 3 + i % 6, Heading = i * 19 % 360, Health = 2,
                        Position = i < visibleShips ? new(1288 + i % 14 * 34, 1344 + i / 14 * 40) :
                            new(3000 + i % 24 * 38, 2320 + i / 24 * 30)
                    });
                shoreCanvas.SetWorldZoom(2);
                shoreCanvas.CenterOn(new(1500, 1490));
                shoreCanvas.DrawToBitmap(shore, shoreCanvas.ClientRectangle);
                shore.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "regional-dense-fleet.png"));
                region.State.ShowDetectionRanges = region.State.ShowEventBoundaries = true;
                region.State.Events.Add(new RuntimeEvent { Id = 70, Enabled = true,
                    Definition = new(new(1610, 1470), true, 1, 3, 0, 276, 276, [[], [], []], []) });
                shoreCanvas.DrawToBitmap(shore, shoreCanvas.ClientRectangle);
                shore.Save(Path.Combine(root, "pc-port", "outputs", "smoke", "regional-dense-overlays.png"));
                shoreWindow.Close();
                using var missionEditor = new MissionEditor(content, root, RenderEngine.GdiPlus)
                {
                    StartPosition = FormStartPosition.CenterScreen, ClientSize = new(1440, 900), Opacity = 0,
                    ShowInTaskbar = false,
                };
                PrepareWindowCapture(missionEditor);
                missionEditor.Show();
                Application.DoEvents();
                missionEditor.SmokeClipboard(Path.Combine(root, "pc-port", "outputs", "smoke", "mission-editor-clipboard.png"));
                missionEditor.Close();
                using (var gpuEditor = new MissionEditor(content, root, RenderEngine.Direct2D)
                    { ClientSize = new(1440, 900), Opacity = 0, ShowInTaskbar = false })
                {
                    PrepareWindowCapture(gpuEditor);
                    gpuEditor.Show();
                    Application.DoEvents();
                    gpuEditor.SmokeClipboard(null);
                    gpuEditor.Close();
                }
                foreach (bool editPlaces in new[] { false, true })
                {
                    using var mapEditor = new TerrainEditor(content, root)
                    {
                        StartPosition = FormStartPosition.CenterScreen, Opacity = 0, ShowInTaskbar = false,
                    };
                    PrepareWindowCapture(mapEditor);
                    mapEditor.Show();
                    Application.DoEvents();
                    mapEditor.SmokeEdit(Path.Combine(root, "pc-port", "outputs", "smoke",
                        editPlaces ? "place-editor.png" : "terrain-editor.png"), editPlaces);
                    mapEditor.Close();
                }
                return 0;
            }
            using var mainMenu = new MainMenu(content, root);
            Application.Run(mainMenu); return 0;
        }
        catch (Exception ex)
        {
            string path = Path.Combine(root, "pc-port", "outputs", "startup-error.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, ex.ToString());
            if (!args.Contains("--smoke")) MessageBox.Show(ex.Message, "鱼雷战纪启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        finally { MidiPlayer.Shutdown(); }
    }
    private static string FindRoot(string[] args)
    {
        int index = Array.IndexOf(args, "--root");
        if (index >= 0 && index + 1 < args.Length) return Path.GetFullPath(args[index + 1]);
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "prototype", "鱼雷战纪.jar"))) return directory.FullName;
        return Environment.CurrentDirectory;
    }
}
