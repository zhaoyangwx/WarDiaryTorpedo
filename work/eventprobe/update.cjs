const fs=require('fs');
function edit(file,fn){let x=fs.readFileSync(file,'utf8');fs.writeFileSync(file,fn(x.replaceAll('\r\n','\n')).replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'))}
const core='pc-port/src/Torpedo.Core/',tests='pc-port/tests/Torpedo.Checks/';
edit(core+'VesselAi.cs',s=>{
let start=s.indexOf('    private void UpdateVesselAi('),body=s.indexOf('        friendlyContacts.Clear();',start),end=s.indexOf('        foreach (var ship in activeAiShips)',body);
return s.slice(0,start)+`    private bool vesselActivated;

    private void BuildVesselIndex()
    {
        vesselActivated = false;
`+s.slice(body,end)+'    }\n\n'+s.slice(start,body)+s.slice(end)})
edit(core+'Simulation.cs',s=>s.replace('        UpdateVesselAi(dt);','        BuildVesselIndex();\n        UpdateVesselAi(dt);').replace('UpdateAirRaids(dt); UpdateMission(dt);','UpdateAirRaids(dt); ProcessMissionEvents(dt);'))
edit(core+'MissionRuntime.cs',s=>s.replace('    public void UpdateMission(double dt)\n    {',`    // Standalone event updates have no preceding AI tick. Never reuse an index
    // from a previous scene or advance the simulation just to populate it.
    public void UpdateMission(double dt)
    {
        BuildVesselIndex();
        ProcessMissionEvents(dt);
    }

    private void ProcessMissionEvents(double dt)
    {`).replace('                for (int s = 0; s < activeAiShips.Count; s++)',`                // A preceding event can activate a ship during this scan. Refresh
                // between events so the current actor loop is never invalidated.
                if (vesselActivated) BuildVesselIndex();
                for (int s = 0; s < activeAiShips.Count; s++)`).replace('                if (activated != null) activated.Active = true;',`                if (activated is { Active: false })
                {
                    activated.Active = true;
                    vesselActivated = true;
                }`))
edit(tests+'CampaignChecks.cs',s=>s.replace('        var damage = typeof(Simulation)',`        CheckMissionVesselIndex(content);
        string Label(int index) => (index == 0 ? "自由巡航" : $"任务 {Math.Max(1, index - 1):00}") +
            $"（索引 {index:00}，资源 {content.Missions[index].File}）";
        var damage = typeof(Simulation)`).replaceAll('{index:00} {content.Missions[index].File}', '{Label(index)}').replace('PASS: {index - 1:00} 失败','PASS: {Label(index)} 失败').replace('任务 {index - 1:00} 失败','{Label(index)} 失败').replace('事件 #{ev.Id} 未触发 (启用={ev.Enabled})','事件 #{ev.Id} 未触发 (类型={ev.Definition.Type}，启用={ev.Enabled}，存在={ev.Exists}，参与船=#{(actor ?? game.Player).Id})').replace('    private static void CheckRegionalHunt',`    private static void CheckMissionVesselIndex(LegacyContent content)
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

    private static void CheckRegionalHunt`))
