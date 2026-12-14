using Torpedo.Core;

internal static class CampaignChecks
{
    public static void Run(LegacyContent content, string root, string? regionalFixture)
    {
        var region = new Simulation(content);
        byte[] terrain = File.ReadAllBytes(Path.Combine(root, "pc-port", "content", "regions", "bay-andaman-malacca.dat"));
        region.StartRegion(terrain, "区域验收");
        var inset = region.Map.Crop(86, 36, content.Map.Columns, content.Map.Rows);
        if (!inset.SequenceEqual(content.ResourceBytes(31)))
            throw new Exception("区域底图没有逐格保留原版安达曼海图");
        region.State.RegionalPlaces = System.Text.Json.JsonSerializer.Deserialize<RegionalPlace[]>(
            File.ReadAllText(Path.Combine(root, "pc-port", "content", "regions", "bay-andaman-malacca.places.json")))!;
        if (!region.State.RegionalPlaces.Any(p => p.Port) || !region.State.RegionalPlaces.Any(p => !p.Port))
            throw new Exception("区域地图缺少港口或城市");
        var tiles = region.State.RegionalPlaces.Where(p => p.TileSprite != 0)
            .ToDictionary(p => p.Position, p => p.TileSprite);
        for (int i = 0; i < OriginalTables.HarbourSprites.Length; i++)
            if (!region.State.RegionalPlaces.Any(p => p.TileSprite == OriginalTables.HarbourSprites[i] &&
                p.Position == new WorldPoint((86 + OriginalTables.HarbourX[i]) * 24, (36 + OriginalTables.HarbourY[i]) * 24) &&
                !p.OverlayOnly && p.QuarterTurns == 0 && !p.MirrorX))
                throw new Exception("区域底图没有保留原版码头图块");
        for (int x = 0; x < content.Map.Columns - 1; x++)
            for (int y = 0; y < content.Map.Rows - 1; y++)
                if ((content.Map.Tile(x, y)[0] == 337) != (tiles.GetValueOrDefault(new((86 + x) * 24, (36 + y) * 24)) == 337))
                    throw new Exception("区域底图的原版营地位置不一致");
        var geographicTiles = region.State.RegionalPlaces.Where(p => p.TileSprite != 0 &&
            (p.Position.X < 86 * 24 || p.Position.X >= (86 + content.Map.Columns) * 24 ||
             p.Position.Y < 36 * 24 || p.Position.Y >= (36 + content.Map.Rows) * 24)).ToArray();
        if (!geographicTiles.Any(p => p.TileSprite == 337) || !geographicTiles.Any(p => p.TileSprite is >= 386 and <= 393) ||
            geographicTiles.Any(tile => !region.State.RegionalPlaces.Any(place => place.TileSprite == 0 && place.Name == tile.Name)))
            throw new Exception("扩展区建筑没有对应的港口或城市地名");
        if (region.State.RegionalPlaces.Any(p => p.Port && p.Name.All(char.IsAscii) &&
            !geographicTiles.Any(tile => tile.TileSprite is >= 386 and <= 393 && tile.Name == p.Name)) ||
            !geographicTiles.Where(p => p.Name == "Trincomalee").OrderBy(p => p.TileSprite)
                .Select(p => (p.TileSprite, p.Position, p.MirrorX))
                .SequenceEqual([(386, new WorldPoint(14 * 24, 89 * 24), false),
                    (388, new WorldPoint(14 * 24, 90 * 24), false),
                    (389, new WorldPoint(15 * 24, 90 * 24), false)]) ||
            tiles.ContainsKey(new(15 * 24, 89 * 24)) || region.Map.DepthAt(32 * 12, 181 * 12) == 3 ||
            new[] { "Galle", "Malacca" }.Any(name =>
                !geographicTiles.Where(p => p.Name == name).Select(p => p.TileSprite).Order().SequenceEqual([390, 391, 392]) ||
                !geographicTiles.Any(p => p.Name == name && p.TileSprite == 390 && p.OverlayOnly)) ||
            new[] { "Bassein", "Colombo" }.Any(name =>
                !geographicTiles.Where(p => p.Name == name).Select(p => p.TileSprite).Order().SequenceEqual([390, 391, 392, 393])) ||
            !geographicTiles.Where(p => p.Name == "Kemaman").Select(p => p.TileSprite).Order().SequenceEqual([386, 387, 388]) ||
            tiles.GetValueOrDefault(new(27 * 24, 27 * 24)) != 386 ||
            tiles.GetValueOrDefault(new(21 * 24, 33 * 24)) != 386 ||
            new[] { "Chennai", "Pondicherry", "Songkhla", "Kakinada", "Visakhapatnam" }.Any(name =>
                !geographicTiles.Where(p => p.Name == name && !p.MirrorX).Select(p => p.TileSprite).Order().SequenceEqual([386, 387, 388, 389])))
            throw new Exception("扩展区码头缺失或开口方向错误");
        if (region.Map.DepthAt(331 * 12, 276 * 12) == 3 || region.Map.DepthAt(331 * 12, 279 * 12) != 3 ||
            region.Map.DepthAt(331 * 12, 282 * 12) == 3 ||
            tiles.GetValueOrDefault(new(164 * 24, 140 * 24)) != 386 ||
            tiles.GetValueOrDefault(new(165 * 24, 140 * 24)) != 387 ||
            region.State.RegionalPlaces.Count(p => p.Name == "Singapore" && p.TileSprite == 0) != 1 ||
            region.State.RegionalPlaces.Count(p => p.Name == "Bangkok" && p.Port) != 1)
            throw new Exception("新加坡岛、南侧码头或港口去重不一致");
        if (region.Map.Width <= content.Map.Width || region.Map.Height <= content.Map.Height || region.State.Vessels.Count != 1)
            throw new Exception("区域底图未扩展或混入原版船只");
        string regionPath = Path.Combine(root, "pc-port", "outputs", "campaign-checks", "region.json");
        region.State.Vessels.Add(new Vessel { Id = 1, Type = 3, Health = 2, Position = new(region.Map.Width - 24, region.Map.Height - 24) });
        region.Save(regionPath);
        var restored = new Simulation(content);
        restored.Load(regionPath);
        if (!restored.Map.IsCustom || restored.Map.Width != region.Map.Width ||
            !terrain.SequenceEqual(restored.State.CustomMap!) || !region.State.RegionalPlaces.SequenceEqual(restored.State.RegionalPlaces))
            throw new Exception("区域底图读档未恢复");
        var crop = new LegacyMap(region.Map.Crop(40, 50, 32, 28), true);
        for (int x = 0; x < crop.Width; x += 12)
            for (int y = 0; y < crop.Height; y += 12)
                if (crop.DepthAt(x, y) != region.Map.DepthAt(x + 40 * 24, y + 50 * 24))
                    throw new Exception("战区裁剪后深度样本错位");
        restored.Start(0, false);
        if (restored.Map.IsCustom || restored.Map.Width != content.Map.Width)
            throw new Exception("自定义战区污染了原版底图");
        Console.WriteLine("PASS: 扩展底图、超出原图坐标读档、战区裁剪和原版底图隔离。");
        if (regionalFixture != null) CheckRegionalHunt(content, regionalFixture);

        CheckMissionVesselIndex(content);
        string Label(int index) => (index == 0 ? "自由巡航" : $"任务 {Math.Max(1, index - 1):00}") +
            $"（索引 {index:00}，资源 {content.Missions[index].File}）";
        var damage = typeof(Simulation).GetMethod("Damage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var failures = new List<string>();
        foreach (int index in Enumerable.Range(0, content.Missions.Count))
        {
            var game = new Simulation(content);
            game.Start(index, index == 1);
            game.State.NoticeMode = NoticeMode.Timed;
            int offset = 2 + (index >= 3 ? content.Missions[0].Events.Length : 0);
            Vessel Ship(int id) => game.State.Vessels.Where(v => v.Id != 0 && v.RouteSource == index && v.Id < 41)
                .OrderBy(v => v.Id).Skip(id).First();
            RuntimeEvent Event(int id) => game.State.Events.Single(e => e.Id == id + offset);
            void Visit(int id, Vessel? actor = null)
            {
                var ev = Event(id);
                At(ev, actor, ev.Definition.Position);
            }
            void At(RuntimeEvent ev, Vessel? actor, WorldPoint point)
            {
                (actor ?? game.Player).Position = point;
                int before = ev.TriggerCount;
                game.UpdateMission(.05);
                if (ev.TriggerCount == before) throw new Exception($"事件 #{ev.Id} 未触发 (类型={ev.Definition.Type}，启用={ev.Enabled}，存在={ev.Exists}，参与船=#{(actor ?? game.Player).Id})");
            }
            void Sink(Vessel target)
            {
                if (!target.Active || target.Health <= 0) throw new Exception($"目标 #{target.Id} 无法击沉");
                damage.Invoke(game, [target, target.Health + 1, true]);
            }
            try
            {
                switch (index)
                {
                    case 0: At(Event(0), null, Event(0).Definition.Position); break;
                    case 1: case 2: Visit(8); Sink(Ship(0)); break;
                    case 3: Visit(2); Visit(4); Visit(3); break;
                    case 4: Sink(Ship(1)); Sink(Ship(2)); break;
                    case 5:
                        Visit(0); Visit(3);
                        if (Event(6).TriggerCount != 1) throw new Exception("雷克斯号未收到第一段航行命令");
                        Visit(7, Ship(2));
                        At(Event(10), Ship(2), new(125.86328125, 7.2109375)); break;
                    case 6: Visit(1); Visit(14, Ship(6)); Visit(4); Sink(Ship(6)); Sink(Ship(0)); break;
                    case 7: Visit(12); Visit(9, Ship(0)); Visit(10, Ship(0)); Visit(3, Ship(0)); break;
                    case 8: Sink(Ship(0)); Sink(Ship(2)); At(Event(3), null, Ship(1).Position); break;
                    case 9: Visit(2); Visit(4); Visit(6); Visit(11); break;
                    case 10:
                        foreach (int id in new[] { 7, 8, 9 }) Sink(game.State.Vessels.Single(v => v.Id == id));
                        Visit(1); break;
                    case 11: Sink(Ship(1)); Sink(Ship(2)); break;
                    case 12: Visit(8); Visit(9); Sink(Ship(1)); break;
                    case 13: Visit(0); Visit(12); Sink(Ship(4)); Sink(Ship(5)); Sink(Ship(6)); break;
                    case 14: Visit(0); Visit(1); Sink(Ship(0)); Visit(12); break;
                    case 15: for (int i = 1; i <= 5; i++) Sink(Ship(i)); break;
                }
                if (game.State.Failed || index != 0 && !game.State.ObjectiveComplete) throw new Exception("未达成主目标");
                game.Player.Position = new(0, 1200);
                game.UpdateMission(0);
                string path = Path.Combine(root, "pc-port", "outputs", "campaign-checks", $"mission-{index:00}.json");
                game.Save(path); game = new Simulation(content); game.Load(path);
                while (game.State.Notices.Count > 0 && !game.State.Completed)
                    game.Execute(new(CommandKind.ConfirmNotice, 1));
                if (!game.State.Completed || !game.State.Career.CompletedMissions.Contains(index)) throw new Exception("返航或结算未完成");
                Console.WriteLine($"PASS: {Label(index)} 任务链、存读档和结算");
            }
            catch (Exception ex) { failures.Add($"{Label(index)}: {ex.Message}"); }
        }
        // Exercise mission-specific failure rather than the generic cheat.
        foreach (int index in new[] { 5, 7, 9, 15 })
        {
            try
            {
                var game = new Simulation(content);
                game.Start(index, false);
                game.State.NoticeMode = NoticeMode.Timed;
                int offset = 2 + content.Missions[0].Events.Length;
                if (index == 15)
                {
                    var exit = game.State.Events.Single(e => e.Id == offset);
                    var escaped = game.State.Vessels.Single(v => v.Id == exit.ShipOffset + exit.Definition.Parameters[0]);
                    escaped.Position = exit.Definition.Position;
                    game.UpdateMission(.05);
                }
                else
                {
                    int localDeathEvent = index == 5 ? 13 : index == 7 ? 0 : 1;
                    var ship = game.State.Vessels.First(v => v.RouteSource == index && v.EventId == offset + localDeathEvent);
                    if (index == 5)
                    {
                        var recovery = game.State.Events.Single(e => e.Id == offset);
                        game.Player.Position = recovery.Definition.Position;
                        game.UpdateMission(.05);
                    }
                    if (!ship.Active) throw new Exception("失败分支的目标未激活");
                    damage.Invoke(game, [ship, ship.Health + 1, index == 9]);
                }
                if (!game.State.Failed) throw new Exception("任务失败未触发");
                game.RestartCurrentMission();
                if (game.State.Failed || game.State.Completed || game.State.MissionIndex != index)
                    throw new Exception("失败后未能重新开始同一任务");
                Console.WriteLine($"PASS: {Label(index)} 失败条件与同关重开");
            }
            catch (Exception ex) { failures.Add($"{Label(index)} 失败分支: {ex.Message}"); }
        }
        if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
    }

    private static void CheckMissionVesselIndex(LegacyContent content)
    {
        var game = new Simulation(content);
        // Reuse the same ship id in different scenes to expose stale object references.
        foreach (bool fullTick in new[] { false, true })
        {
            game.Start(fullTick ? 6 : 5, false);
            game.State.NoticeMode = NoticeMode.Timed;
            game.State.Events.Clear();
            game.State.Vessels.RemoveRange(1, game.State.Vessels.Count - 1);
            var point = game.Player.Position;
            var ship = new Vessel { Id = 1, Type = 7, Position = point, Active = false, Health = 8 };
            game.State.Vessels.Add(ship);
            RuntimeEvent Add(int id, int flags, int type, params int[] args)
            {
                var item = new RuntimeEvent { Id = id, Enabled = true,
                    Definition = new(point, true, flags, type, 0, 48, 48, [[], [], []], args) };
                game.State.Events.Add(item);
                return item;
            }
            var activate = Add(2, 8, 7, ship.Id);
            var area = Add(3, 2, 2, 3, ship.Id);
            var follow = Add(4, 1, 2, 1, ship.Id);
            follow.Definition = follow.Definition with { Position = new(0, 0) };
            double seconds = game.State.Seconds;
            if (fullTick) game.Step(1d / 60);
            else game.UpdateMission(.05);
            if (!ship.Active || area.TriggerCount != 1 || follow.TriggerCount != 1 ||
                follow.Definition.Position != ship.Position || (!fullTick && game.State.Seconds != seconds))
                throw new Exception($"船只激活或跟随事件索引错误（完整帧={fullTick}）");
            activate.Enabled = false;
            ship.Position = new(point.X + 120, point.Y);
            game.UpdateMission(0);
            if (follow.Definition.Position != ship.Position || area.TriggerCount != 1)
                throw new Exception("跟随事件仍在使用旧船位");
            ship.Position = point;
            ship.Health = 0;
            game.UpdateMission(0);
            if (area.TriggerCount != 1) throw new Exception("已沉没船只仍触发区域事件");
        }
        Console.WriteLine("PASS: 独立任务更新、完整模拟帧、跨关同编号船只、同帧激活与移动目标。");
    }

    private static void CheckRegionalHunt(LegacyContent content, string path)
    {
        var original = new Simulation(content);
        var game = new Simulation(content);
        game.Load(path);
        var hunt = game.State.RegionalHunt ?? throw new Exception("区域自由猎杀配置缺失");
        WorldPoint Offset(WorldPoint point) => new(point.X + hunt.OriginalOrigin.X, point.Y + hunt.OriginalOrigin.Y);
        foreach (var source in original.State.Vessels)
        {
            var ship = game.State.Vessels.Single(v => v.Id == source.Id);
            if (ship.Position != Offset(source.Position) || ship.Type != source.Type || ship.Heading != source.Heading ||
                ship.Health != source.Health || ship.Route != source.Route || ship.Behavior != source.Behavior ||
                ship.Waypoint != source.Waypoint || ship.RouteFlags != source.RouteFlags ||
                ship.EventId != source.EventId || ship.Active != source.Active || ship.Anchored != source.Anchored)
                throw new Exception($"自由猎杀原舰船 #{ship.Id} 的迁移有误");
        }
        foreach (var source in original.State.Events)
        {
            var item = game.State.Events.Single(e => e.Id == source.Id);
            var old = source.Definition;
            var moved = item.Definition;
            if (moved.Position != (source.Id < 2 ? old.Position : Offset(old.Position)) ||
                moved.Type != old.Type || moved.Width != old.Width || moved.Height != old.Height || moved.Flags != old.Flags ||
                moved.Shape != old.Shape || item.Enabled != source.Enabled || item.ShipOffset != source.ShipOffset ||
                !moved.Parameters.SequenceEqual(old.Parameters) || !item.Links.Zip(source.Links).All(link => link.First.SequenceEqual(link.Second)))
                throw new Exception($"自由猎杀原事件 #{item.Id} 的迁移有误");
        }
        var routes = game.State.CustomRoutes[0];
        for (int i = 0; i < original.Mission.Routes.Length; i++)
            if (!routes[i].SequenceEqual(original.Mission.Routes[i].Select(Offset)))
                throw new Exception("原版巡逻航线偏移错误");
        var tankers = game.State.Vessels.Where(v => v.Id >= 100 && v.Type == 8).ToArray();
        var patrols = game.State.Vessels.Where(v => v.Id >= 100 && v.Route >= 0).ToArray();
        if (tankers.Length != 31 || tankers.Any(v => !v.Anchored || v.Behavior != 1 || game.Map.DepthAt(v.Position.X, v.Position.Y) == 3) ||
            patrols.Length != 34 || patrols.Select(v => v.Route).Distinct().Count() != 14 ||
            game.State.Events.Count(e => e.Id >= 60 && e.Definition.Type == 3 && e.Definition.Shape == 0 &&
                e.Definition.Width == e.Definition.Height && e.Definition.Width is 276 or 300 or 324 or 336) != 14)
            throw new Exception("扩展港口的油轮、巡逻舰或空袭区配置不完整");
        foreach (var tanker in tankers)
        {
            var direction = Simulation.PreciseDirection(tanker.Heading);
            var position = tanker.Position;
            if (!Enumerable.Range(1, 55).Any(step =>
                game.Map.DepthAt(position.X + direction.X * step, position.Y + direction.Y * step) == 3))
                throw new Exception($"油轮 #{tanker.Id} 泊位离岸过远");
            var neighbour = tankers.FirstOrDefault(v => v.Id == tanker.Id + 1);
            if (neighbour != null && Math.Abs(Math.Abs((neighbour.Position.X - position.X) * direction.Y -
                (neighbour.Position.Y - position.Y) * direction.X) - 24) > .01)
                throw new Exception($"油轮 #{tanker.Id} 泊位横向间距不符合原图");
        }
        var patrolIndices = patrols.Select(v => v.Route).Distinct().ToArray();
        foreach (int index in patrolIndices.Concat([hunt.NorthwestRoute, hunt.SoutheastRoute]))
        {
            var route = routes[index];
            bool loop = patrolIndices.Contains(index);
            if (loop && (route.Length != 8 || route.Distinct().Count() != route.Length))
                throw new Exception("扩展港口巡逻未使用八点环线");
            var targets = loop ? route.Skip(1).Append(route[0]) : route.Skip(1);
            foreach (var (a, b) in route.Zip(targets))
            {
                int steps = (int)Math.Ceiling(a.Distance(b) / 4);
                if (Enumerable.Range(0, steps + 1).Any(i =>
                    game.Map.DepthAt(a.X + (b.X - a.X) * i / steps, a.Y + (b.Y - a.Y) * i / steps) == 3))
                    throw new Exception("扩展港口巡逻或船队延长航线穿过陆地");
            }
        }
        var controller = game.State.Events.Single(e => e.Id == hunt.ReinforcementFallbackEvent).Definition;
        if (controller.Type != 10 || controller.Width != game.Map.Width || controller.Height != game.Map.Height ||
            routes[hunt.SoutheastRoute][^1].X < 4100 || routes[hunt.NorthwestRoute][^1].Y < 2200)
            throw new Exception("全图增援覆盖或船队终点有误");
        game.Player.Position = new(1260, 920);
        game.UpdateMission(.05);
        if (!game.State.ReinforcementEnabled) throw new Exception("扩展海域未启用原版增援逻辑");
        var spawn = typeof(Simulation).GetMethod("SpawnNativeReinforcements", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        HashSet<WorldPoint> destinations = [];
        for (int attempt = 0; attempt < 40 && destinations.Count < 2; attempt++)
        {
            spawn.Invoke(game, null);
            foreach (var ship in game.State.Vessels.Where(v => v.Dynamic && v.RegionalCourse.Count > 0))
                destinations.Add(ship.RegionalCourse[^1]);
            game.State.Vessels.RemoveAll(v => v.Dynamic);
        }
        if (!destinations.SetEquals([routes[hunt.SoutheastRoute][^1], routes[hunt.NorthwestRoute][^1]]))
            throw new Exception("原版随机增援没有接入两条延长航线");
        game.Start(0, false);
        if (game.State.RegionalHunt != null || game.Map.IsCustom || game.Player.Position != original.Player.Position)
            throw new Exception("区域关卡影响了原版自由猎杀");
        game.SelectBoatProfile("original-2");
        game.Execute(new(CommandKind.SetAimMode, 1));
        game.State.GodMode = true;
        game.State.NavigationMode = NavigationMode.Target;
        game.Player.Health = 1;
        var parameters = game.State.Submarine;
        game.StartCustomMission(path);
        if (game.State.RegionalHunt == null || game.Player.Position != Offset(original.Player.Position) ||
            game.Player.Type != 2 || game.State.BoatId != "original-2" || game.Boats.SelectedId != "original-2" ||
            game.State.Submarine != parameters || game.Player.Health != parameters.MaximumHealth ||
            !game.State.Realistic || !game.State.GodMode || game.State.NavigationMode != NavigationMode.Target ||
            game.State.Ammunition != game.FrontCapacity || game.State.RearAmmunition != game.RearCapacity)
            throw new Exception("打开自定义关卡没有保留当前潜艇、操控或作弊设置");
        Console.WriteLine("PASS: 区域自由猎杀的原版坐标、原事件及航线、扩展港口和全图增援。");
    }
}
