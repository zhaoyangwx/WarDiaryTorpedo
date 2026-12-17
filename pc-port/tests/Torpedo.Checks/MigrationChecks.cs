using System.Text.Json;
using Torpedo.Core;

internal static class MigrationChecks
{
    private static void Check(bool condition, string label) { if (!condition) throw new Exception(label); }
    public static void Run(LegacyContent content, string root)
    {
        var water = FindCorridor(content.Map);
        Simulation Isolated()
        {
            var game = new Simulation(content); game.State.Vessels.RemoveRange(1, game.State.Vessels.Count - 1);
            game.State.Events.Clear(); game.State.RadioTaskClock = 1e9; game.State.ReinforcementClock = 0;
            game.Player.Position = water; game.State.ReferenceCenter = null; game.Player.Heading = 0; game.State.NoticeMode = NoticeMode.Timed;
            return game;
        }
        void Step(Simulation game, double seconds)
        {
            for (int i = 0; i < (int)(seconds * 60); i++) { game.AdvancePresentation(1d / 60); game.Step(1d / 60); }
        }
        var guard = Isolated();
        Check(guard.VesselName(7) == content.Chinese[86] && guard.VesselName(8) == content.Chinese[86] &&
            guard.VesselName(13) == content.Chinese[86] && guard.VesselName(14) == content.Chinese[122],
            "油轮和补给船名称必须使用原版索引，不能误用战斗机提示");
        guard.Execute(new(CommandKind.SetAimMode, 0));
        guard.Execute(new(CommandKind.FireProtection));
        Check(!guard.AimGuideVisible && !guard.Execute(new(CommandKind.Fire)) && guard.State.ReloadSeconds == 0, "无准线保护");
        guard.Execute(new(CommandKind.GodMode));
        Check(!guard.Execute(new(CommandKind.Fire)), "无敌不能绕过无准线保护");
        guard.Execute(new(CommandKind.GodMode));
        guard.Execute(new(CommandKind.SetAimMode, 1));
        guard.State.AttackMode = true;
        guard.State.AimOffset = 0;
        var ally = new Vessel { Id = 1, Type = 10, Position = new(water.X + 85, water.Y), Health = 10 };
        guard.State.Vessels.Add(ally);
        int stock = guard.State.Ammunition;
        Check(!guard.Execute(new(CommandKind.Fire)) && guard.State.ReloadSeconds == 0 && guard.State.Ammunition == stock &&
            guard.State.Torpedoes.Count == 0 && guard.State.FireAnimationSeconds == 0, "友船保护不能触发发射副作用");
        var settingsPath = Path.Combine(root, "work", "checks", "fire-settings.json");
        guard.SavePreferences(settingsPath);
        var restoredGuard = Isolated();
        restoredGuard.LoadPreferences(settingsPath);
        Check(restoredGuard.State.FireProtection, "开火保护设置未恢复");
        ally.Heading = 90;
        ally.Speed = guard.State.Submarine.ManualTorpedoSpeed / 2;
        ally.Position = new(water.X + 100, water.Y - (water.X + 100 - guard.LaunchPosition.X) / 2);
        int messages = guard.State.Log.Count;
        Check(!guard.RepeatFire() && guard.State.Log.Count == messages && guard.State.ReloadSeconds == 0, "连发未保护横穿友船");
        ally.Heading = 270;
        Check(guard.RepeatFire() && !guard.RepeatFire() && guard.State.Torpedoes.Count == 1, "友船驶离后未恢复连发或忽略冷却");
        guard.State.ReloadSeconds = 0;
        ally.Position = new(water.X + 85, water.Y);
        ally.Speed = 0;
        guard.Execute(new(CommandKind.GodMode));
        Check(guard.Execute(new(CommandKind.Fire)), "无敌下友船不应阻挡");
        var game = Isolated();
        var firstGoal = new WorldPoint(water.X + 24, water.Y);
        var nextGoal = new WorldPoint(water.X + 48, water.Y);
        game.State.Events.Add(new RuntimeEvent { Id = 2, Enabled = true, Definition = new(firstGoal, true, 1, 5, 0, 6, 6, [[], [], []], [0, 130, 1]) });
        game.State.Vessels.Add(new Vessel { Id = 1, Type = 7, Position = nextGoal, Health = 8, Objective = 2 });
        Check(game.PrimaryGoal == firstGoal, "主目标未按原版优先级选择事件");
        game.State.Events[0].Enabled = false;
        Check(game.PrimaryGoal == nextGoal, "主目标未跟随事件停用切换到舰船");
        game.State.Vessels[1].Position = new(nextGoal.X + 12, nextGoal.Y);
        Check(game.PrimaryGoal == game.State.Vessels[1].Position, "主目标没有跟随移动舰船");
        game.State.Vessels[1].Health = 0;
        Check(game.PrimaryGoal == null, "已沉没舰船仍是主目标");
        game = Isolated();
        Check(content.Animations[5].SequenceEqual(new[] { 169, 170, 171, 172, 173 }), "原版鱼雷水花动画帧");
        game.Execute(new(CommandKind.SetAimMode, 1)); game.Execute(new(CommandKind.SelectBoat, 2));
        Check(game.FrontCapacity == 8 && game.RearCapacity == 3, "原版 T 级前后管数量");
        Check(!game.Execute(new(CommandKind.Fire)), "手动瞄准器关闭仍可发射");
        game.Execute(new(CommandKind.AttackMode)); game.Execute(new(CommandKind.Aim, 90));
        Check(game.SelectedBank == TubeBank.Unavailable && !game.Execute(new(CommandKind.Fire)), "横向射界未禁射");
        game.Execute(new(CommandKind.Aim, 180));
        Check(game.SelectedBank == TubeBank.Rear && game.BankReady(TubeBank.Rear), "尾管未选中");
        Check(game.Execute(new(CommandKind.Fire)) && game.State.RearAmmunition == 2 && game.State.Ammunition == 8, "尾管扣弹错误");
        Check(game.State.FireAnimationSeconds > 0, "发射没有触发原版动画");

        var solution = Intercept.Solve(new(0, 0), new(100, 0), new(0, 10), 50, 1000);
        Check(solution != null && solution.Value.InRange && solution.Value.Point.Y > 0, "提前量解算缺失");
        var impact = solution!.Value;
        Check(Math.Abs(Math.Sqrt(10000 + impact.Point.Y * impact.Point.Y) - impact.Seconds * 50) < 1e-7, "交会解不满足等时到达");
        Check(Intercept.Solve(new(0, 0), new(100, 0), new(0, 10), 50, 50)?.InRange == false, "射程校验缺失");
        Check(Intercept.Solve(new(0, 0), new(100, 0), new(100, 0), 50, 1000) == null, "不可截获目标生成了假解");

        game = Isolated();
        var parameters = new SubmarineParameters { MaximumSpeed = 100, Acceleration = 1000, AutomaticTorpedoSpeed = 1, AutomaticTorpedoRange = 200,
            ManualTorpedoSpeed = 7, ManualTorpedoRange = 1000, MaximumHealth = 50, LaunchInterval = .05, TurnRate = 60 };
        game.ApplyConfiguration(parameters, new(21, 7), new(17, 11), 21, 7, 50);
        game.State.Throttle = 4; game.Player.Speed = 100;
        Check(game.Execute(new(CommandKind.Fire)), "自发鱼雷测试无法发射");
        Check(Math.Abs(game.State.Torpedoes[0].Speed - 1000d / 1024) < 1e-9, "鱼雷速度未读取配置");
        Step(game, .5);
        Check(game.Player.Position.X > game.State.Torpedoes[0].Position.X && game.Player.Health == 50, "高速潜艇追上自发鱼雷后受伤");
        Check(game.State.Wakes.Count > 0 && game.State.Wakes.All(w => w.Animation == 5), "鱼雷没有使用原版航迹动画");
        var offscreen = Isolated();
        var viewport = new Camera { Center = water, Width = 240, Height = 160 };
        viewport.SetZoom(8, new(120, 80));
        offscreen.VisualInterest = position =>
        {
            var point = viewport.WorldToScreen(position);
            return point.X >= 0 && point.X < viewport.Width && point.Y >= 0 && point.Y < viewport.Height;
        };
        var remoteShip = new Vessel { Id = 1, Type = 8, Position = new(water.X + 84, water.Y), Health = 14,
            Heading = 0, Anchored = true, Behavior = 1 };
        offscreen.State.Vessels.Add(remoteShip);
        Check(!offscreen.VisualInterest(remoteShip.Position), "测试目标没有处于视野外");
        offscreen.Execute(new(CommandKind.SetAimMode, 1));
        offscreen.Execute(new(CommandKind.AttackMode));
        Check(offscreen.Execute(new(CommandKind.Fire)), "视野外命中测试无法发射");
        Step(offscreen, 2);
        Check(remoteShip.Health < 14 && offscreen.State.Torpedoes.Count == 0, "视野外舰船未受到鱼雷命中伤害");
        Console.WriteLine("PASS: 8× 视野外的舰船仍可被鱼雷命中。");

        var supplyScene = Isolated();
        supplyScene.State.Depth = Depth.Deep;
        var attacker = new Vessel { Id = 1, Type = 4, Position = new(water.X + 120, water.Y), Health = 14, Behavior = 1 };
        var supply = new Vessel { Id = 2, Type = 14, Position = new(water.X + 144, water.Y), Health = 6, Behavior = 1 };
        supplyScene.State.Vessels.AddRange([attacker, supply]);
        Step(supplyScene, .05);
        Check(attacker.TargetId != supply.Id && supply.Health == 6, "敌舰主动攻击了 14 型补给船");
        attacker.TargetId = supply.Id;
        attacker.Behavior = 9;
        attacker.BehaviorStack.AddRange([1, 11]);
        Step(supplyScene, .05);
        Check(attacker.TargetId == -1 && attacker.Behavior == 1, "旧状态中的补给船锁定未解除");
        attacker.Active = false;
        supplyScene.State.Torpedoes.Add(new Torpedo.Core.Torpedo { Position = supply.Position, Previous = supply.Position, Speed = 1, Life = 1 });
        Step(supplyScene, .05);
        Check(supply.Health < 6, "14 型补给船未受到玩家鱼雷伤害");
        string directory = Path.Combine(root, "work", "checks"); Directory.CreateDirectory(directory);
        string customSave = Path.Combine(directory, "custom-v2.json"); game.Save(customSave);
        var restored = Isolated(); restored.Load(customSave);
        Check(restored.FrontCapacity == 21 && restored.RearCapacity == 7 && restored.State.Submarine.MaximumSpeed == 100 && restored.State.Submarine.AutomaticTorpedoSpeed == 1 &&
            restored.State.Submarine.ManualTorpedoRange == 1000 && restored.State.Submarine.MaximumHealth == 50, "存档没有恢复自定义参数");
        game.Start(0, false); Check(game.FrontCapacity == 21 && game.State.Submarine.MaximumSpeed == 100, "出航重置了自定义参数");

        game = Isolated(); game.State.NavigationMode = NavigationMode.Target;
        game.Player.Heading = 345;
        var destination = new WorldPoint(water.X + 72, water.Y);
        Check(game.NavigateTo(destination), "目标操控未规划可达航路");
        double heading = game.Player.Heading;
        game.Step(1d / 60);
        Check(game.Player.Heading != heading && game.Player.Speed > 0, "转向和加速未并行执行");
        Step(game, 45);
        Check(game.State.NavigationTarget == null && game.Player.Position.Distance(destination) < .1 && game.Player.Speed == 0, "目标操控没有到点停车");

        game = Isolated(); game.State.Throttle = 4;
        Check(game.AutomaticFastForward, "未遇敌全速时没有自动快进");
        var enemy = new Vessel { Id = 1, Type = 6, Position = new(water.X + 110, water.Y), Health = 3 };
        game.State.Vessels.Add(enemy);
        Check(!game.Encounter, "超出原版范围的敌舰触发遇敌");
        var camera = new Camera { Center = water, Width = 10000, Height = 8000 };
        camera.SetZoom(.5, new(5000, 4000));
        Check(!game.Encounter, "缩小视野改变遇敌范围");
        enemy.Position = new(water.X + 60, water.Y);
        Check(game.Encounter && !game.AutomaticFastForward, "原版范围内遇敌没有退出自动快进");
        var photos = new Simulation(content);
        photos.Start(3, false);
        foreach (var dock in new[] { new WorldPoint(852, 144), new WorldPoint(1104, 1068) })
        {
            var ship = photos.State.Vessels.First(v => v.Anchored && v.Position == dock);
            photos.Player.Position = new(dock.X - 60, dock.Y);
            var expected = new WorldPoint(dock.X - 30, dock.Y);
            Check(camera.FollowTarget(photos) == expected, "拍摄任务应向最近的停泊船偏移");
            foreach (var ev in photos.State.Events) ev.Enabled = false;
            Check(camera.FollowTarget(photos) == expected, "拍摄事件关闭不应改变取景");
            ship.Active = false;
            Check(camera.FollowTarget(photos) != expected, "停泊船消失后不应继续锁定原泊位");
        }
        enemy.Position = new(water.X + 88, water.Y);
        Check(camera.FollowTarget(game) == water, "放大视野不能扩大原版取景阈值");
        enemy.Position = new(water.X + 60, water.Y);
        var midpoint = camera.FollowTarget(game);
        Check(midpoint.X > game.Player.Position.X, "遇敌时没有调整取景中心");

        game = Isolated(); game.State.NoticeMode = NoticeMode.OriginalPause; game.PresentNotice("任务提示");
        double clock = game.State.Seconds; game.Step(.1); Check(game.State.Seconds == clock && game.NoticePaused, "原版横幅没有暂停模拟");
        game.State.Paused = true; game.Execute(new(CommandKind.ConfirmNotice, 1));
        Check(game.State.Paused && !game.NoticePaused, "确认横幅取消了玩家主动暂停");
        game.State.Paused = false; game.PresentNotice("即时提示"); game.Execute(new(CommandKind.NoticeMode, 1));
        game.Step(.1); Check(game.State.Seconds > clock, "即时横幅仍暂停模拟");
        game.AdvancePresentation(3.01); Check(game.State.Notices.Count == 0, "即时横幅未在三秒后关闭");
        game.PresentNotice("返回基地？", NoticeAction.ReturnToBase); game.AdvancePresentation(3.01);
        Check(!game.State.Completed && game.State.Notices.Count == 0, "返航提示超时被当成了玩家选择");
        foreach (var mode in new[] { NoticeMode.OriginalPause, NoticeMode.Timed })
        {
            game = Isolated(); game.State.NoticeMode = mode;
            game.State.Events.Add(new RuntimeEvent { Id = 2, Enabled = true, Definition = new(water, true, 1, 0, 0, 12, 12, [[], [], []], []) });
            game.UpdateMission(.05);
            Check(game.State.Notices.Single().Action == NoticeAction.ReturnToBase, "返航区没有请求确认");
            game.Execute(new(CommandKind.ConfirmNotice, 0));
            Check(!game.State.Completed && game.State.Notices.Single().Text == content.Chinese[121],
                "手动取消返航后未显示原版提示");
        }

        var edge = FindDepthTransition(content.Map);
        foreach (bool prevent in new[] { false, true })
        {
            game = Isolated(); game.Player.Position = edge.Point; game.Player.Heading = edge.Heading;
            game.State.Depth = Depth.Deep; game.State.PreventAutomaticSurface = prevent; game.State.Throttle = 4; game.Player.Speed = 15;
            Step(game, 1);
            Check(game.State.ForcedSurfaceFlashSeconds > 0, "浅水状态未触发闪烁");
            Check(prevent ? game.State.Depth == Depth.Deep && game.Player.Speed == 0 && game.State.Throttle == 0 : game.State.Depth != Depth.Deep,
                "浅水上浮或禁止上浮停车错误");
        }

        game = Isolated();
        var land = FindLand(content.Map); int originalDepth = content.Map.DepthAt(land.X, land.Y);
        game.Execute(new(CommandKind.DestructibleTerrain));
        game.State.Torpedoes.Add(new Torpedo.Core.Torpedo { Position = land, Previous = land, Speed = 1, Life = 1 });
        game.Step(.05);
        Check(game.State.TerrainEdits.Count == 1 && game.Map.DepthAt(land.X, land.Y) == 2 && content.Map.DepthAt(land.X, land.Y) == originalDepth, "地形破坏未生效或污染源地图");
        string terrainSave = Path.Combine(directory, "terrain-v2.json"); game.Save(terrainSave); restored = Isolated(); restored.Load(terrainSave);
        Check(restored.Map.DepthAt(land.X, land.Y) == 2 && restored.State.DestructibleTerrain, "地形修改未随存档恢复");

        game = Isolated(); game.State.GodMode = true;
        game.State.Events.Add(new RuntimeEvent { Id = 2, Enabled = true, Definition = new(water, true, 0, 4, 0, 30, 30, [[], [], []], [3]) });
        game.UpdateMission(0);
        Check(game.State.Events.Count(e => e.Definition.Type == 11 && !e.RadioGenerated) == 3, "事件雷区未生成或缺少额外标记");

        game = Isolated();
        game.State.Events.Add(new RuntimeEvent { Id = 2, Enabled = true, Definition = new(water, true, 1, 3, 0, 50, 50, [[], [], []], []) });
        game.UpdateMission(0);
        Check(game.State.AirRaids.Count == 1 && game.State.Bombs.Count == 1, "空袭事件未生成战机和轰炸计时");
        foreach (var mode in new[] { NoticeMode.OriginalPause, NoticeMode.Timed })
        {
            var overlap = Isolated(); overlap.State.NoticeMode = mode; overlap.State.Depth = Depth.Periscope;
            for (int id = 2; id <= 4; id++)
                overlap.State.Events.Add(new RuntimeEvent { Id = id, Enabled = true,
                    Definition = new(water, true, 1, 3, 0, 50, 50, [[], [], []], []) });
            overlap.UpdateMission(0);
            Check(overlap.State.AirRaids.Count == 0, "潜望深度触发重叠空袭");
            overlap.State.Depth = Depth.Surface;
            overlap.UpdateMission(0);
            Check(overlap.State.AirRaids.Count == 3 && overlap.State.Bombs.Count == 3 &&
                overlap.State.Notices.Count(notice => notice.Text == content.Chinese[87]) == 3 &&
                overlap.State.Events.All(item => item.Cooldown == 10), "上浮未逐个触发重叠空袭");
        }
        var submerged = Isolated();
        var coolingRaid = new RuntimeEvent { Id = 2, Enabled = true, Cooldown = 1,
            Definition = new(water, true, 1, 3, 0, 50, 50, [[], [], []], []) };
        submerged.State.Events.Add(coolingRaid);
        submerged.State.Depth = Depth.Periscope;
        Step(submerged, 1.2);
        Check(coolingRaid.Cooldown == 0 && submerged.State.AirRaids.Count == 0, "下潜时空袭冷却没有正常结束");
        submerged.State.Depth = Depth.Surface;
        Step(submerged, .05);
        Check(submerged.State.AirRaids.Count == 1 && coolingRaid.Cooldown > 9, "上浮后未立即触发已冷却空袭");
        game.State.Events.Clear(); game.State.Bombs = [new(water, .1, Splashed: true)]; double hp = game.Player.Health; Step(game, .3);
        Check(game.Player.Health == hp - 2, "轰炸落点未造成预期伤害");
        game.Execute(new(CommandKind.GodMode)); hp = game.Player.Health; game.State.Bombs = [new(water, .1, Splashed: true)]; Step(game, .3);
        Check(game.Player.Health == hp, "无敌模式仍受轰炸伤害");

        game = new Simulation(content); game.Start(2, false);
        Check(game.State.Ammunition == 0 && game.State.Vessels.Any(v => v.Id == 1 && !v.Active), "教学初始空管或隐藏目标错误");
        game.Step(.05); Check(game.State.Notices.Any(n => n.Text == content.Chinese[130]), "教学首个横幅未触发");
        game.State.NoticeMode = NoticeMode.Timed; game.State.Notices.Clear();
        game.Player.Position = new(564, 768); game.UpdateMission(0);
        Check(game.State.Ammunition == game.FrontCapacity && game.State.Vessels.Single(v => v.Id == 1).Active, "教学补给及目标激活链接未执行");
        var target = game.State.Vessels.Single(v => v.Id == 1);
        game.Player.Position = new(target.Position.X - 35, target.Position.Y); game.Player.Heading = 0; game.State.Notices.Clear();
        Check(game.Execute(new(CommandKind.Fire)), "教学无法发射");
        Step(game, 1);
        Check(game.State.ObjectiveComplete && game.State.Notices.Any(n => n.RequiresChoice), "教学击沉后的事件链或返航确认未执行");
        string taskSave = Path.Combine(directory, "task-v2.json"); game.Save(taskSave); restored = new Simulation(content); restored.Load(taskSave);
        Check(restored.State.ObjectiveComplete && restored.State.Notices.Any(n => n.RequiresChoice) && restored.State.Events.Any(e => e.TriggerCount > 0), "任务和横幅状态未恢复");
        for (int i = 0; i < 20 && restored.State.Notices.Count > 0; i++) restored.Execute(new(CommandKind.ConfirmNotice, 1));
        Check(restored.State.Completed && restored.State.Career.CompletedMissions.Contains(2), "实体确认指令未结算生涯进度");

        foreach (int index in Enumerable.Range(0, content.Missions.Count))
        {
            game = new Simulation(content); game.Start(index, false); game.State.NoticeMode = NoticeMode.Timed; game.Step(.05);
            string path = Path.Combine(directory, $"mission-{index:00}.json"); game.Save(path); restored = new Simulation(content); restored.Load(path);
            Check(restored.State.Events.Count == game.State.Events.Count, "任务存档事件遗漏：" + index);
        }
        Console.WriteLine("PASS: 0.2 瞄准/提前量/前后管/动画/自伤排除/自定义参数/目标操控/遇敌范围/快进/横幅/浅水/地形/水雷/空袭/教学链/16关存档。");
    }
    private static WorldPoint FindCorridor(LegacyMap map)
    {
        for (int y = 300; y < 1800; y += 12) for (int x = 240; x < map.Width - 240; x += 12)
            if (Enumerable.Range(0, 220).All(n => map.DepthAt(x + n, y) == 0)) return new(x, y);
        throw new Exception("没有找到测试水域。");
    }
    private static (WorldPoint Point, double Heading) FindDepthTransition(LegacyMap map)
    {
        for (int y = 24; y < map.Height - 24; y += 12) for (int x = 24; x < map.Width - 24; x += 12)
            if (map.DepthAt(x, y) == 0 && map.DepthAt(x + 12, y) is 1 or 2) return (new(x, y), 0);
        throw new Exception("没有找到浅水测试边界。");
    }
    private static WorldPoint FindLand(LegacyMap map)
    {
        for (int y = 24; y < map.Height - 24; y += 24) for (int x = 24; x < map.Width - 24; x += 24)
            if (map.DepthAt(x, y) == 3) return new(x, y);
        throw new Exception("没有找到地形测试点。");
    }
}
